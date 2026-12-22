# Timing baseline

What the [perf](scenarios/perf.cs.txt) scenario printed on the last measured build. Measure a change against it
(the qa-shots skill, "Timing"): the same scenario before and after, on the same machine — the numbers of another
machine compare only with themselves.

- Measured 2026-12-22: a 1920 × 1080 window, vsync off, debug build run by the editor binary, AMD Ryzen 7 6800H
  (16 threads), Linux / X11. The template with its example screen: two saved states, 734 methods in the game's
  assembly.
- One run is noisy: every first time below was measured three times (three fresh folders), the three numbers are
  given. Run a first time three times and compare what repeats.
- A steady frame is the frame's whole cost (vsync is off); "frame" of a first time is the longest frame after the
  call, "call" the call's own time on the main thread.

## Steady state

| Phase | avg frame | p99 | allocated a frame | draw calls |
|-------|-----------|-----|-------------------|------------|
| menu | 0.65 ms | 1.6–2.3 | 0.1 KB | 10 |
| game screen, idle | 0.65 ms | 1.6–2.0 | 0.0 KB | 10 |

No frame over 16.7 ms in a steady phase. A steady frame that grows, or an allocation of tens of KB a frame, is a
regression: something is rebuilt every frame instead of on a change.

## First times (each once a session)

| What | Before the warm-ups | Now |
|------|---------------------|-----|
| New Game: frame (call) | 43 / 38 / 37 ms (27 / 24 / 24) | 33 / 29 / 27 ms (20 / 16 / 15) |
| Continue, cold: frame (call) | 40 / 38 / 37 ms (27 / 25 / 25) | 27 / 26 / 30 ms (15 / 15 / 17) |
| the first save after New Game | 50 / 51 / 48 ms | 4.2 / 3.8 / 4.3 ms |
| the first save after Continue | 18 / 21 / 19 ms | 3.0 / 3.5 / 3.4 ms |
| the first return to the menu after New Game | 14 / 37 / 13 ms | 2.2 / 2.6 / 2.5 ms |
| a save in play (the second, the third) | 0.5–1.1 ms | 0.5–0.8 ms |
| Continue again (warm): call | 4.8–5.6 ms | 4.7–7.0 ms |

Each warm-up alone (one run each): with `SaveWarmUp` only the first save is 7 ms and New Game stays at 24 ms; with
`CodeWarmUp` only New Game is 15 ms and the first save 40 ms. Under the menu `CodeWarmUp` takes about 64 ms and
`SaveWarmUp` about 44 ms, both on worker threads. The numbers are small because the template is: both costs grow
with the game's code and its saved states (a game built on it measured New Game 453 → 130 ms and the first save
66 → 4 ms). `ShaderWarmUp` is not measured here: the example screen draws with no shader of its own.

## Where a first time comes from, and its cure

| Cost | Cure | Where |
|------|------|-------|
| a texture read from disk on first show | `ArtLoader.Request(path)` while the menu is up, `ArtLoader.Load` at use | the sheet's reader gets a `Preload()`, called by the module's factory from `GameLevel._Ready` |
| a shader compiled on first draw | drawn once under the menu | `ShaderWarmUp.Show(parent, item)` from the widget's `WarmUp(parent)`, called in `GameLevel._Ready` |
| the JSON serializer learning a state's type on the first save | a sample state serialized on a worker thread | a filled sample in `SaveWarmUp.Samples()` (its test fails for a slot without one) |
| the game's methods compiled on first call | compiled on a worker thread while the menu is up | `CodeWarmUp.Run(assembly)` — nothing to add for new code |
