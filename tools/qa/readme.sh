#!/usr/bin/env bash
# Refreshes the README's screenshots (screenshots/*.png). Run it before committing a change the player can see on
# a screen the README shows, then look at the pictures.
#
#   tools/qa/readme.sh
#
# Plays tools/qa/scenarios/readme.cs.txt in English and in Russian in a 1920x1080 window and keeps the middle
# 1120x630 of each picture: the screens are centered, and a whole frame would be unreadable at the size the README
# shows it. Then copies the pictures listed at the bottom to screenshots/. The player's data is not touched (see
# shots.sh). The failed save in the scenario needs Unix file modes: Linux and macOS.
set -u

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
root="$(cd "$here/../.." && pwd)"
out="$(mktemp -d "${TMPDIR:-/tmp}/qa-readme-XXXXXX")"

if ! QA_LANGS="en ru" QA_OUT="$out" QA_CROP="1120x630" "$here/shots.sh" readme "1920x1080"; then
    echo "README screenshots: the run failed, screenshots/ is left as it was" >&2
    exit 1
fi

status=0

# keep <language> <shot of the scenario> <file in screenshots/, without .png>
keep() {
    local shot
    shot="$(ls "$out"/readme-"$1"-*-"$2".png 2> /dev/null | head -n 1)"

    if [ -z "$shot" ]; then
        echo "README screenshots: no picture \"$2\" of the $1 run in $out" >&2
        status=1
        return
    fi

    cp -f "$shot" "$root/screenshots/$3.png"
}

keep en menu menu
keep en game game
keep en settings settings
keep en failed-save failed-save
keep ru languages languages-ru
keep ru game game-ru

echo "README screenshots: $root/screenshots — look at them before the commit"
exit "$status"
