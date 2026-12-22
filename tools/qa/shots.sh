#!/usr/bin/env bash
# Screenshots of the running game at real window sizes, by a scenario — see .claude/skills/qa-shots/SKILL.md.
#
#   tools/qa/shots.sh <scenario> ["<sizes>"]
#
#   <scenario>  a name from tools/qa/scenarios/ (smoke) or a path to a scenario file (*.cs.txt)
#   <sizes>     window sizes, default "1920x1080 3200x1800"
#
# Environment: QA_LANGS (languages to run, default "en"; e.g. "en ru"), QA_OUT (the folder for the screenshots,
# default a new temporary one), QA_TIMEOUT (seconds per run, default 120), GODOT (the .NET editor binary).
#
# The scenario is compiled into the game only for the run: the helpers and the scenario are copied to
# src/Game/Level/GameLevelQa*.cs and always deleted afterwards (also on an error or Ctrl+C), the game is rebuilt
# without them. Every run gets a data folder of its own (XDG_DATA_HOME): the player's saves and settings are never
# touched.
set -u

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
root="$(cd "$here/../.." && pwd)"
level="$root/src/Game/Level"
project="$(ls "$root"/*.csproj 2> /dev/null | head -n 1)"

scenario="${1:-}"
sizes="${2:-1920x1080 3200x1800}"
languages="${QA_LANGS:-en}"
timeout_seconds="${QA_TIMEOUT:-120}"

if [ -z "$project" ] || [ ! -d "$level" ]; then
    echo "QA: no .csproj in $root or no $level — fix the paths at the top of tools/qa/shots.sh" >&2
    exit 2
fi

if [ -z "$scenario" ]; then
    echo "usage: tools/qa/shots.sh <scenario> [\"<sizes>\"]" >&2
    exit 2
fi

if [ -f "$scenario" ]; then
    scenario_file="$scenario"
else
    scenario_file="$here/scenarios/$scenario.cs.txt"
fi

if [ ! -f "$scenario_file" ]; then
    echo "QA: no scenario $scenario (looked for $scenario_file)" >&2
    exit 2
fi

name="$(basename "$scenario_file")"
name="${name%%.*}"

godot="${GODOT:-}"

if [ -z "$godot" ]; then
    for candidate in godot-mono godot godot4; do
        if command -v "$candidate" > /dev/null 2>&1; then
            godot="$candidate"
            break
        fi
    done
fi

if [ -z "$godot" ]; then
    echo "QA: no Godot binary found (godot-mono, godot, godot4); set GODOT to the .NET build of the editor" >&2
    exit 2
fi

if ls "$level"/GameLevelQa*.cs > /dev/null 2>&1; then
    echo "QA: $level already has GameLevelQa*.cs — another run is going on, or one was killed." >&2
    echo "    Delete those files (and their .uid) and build the game again." >&2
    exit 2
fi

out="${QA_OUT:-$(mktemp -d "${TMPDIR:-/tmp}/qa-shots-XXXXXX")}"
mkdir -p "$out"
before="$(git -C "$root" status --porcelain -- src)"
status=0

build() {
    dotnet build "$project" -nologo -v q 2>&1
}

clean_up() {
    trap - EXIT INT TERM
    rm -f "$level"/GameLevelQa*.cs "$level"/GameLevelQa*.cs.uid

    if ! build > /dev/null; then
        echo "QA clean-up: the game does not build without the scenario — run: dotnet build $project" >&2
        status=1
    fi

    local left after
    left="$(ls "$level"/GameLevelQa* 2> /dev/null)"
    after="$(git -C "$root" status --porcelain -- src)"

    if [ -n "$left" ] || [ "$before" != "$after" ]; then
        echo "QA clean-up: FAILED" >&2
        [ -n "$left" ] && echo "  left in src: $left" >&2
        [ "$before" != "$after" ] && diff <(echo "$before") <(echo "$after") >&2
        status=1
    else
        echo "QA clean-up: ok — no GameLevelQa files in src, git status of src as before the run"
    fi

    exit "$status"
}

trap clean_up EXIT
trap 'status=130; exit 130' INT TERM

cp -f "$here/GameLevelQa.cs.txt" "$level/GameLevelQa.cs"
cp -f "$scenario_file" "$level/GameLevelQaScenario.cs"

if ! build_output="$(build)"; then
    echo "QA: the scenario does not compile, the game was not run:" >&2
    echo "$build_output" | grep -E "error" | sort -u >&2
    status=1
    exit 1
fi

for language in $languages; do
    for size in $sizes; do
        data="$out/.data/$name-$language-$size"
        mkdir -p "$data"
        echo "QA run: $name, $size, $language"

        XDG_DATA_HOME="$data" QA_SIZE="$size" QA_LANG="$language" QA_OUT="$out" QA_PREFIX="$name-$language" \
            timeout "$timeout_seconds" "$godot" --path "$root" 2>&1 \
            | grep -E "^QA: |ERROR|Exception|^ +at: "
        code="${PIPESTATUS[0]}"
        chmod -R u+w "$data" 2> /dev/null

        if [ "$code" = 124 ]; then
            echo "QA: timed out after $timeout_seconds s (does the scenario end with Quit?)" >&2
            status=1
        elif [ "$code" != 0 ]; then
            echo "QA: the game exited with code $code" >&2
            status=1
        fi
    done
done

echo "QA shots: $out"
