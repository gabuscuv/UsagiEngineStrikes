# Intro Phase Machine (P2.1 / KI-09)

**Status:** Implemented for the headless validation gate on 2026-12-29. See `tests/CharacterizationTests/IntroTests.cs` and [testing.md](testing.md).

## Timeline

`Intro` starts at `phase0` and advances in strict order. Each phase owns its elapsed timer (`phaseElapsed`), counters and reset logic; `Update` advances at most one phase per call to keep transitions ordered and observable.

| Phase | Duration / trigger | Behaviour |
|---|---|---|
| `phase0` | `Phase0Duration = 3.0s` | Title/warm-up visual (orange palette, kawaii font). |
| `phase1` | `ClockSweepDuration = 2.0s` | Clock display sweeps from the detected value to `4096`; frame-delta independent. |
| `phase2` | `Phase2Duration = 0.25s` | Short glitch beat before POST. |
| `phase3` | `SysInfo.Length * 0.4s + 1.5s + 0.5s` | BIOS POST text from `SysInfo`, one entry per `BootLineDelay`; memory animation for `MemoryDuration`; final `BootPostDelay`. Beep sequence plays once on entry. |
| `phase4` | `tmp.Length * 1.0s + 5.0s` | OpenBSD-style loader lines from `tmp` (its own array, independent of `SysInfo.Length`); fixed 5 s hold. |
| `phase5` | `credits.Length * 2.0s` | Credits reel, one entry per `CreditDuration`; each entry is drawn while active. |

All entries are consumed exactly once by index. Zero-length `SysInfo`, `tmp` or `credits` arrays complete safely without indexing errors.

## Skip and completion

- Pressing `Enter` advances exactly one phase per `Update` call, independent of elapsed time; in `phase5` it ends the credits and triggers the final transition.
- The final transition calls the configured screen factory exactly once (`transitioned` guard); later `Update` calls are no-ops.
- The production factory constructs `sceneLoader(GamePaths.MapPath("scenetest.ubm"), ...)`; tests inject a recording state factory.
- `Initialize` resets phase/counters/transition state; `LoadContent` only loads content assets and reapplies phase visuals.

## Key files

- `4thof4th/1_Class/3_Intro.cs` — phase machine, timing, drawing and final transition.
- `tests/CharacterizationTests/IntroTests.cs` — 6 deterministic tests covering ordered phases, phase-local entry consumption, array-length decoupling, zero-length arrays, elapsed-time progress, Enter skip and credits.
