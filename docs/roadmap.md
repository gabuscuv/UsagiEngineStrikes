# Prioritized Investigation and Implementation Roadmap

**Audit revision:** `5b08a95` (`0.1.0-alpha`)  
**Audit date:** 2026-12-21

This is a proposed sequence, not work performed. The central constraint is to avoid combining an unverified framework upgrade with gameplay fixes. First establish a reproducible legacy baseline and regression tests; then fix safety/correctness; then modernize behind those tests.

## Stage 2 host-migration progress

**Step 1 — characterization tests (2026-12-23, branch `stage2-characterization-tests`): initial scope complete.** A standalone dependency-free .NET Framework 4.5 test runner under `tests/CharacterizationTests/` characterizes the two repository map fixtures (`BinaryFormatter`/private-field data), dialogue parsing/typewriter/wrap/script-command behavior, and collision helpers (`IntersectPixels`, `Isoutofscreen`, `charactervsbullets`, projectile position behavior). Tests pass under Linux Mono 6.8 against linked production logic with a test-only MonoGame compatibility shim and stubbed OS/audio boundaries. See [testing.md](testing.md) for coverage, commands and limitations. Remaining roadmap 0.2 coverage (scene state transitions, battle list removal, emitter spawning, real MonoGame integration and Windows execution) is still open.

**KI-03 / roadmap 1.6 — versioned safe binary map format (2026-12-23, branch `stage2-ki03-binary-map`): COMPLETE for validation gate.** Runtime map loading uses a custom little-endian, data-only `USAGIMAP` v1 format (`.ubm`) via `Structures.SceneMapReader`/`SceneMapWriter`; `BinaryFormatter` is removed from all supported runtime map-loading paths. Both repository maps were migrated from the Stage 1 JSON fixtures to `scenetest.ubm`/`scenetest2.ubm`, while original `.wiml`/`.json` fixtures remain preserved. Validation covers required fields, versions, sizes, paths, text, audio references (separate `synth_path`), collections, malformed/oversized input and no runtime type activation. 12 new tests join the 29 unchanged characterization tests (41 total, all green); Debug/Release Linux/Mono builds and 10/10 content assets pass. Dependencies 0.2 (partial), 1.1 and 1.5 were open at KI-03 completion: `sceneLoader` kept its existing boolean error behavior (KI-05), paths remain existing backslash literals (KI-04), and no external map picker was added. See [map-format.md](map-format.md) and [testing.md](testing.md).

**KI-05 / roadmap 1.1 — safe scene loading (2026-12-23, branch `stage2-ki05-safe-scene-loading`): COMPLETE for headless validation gate.** `sceneLoader.load` now returns `SceneMapLoadResult` with `Success`/`MissingMap`/`UnreadableMap`/`InvalidMap`/`UnsupportedMapVersion`/`InvalidPath` statuses, diagnostics and format codes; expected failures map to explicit results without swallowing unexpected exceptions. `sceneLoader` uses `Loading`/`Talking`/`Battle`/`GameOver`/`Error`, clears partial state on failure, guards null player/dialogue paths, rejects `Player=false` playable activation, and returns to a fresh `Menu` from the error dialogue. 17 new headless tests (58 total with 29 unchanged characterization and 12 KI-03 tests) and Debug/Release Linux/Mono builds/content pass. The executable and production Menu rendering were not runtime-launched; Windows runtime remains unverified. See [scene-loading.md](scene-loading.md) and [testing.md](testing.md). Roadmap 1.5 platform/path policy was still the owner decision at that gate; it was decided on 2026-12-26 and implemented in the next status entry. KI-06, KI-07, KI-08, KI-15 and SDK/.NET/MonoGame modernization remain unimplemented.

**KI-04 / KI-13 / roadmap 1.5 — cross-platform platform boundary (2026-12-28): COMPLETE for headless validation gate and Linux/Mono builds.** Owner decision (2026-12-26): DesktopGL is the target on Windows, Linux and macOS, requiring portable paths and fallbacks for WMI, user32 and `Console.Beep`. Added `GamePaths.MapPath` and replaced runtime `maps\scenetest.ubm` literals; introduced `PlatformHostServices` with `ISystemInfoProvider`, `IKeyboardLedService`, `IDesktopFileService`, `IUserInfoProvider` and `IRetroAudioService`. Windows keeps contained WMI, user32 keyboard and `Console.Beep` adapters; Linux/macOS get deterministic fallback/no-op implementations. System-info discovery is bounded by a timeout and maps to a validated DTO plus intro formatter; desktop file names use portable APIs/base names; keyboard LEDs restore on dialogue disable/completion/scene clear; beep sheets are validated and worker failures contained. ClickOnce metadata was removed from `4thof4th.csproj` per the 0.1 decision. 14 new platform tests (72 total) and Linux/Mono Debug/Release builds pass; executable runtime, real Windows WMI/user32/beep behavior, macOS and human smoke tests remain unverified. WMI/`Console.Beep` replacement by roadmap 4.3/4.4 is still planned. See [testing.md](testing.md) and KI-02/KI-04/KI-13.

**KI-06 / roadmap 1.2 — deterministic battle updates (2026-12-28): COMPLETE for headless validation gate and Linux/Mono builds.** `sceneLoader.UpdateBattle` now runs update, collision/expiry and reverse-removal phases; entity collections stay stable during detection, bullets are removed from their owning emitter, and surviving emitters/bullets update exactly once per tick. Added 7 deterministic battle tests covering last-bullet hits, cross-emitter off-screen ownership, emitter removal, adjacent removals, player-bullet removals and a 2,000-tick invariant stress run (79 total tests). Linux/Mono Debug/Release builds pass; the executable/windowed smoke path and emitter-geometry work remain unverified/out of scope. See [testing.md](testing.md) and KI-06.

**KI-07 / roadmap 1.3 — bounds-safe dialogue parser (2026-12-28): COMPLETE for headless validation gate and Linux/Mono builds.** Added `DialogueParser` with `int` source positions, surrogate-pair-preserving text units and explicit `_us_name_` command tokens (including internal underscores). `Dialog` now uses separate segment/position/pending-output state, executes commands without mutating segment indices or source text, handles empty/command-only segments consistently, lets Enter skip using the supplied keyboard state, and treats unterminated commands as literal text. Auto-wrap no longer depends on display length; long segments, final-character wrapping and Unicode no longer index out of range. Dialogue tests expanded to 18 and full suite is 89 passing tests. See [dialogue.md](dialogue.md), [testing.md](testing.md) and KI-07.

**KI-08 / roadmap 1.4 — transactional screen/resource lifecycle (2026-12-28): COMPLETE for headless validation gate and Linux/Mono builds.** `IGameState` is disposable; `GameStateManager` initializes/loads screens before committing them, leaves the current screen active and cleans up a failed replacement transactionally, calls `UnloadContent` then `Dispose` exactly once on remove/clear/change/exit, and `Startup.UnloadContent` now calls manager cleanup. `Menu` disposes its directly created textures, `Dialog` idempotently disposes its owned texture and releases keyboard control, and `sceneLoader` cleanup is wired through unload/dispose. Seven lifecycle tests cover transitions, failures, stack cleanup and owned texture disposal (89 total). See [testing.md](testing.md) and KI-08.

**KI-09 / roadmap 2.1 — deterministic intro phase machine (2026-12-29): COMPLETE for headless validation gate and Linux/Mono builds.** `Intro` now starts at `phase0` and runs explicit time-based phases with per-phase counters/timers: title warm-up, clock sweep, glitch beat, BIOS POST using `SysInfo` with its own index and memory animation, loader using `tmp.Length` (independent of `SysInfo`), and a credits phase that consumes every credit entry for `CreditDuration`. `Enter` advances one phase per update (skipping credits at phase 5); the injected final-screen factory is called exactly once with a `transitioned` guard. Added 6 deterministic tests covering ordered transitions, array-length decoupling, zero-length arrays, elapsed-time progress with small/large deltas, skip behavior and credits (95 total tests). See [intro.md](intro.md), [testing.md](testing.md) and KI-09.

**KI-10 / roadmap 2.2 — unified render/collision/viewport geometry (2026-12-29): COMPLETE for headless validation gate and Linux/Mono builds.** Added `CollisionGeometry`/`CollisionSettings`: default circle hitboxes derived from scaled render bounds, with `CollisionMode.LegacyPerPixel` preserving the old per-pixel/raw-bound quirks as a demo toggle. `BulletEmisor` now stores its `0.15` scale and both player/emitter drawing override the virtual `character.Draw`. `GameState.RefreshViewport` propagates viewport changes through `GameStateManager` to Menu layout, scene bounds and `Player.UpdateViewport`, so fullscreen/resolution changes update off-screen checks. Added 4 geometry tests plus updated collision-policy tests (99 total). See [geometry.md](geometry.md), [testing.md](testing.md) and KI-10.

**KI-11/KI-12 / roadmap 2.3 — player input and projectile behavior (2026-12-29): COMPLETE for headless validation gate and Linux/Mono builds.** `Player` now initializes both constructors through one path, uses elapsed-time horizontal/jump/fire logic, requires press edges with `0.2s` fire cooldown and a 4-bullet cap, lands cleanly at `posbase`, uses `life <= 0` Game Over, and updates bounds on viewport changes; Alt+Enter/menu fullscreen edges and menu star rotation are time/edge based. `BulletGeneric` initializes its constructor position, orbits with degrees converted to radians at a fixed angular rate, and fires at a fixed time-based speed; `PlayerBullet` motion is time-based. Added 7 tests (106 total) covering input edges, cooldown/cap, frame-rate equivalence, Game Over/restart, fullscreen edges and projectile orbit/fired motion. See [player-projectiles.md](player-projectiles.md), [testing.md](testing.md), KI-11 and KI-12.

**KI-18 / roadmap 2.4 — dormant utility gradient axes (2026-12-29): COMPLETE for headless validation gate and Linux/Mono builds.** `utils.CreateRoundedRectangleTexture` now validates positive dimensions/color-count bounds, normalizes X over width-1 and Y over height-1 consistently, preserves the 4-color corner mapping (0 TL, 1 BL, 2 TR, 3 BR) and 3-color mapping (0 TL, 1 TR/BL, 2 BR), and keeps 1-color/2-color outputs compatible. Added 4 pixel-value/golden tests covering validation, one-color stability, horizontal two-color and normalized 3/4-color mapping (110 total). See [testing.md](testing.md) and KI-18.

**KI-14 / roadmap 3.1 — feature-support inventory (2026-12-29): COMPLETE for headless validation gate and Linux/Mono builds.** Added `FeatureSupport` diagnostics for unimplemented `FX`, `enemy`, `enemylist`, `beep_bgm`, `synth_bgm` and `pcm_bgm` flags; `sceneLoader` exposes `FeatureDiagnostics` and shows the active warning. Menu removes the nonfunctional Resolution option and renames fixed-map loading to “Cargar Escena Demo”. Game Over now draws restart/menu instructions with `Z` restart and `X` return-to-menu. Added 3 feature-support tests (113 total). See [feature-support.md](feature-support.md), [testing.md](testing.md) and KI-14.

**KI-15 / roadmap 3.2 — authoritative content/output manifest (2026-12-29): COMPLETE for headless validation gate and Linux/Mono builds.** Added `4thof4th/content-manifest.txt` classifying 9 runtime content assets, 1 runtime map, 19 source-only assets and 1 experimental shader; removed unused `ori_background_battle` from `Content.mgcb`, and VHS/historical docs from project Content items. Added `tools/verify-output.sh` allowlist and 2 manifest/content smoke tests (115 total); draft `THIRD_PARTY_NOTICES.md` and recheck KI-17 provenance/notices (legal clearance/root license still open). See [content-manifest.md](content-manifest.md), [testing.md](testing.md) and KI-15/KI-17.

**KI-14 / roadmap 3.3 — retro-audio content/behavior contract (2026-12-29): COMPLETE for contract/validation gate.** Added `RetroAudioContract` v1 validators: note-sheet ranges/limits preserving the legacy 32 Hz dialogue beep, deterministic `USAGIFM 1` FM clip format (sample-accurate events, patches, note on/off, register events, loop/end limits), channel definitions, planned bounded script commands and reference fixtures (`docs/audio/reference-notes.txt`, `reference.fmclip`). Added 4 audio-contract tests (119 total); documented complete semantics/provenance in [audio-contract.md](audio-contract.md). Playback engines remain roadmap 4.4/4.5; windowed/listening validation pending.

**KI-03/KI-14 — roadmap 3.4 Structures editor document workflow (2026-12-29): COMPLETE for host-independent document/session gate.** Added `SceneEnemyEntry`, `SceneDocument` and `SceneEditorSession` in `ClassLibrary1/SceneEditorDocument.cs`: typed enemy entries, all safe-schema fields, open/new/edit/undo/redo/dirty tracking, validation (schema + content-root assets), atomic `.ubm` save with `.bak` backup, protected fixture refusal, read-only/write-failed statuses, preview snapshots and reload. Added 5 headless tests (124 total) with no MonoGame/ImGui dependency; scoped the future in-game ImGui host/preview/input-isolation workflow in [editor-scope.md](editor-scope.md). The actual ImGui overlay was subsequently implemented in P4.6 (see section 4.6).

**P3.5 — prototype release candidate check (2026-12-29; Windows smoke added 2026-12-29): HEADLESS BUILD/TEST GATE PASSES ON LINUX AND WINDOWS; HUMAN SMOKE PASSES ON LINUX AND WINDOWS (RELEASE); MACOS SKIPPED; KI-17/KI-02 RELEASE PACKAGING RESOLVED.** From clean outputs, Linux/Mono Debug/Release builds succeed with 9/9 content assets, all 124 tests pass, and both outputs pass `tools/verify-output.sh` (26 files each; no ClickOnce/VHS/fixtures/unexpected files). On the Stage 1 Windows VM (VS Build Tools 2017/MSBuild 15.9, .NET Framework 4.8), Debug/Release builds succeed with 0 errors and the same 124/124 tests pass on .NET Framework; the owner verified the Release executable works in parity with Linux. macOS is explicitly skipped. Notices/signing/version identity, archive policy and distribution limitations are recorded in [release-candidate.md](release-candidate.md); KI-17 owner license/notice decisions, KI-02 version/archive policy ([releasing.md](releasing.md)) and KI-16 GitHub Actions Linux CI (`.github/workflows/ci.yml`) are recorded above. P4-scoped audio/editor/WMI/native validation remains open. See KI-02, KI-16, KI-17.

**Code-review cleanup (2026-12-29): RESOLVED.** `Startup.UnloadContent` now disposes/nulls `spriteBatch` in `finally`; `GameStateManager` attempts both unload and dispose per screen, preserves original initialize/load errors while attaching cleanup failures in `Exception.Data`, cleans all entries/empties the stack on cleanup failures, and cleans a newly loaded screen if old-screen cleanup fails. Added 4 lifecycle regression tests (suite now 128 passing on Linux); Debug build passes. See KI-08 and [testing.md](testing.md).

**KI-16 — Linux GitHub Actions CI (2026-12-29): RESOLVED FOR LINUX CI SAFETY NET.** Added `.github/workflows/ci.yml` on `ubuntu-24.04` provisioning Mono/xbuild, Arial fonts, pinned MonoGame 3.6 SDK (SHA-256) and running the 128-test suite, Debug/Release builds, output allowlists and Windows/Linux archive packaging (strict on `v*` tags; untagged verification otherwise), uploading `dist/` as workflow artifacts. Windows archives are produced from Linux; Windows/macOS runtime interactive smoke is not automated.

**KI-02 — version identity and release archives (2026-12-29): RESOLVED FOR P1–P3.** Added `Version.props` (`0.2.0-rc.2` current after cleanup bump from published `v0.2.0-rc.1`, generated assembly/file/informational versions; `Structures` assembly version pinned `1.0.0.0` for legacy `.wiml` fixture compatibility), SemVer `v<version>` tag policy, `docs/releasing.md`, and `tools/package-release.sh` creating unsigned `4thof4th-<version>-windows.zip` / `-linux.tar.gz` (+ optional unverified macOS) with legal notices, `BUILD-INFO.txt` and `dist/SHA256SUMS`. ClickOnce/manifest signing remains removed per 2026-12-26 decision. Local Linux/Windows archives verified; CI packaging runs in the KI-16 GitHub Actions workflow.

**KI-17 — licensing/provenance decisions recorded (2026-12-29): RESOLVED FOR P1–P3 BY OWNER DECISIONS.** Added root Apache-2.0 `LICENSE` and `NOTICE`, `LICENSES/` texts for MonoGame 3.6 (MS-PL/MIT), SDL2 (zlib) and OpenAL Soft 1.17.1/1.17.2 (LGPL-2.0-or-later), and updated `THIRD_PARTY_NOTICES.md` with binary notices/source/relink notes. Removed the dormant GPL `Content/FX/VHS.fx` shader from the repository (historical Git commits retain it). Recorded owner decisions: KTEGAKI retained unchanged for P1–P3 historical fidelity (official terms restrict font-file redistribution; documented accepted limitation to revisit P4); Perfect DOS VGA 437 relies on DaFont `100% Free` + attribution; Arial remains an explicit build requirement (`debug.xnb` built from installed Arial; TTF not redistributed); Carlos Ruiz Santiago artwork was commissioned/paid with owner-confirmed rights. Updated content manifest/docs/tests to remove the VHS entry. This is an owner decision record, not legal advice.

**P4.2a — Core extraction (2026-12-29, branch `Stage2-P4`): COMPLETE.** Created SDK-style `UsagiEngine.Core` (`netstandard2.0`, assembly/file/informational versions from `Version.props`, zero MonoGame references) and moved the MonoGame-free map DTO/format/reader/writer/loader, editor document/session, `DialogueParser`, `FeatureSupport`, `RetroAudioContract`, `GamePaths` and `CollisionGeometry` (engine-owned `FloatPoint`). Kept `Structures` as a net45 fixture/tool facade compiling linked Core schema sources with `AssemblyVersion 1.0.0.0` for legacy `.wiml` fixtures. Raised `4thof4th` to `net48`, referenced `UsagiEngine.Core.dll` (with netstandard facade), removed its `Structures` project reference, updated output allowlist/archive scripts/CI to build Core first and package `UsagiEngine.Core.dll` instead of `Structures.dll`. Verified 128 tests, Debug/Release builds, output allowlists and archive packaging. Remaining MonoGame-coupled game code is scheduled for P4.2b/c.

**P4.2b — simulation/ports extraction (2026-12-29, branch `Stage2-P4`): COMPLETE.** Moved pure `HostServices` platform boundary DTOs/interfaces/loaders/formatters/fallbacks/audio beep service into Core; added Core `EnginePorts` (`IRenderer2D` draw commands, `IAudioOutput`, render color), `PlayerSimulation`/`PlayerInputSnapshot`, and `OrbitingProjectileSimulation`/`PlayerBulletSimulation`. Legacy `Player`, `BulletGeneric` and `PlayerBullet` now delegate update motion/firing to Core while keeping MonoGame rendering/input/audio wrappers; tests updated for moved sources/simulation state (128 passing), Debug/Release builds and output allowlists pass. Remaining Intro/Menu/Dialog/GameStateManager rendering and input coupling stays in the legacy host assembly until P4.2c/P4.7.

**P4.2c — dual-host build and per-host allowlists (2026-12-29, branch `Stage2-P4`): COMPLETE (WMI/Hardware.Info completed in P4.3).** Added `4thof4th.Modern` `net10.0` host using MonoGame 3.8.6.1 packages and dedicated 9-asset content output, sharing game sources with the legacy `net48` MonoGame 3.6 host. Added `legacy|modern` profiles to `tools/verify-output.sh`, updated CI to build/verify legacy and modern Debug/Release outputs plus tests, and retained legacy pinned SDK requirements only for the time-boxed old host. Modern host builds Debug/Release with 0 errors and passes its output allowlist; interactive modern window/GPU/audio smoke remains unverified.

**P4.3 — Hardware.Info system-information adapter (2026-12-29, branch `Stage2-P4`): COMPLETE.** Added shared `UsagiEngine.Platform` (`netstandard2.0;net48`) project referencing pinned `Hardware.Info` `110.0.0.1` and implementing `ISystemInfoProvider` through four selective refreshes (BIOS, CPU without percent/perf-counter sampling, computer system, memory) — never `RefreshAll()`. Added pure Core `SystemInfoHardwareMapper`/record DTOs with deterministic ordinal multi-device selection and missing/short/nonnumeric normalization; removed the legacy `WindowsSystemInfoProvider.cs` and all application-owned `System.Management`/`ManagementObjectSearcher` code/references. `PlatformHostServices` now uses Hardware.Info on Windows, Linux and macOS (keeping timeout/fallback wrapper and fallback services). Legacy `4thof4th` copies the `net48` package graph from `UsagiEngine.Platform` (framework `System.Management`, no copied `System.Management.dll`); modern `4thof4th.Modern` consumes `Hardware.Info`/`System.Management 8.0.0` through `UsagiEngine.Platform` without a direct `System.Management` package reference. Updated legacy/modern output allowlists, archive packaging, CI build order, `PlatformAdapterSmoke` (`net10.0` and `net48`/Mono Linux pass), tests (131 total including multi-device/invalid fixtures and no-direct-WMI/no-`RefreshAll` source guard), and MIT notices/license texts for Hardware.Info and its resolved transitive Microsoft packages. Windows WMI binding and interactive runtime remain unverified; next is P4.4 PC Speaker audio.

**P4 archive packaging follow-up (2026-12-29, branch `Stage2-P4`): COMPLETE.** Fixed CI artifacts where `4thof4th-<version>-linux.tar.gz` contained the legacy `net48` Mono build's `4thof4th.exe` with Linux native libraries. Primary `windows`/`linux` archives now use modern `net10.0` framework-dependent per-RID publish outputs (`win-x64`, `linux-x64`; Linux has ELF `4thof4th` + root `libSDL2-2.0.so.0`/`libopenal.so`; Windows has `4thof4th.exe` + `SDL2.dll`/`openal.dll`), with legacy `net48` Mono builds preserved as explicit `-legacy-windows`/`-legacy-linux`/`-legacy-macos` archives. Added `modern-linux`/`modern-windows`/`modern-macos` allowlist profiles, per-RID publish CI steps/allowlist checks, and documented `.NET 10`/legacy Mono runtime requirements.

**P4.4 — software PC Speaker audio/shared mixer (2026-12-29, branch `Stage2-P4`): COMPLETE (deterministic tests/builds; live listening parity remains unverified).** Replaced `Console.Beep`/per-request threads with Core `PcSpeakerSynth`/`PcSpeakerSequence` (44.1 kHz sample-accurate square-wave, rests in the event API, legacy 32 Hz preserved), three-channel `SharedAudioMixer` (beeper/synth/pcm owners, volume/mute, 0.25 per-channel headroom, finite/clamped output), `SharedRetroAudioService` (latest-wins bounded one-slot replacement, preallocated fixed blocks, failure-to-silence diagnostics, stop/shutdown) and host `MonoGameAudioOutput`/`MonoGameRetroAudioService` over `DynamicSoundEffectInstance` + preallocated PCM16/WAV conversion. `GameStateManager` cancels audio on screen changes/remove/clear and `Startup.UnloadContent` shuts down the owned service. Added 8 deterministic audio tests (138 total) covering reference 32/80/98/130/146/155 Hz material, rests/boundaries/invalid/overflow, mixer/mute/volume/NaN safety, submit/start failures, retry/retrigger/queue bounds/shutdown, WAV determinism/clipping, lifecycle hooks and a no-`Console.Beep`/no-thread source guard. No new third-party package was added (managed phase-accumulator renderer). Live OS listening/device latency and interactive smoke remain pending; `beep_bgm` scene loading is still explicitly unsupported (no sheet asset/loader).

**P4.5 — OPL3-like FM synthesis via modern-only Nuked adapter (2026-12-29, branch `Stage2-P4`): COMPLETE (deterministic/golden tests; live listening remains unverified).** Added Core `IFmSynth`/`SynthCapabilities`/`FmPatch`/`FmOperatorPatch`/`StubFmSynth`; extended USAGIFM parser to retain patch register pairs; added `FmPatchTranslator`, sample-timed `FmClipScheduler` (event scaling, patch/note/register dispatch, loop wraps, all-notes-off/stop, voice reuse/steal) and `FmClipAssetLoader`; wired `synth_bgm`/`synth_path` scene loading and host-aware `FeatureSupport` through `HostFeatureCapabilities` (modern available only with loaded Nuked adapter; legacy stub diagnostic). Added separate `UsagiEngine.Fm.Nuked` (`net10.0`, Apache-2.0) adapter wrapping unmodified separately shipped `NukedOPL3Sharp` 1.3.1 (`LGPL-2.1-only`) behind `IFmSynth` (OPL3 mode, 18 voices across banks, 2-op/4-op pairing, FNUM/block pitch, velocity TL attenuation, pan/stereo, reusable render buffer); legacy `net48` uses silent `StubFmSynth` only. Added runtime `Content/audio/synth_clip.fmclip` (`runtime-audio` manifest category) copied to both hosts; modern output allowlists require `UsagiEngine.Fm.Nuked.dll`+`NukedOPL3Sharp.dll`; modern archives include `LICENSES/LGPL-2.1.txt`, exact source zip, build instructions and `RELINKING.md`, while legacy archives exclude Nuked/LGPL/source/relink files. Added 8 Core FM tests (146 total) + 5 modern `FmAdapterTests` (deterministic direct/scheduler golden PCM, panning, reset/note-off/pitch/4-op, loop, bounded beeper+FM service mix) and CI step. No silent placeholder remains behind modern enabled `synth_bgm`; live listening/device smoke remains pending.

**P4 started on branch `Stage2-P4` (2026-12-29): P4.1 spikes, P4.2a/b/c, P4.3, P4.4, P4.5 and P4.6 completed.** Pinned spike matrix verified on .NET SDK 10.0.405/Mono 6.8 Linux: MonoGame 3.8.6.1 on `net10.0` builds/runs reflection, rebuilt all 9 assets through MonoGame 3.8.6.1 `.mgcb` task/tool, Hardware.Info 110.0.0.1 runs live Linux CPU/memory queries on both `net10.0` and `net48`/Mono, ImGui.NET 1.91.6.1 creates native contexts on both, and NukedOPL3Sharp 1.3.1 renders non-zero PCM on `net10.0` only. MonoGame 3.6.0.1625 `net48` compiles/reflects under Mono but its NuGet package has no native SDL2/OpenAL binaries (must retain pinned SDK natives). Evidence/limitations in [p4-spikes.md](p4-spikes.md).

**P4 planning — owner decisions recorded (2026-12-29):** The owner approved a shared **`netstandard2.0` `UsagiEngine.Core` without MonoGame references**, a primary **`net10.0` + MonoGame 3.8.6.1 DesktopGL** host, and a **time-boxed legacy `net48` + MonoGame 3.6 DesktopGL parity/rollback host** (fallback `net472` if 4.8 breaks MonoGame 3.6; never `4.5`). Hardware.Info and the ImGui editor target both hosts; FM audio uses `NukedOPL3Sharp` via a dynamically linked adapter on modern only and a **silent stub** on legacy. Usagi's own code is intended to be Apache-2.0, with `NukedOPL3Sharp` kept `LGPL-2.1-only` via unmodified separate-DLL linking. The `IFmSynth` boundary is kept OPNA-forward compatible. Implementation progress is recorded in the P4.1–P4.3 entries above; full plan, verified package TFMs, license rules, allowlist profiles and retirement gate are in [p4-migration-plan.md](p4-migration-plan.md).

## Priorities

- **P0 — Baseline and containment:** required before substantive changes or distribution.
- **P1 — Correctness and support contract:** remove crash/security blockers and decide supported platforms.
- **P2 — Gameplay consistency:** fix behavior after regression coverage exists.
- **P3 — Feature/content completion:** implement or explicitly withdraw prototype options.
- **P4 — Modernization:** upgrade only with pinned versions, tests, and a rollback point.

Detailed evidence and issue-specific validation are in [known-issues.md](known-issues.md).

---

## P0 — Establish a trustworthy baseline

### 0.1 Reproduce and document the legacy build and release identity

**Issues:** KI-01, KI-02  
**Depends on:** Nothing.

**Owner decision (2026-12-26):** the old 2017 signing setup was a packaging mistake; drop ClickOnce and ship per-OS archives. Legacy ClickOnce/manifest-signing metadata was removed from `4thof4th.csproj` on 2026-12-28. **Implemented 2026-12-29 (KI-02):** `Version.props` drives assembly/file/informational versions (`0.2.0-rc.2`, numeric `0.2.0.0`), tags are `v<version>`, and `tools/package-release.sh` produces unsigned per-OS archives with notices and checksums; see [releasing.md](releasing.md). CI packaging runs in the KI-16 GitHub Actions workflow.

**Work**

1. Preserve the audited tag/commit as the rollback reference.
2. Create a disposable Windows build environment with a C# 6-capable Visual Studio/MSBuild toolchain, .NET Framework 4.5 targeting tools, and the confirmed MonoGame 3.x DesktopGL/content pipeline (Stage 1 VM: 3.6.0.1625; exact original version unconfirmed — see `dependencies.md`).
3. Record exact versions, paths, environment variables, fonts, native dependencies (including any VC++ runtimes imported by MonoGame's native tool DLLs), and signing behavior.
4. Resolve the missing temporary PFX through an explicit development/release signing decision; do not commit private release keys.
5. Define how Git tags, assembly/file versions, ClickOnce/deployment versions, and displayed versions relate.
6. Build Debug and Release from a clean checkout and archive the result plus logs.

**Exit criteria**

- Two independent clean environments can build using only written instructions.
- Main-source compiler warnings/errors are captured; this audit did not reach that stage.
- Output contains the expected executable, `Structures.dll`, built content, maps, configuration, and architecture-correct native libraries.
- Artifact versions and signatures follow the documented release policy and map to the source tag.
- The historical baseline is either confirmed working or its first genuine toolchain defect is isolated without an upgrade.

### 0.2 Add characterization tests and a repeatable smoke suite

**Issues:** KI-16; prepares KI-03, KI-05 through KI-13.  
**Depends on:** 0.1 for full game tests; pure DTO tests can start earlier.

**Work**

1. Add a test project without changing production behavior.
2. Cover the two current `.wiml` fixtures and every `scene` property.
3. Add deterministic tests for dialogue indexing/scripts, scene state transitions, projectile updates, collision geometry, and list removal. Introduce minimal seams for input/time/graphics only where a test cannot otherwise be written.
4. Create an interactive smoke checklist: menu, New Game, direct map load, intro, dialogue commands, battle, game over/restart, settings, fullscreen, and exit.
5. Capture logs with enough context to diagnose map/content/OS failures.

**Exit criteria**

- A single documented command runs the automated tests and reports failures correctly.
  - **Stage 2 Step 1 status:** `./tests/run-tests.sh` runs the initial map/dialogue/collision characterization suite; broader KI-05 through KI-12 coverage remains incomplete.
- Tests reproduce KI-05 through KI-12 where practical before those fixes are made.
  - **Stage 2 Step 1 status:** later platform, KI-06 battle-removal, KI-07 dialogue-parser, KI-08 lifecycle, KI-09 intro, KI-10 geometry, KI-11/KI-12 player/projectile and KI-18 gradient work brings the suite to 110 tests. Remaining open areas are listed in [testing.md](testing.md).
- The smoke checklist has recorded pass/fail results on the baseline environment.

### 0.3 Contain map and distribution risk

**Issues:** KI-03, KI-17.  
**Depends on:** Can begin immediately; migration depends on 0.2.

**Owner decision (2026-12-26):** prototype binaries may be distributed, with the required third-party notices. **Owner decisions (2026-12-29):** root Apache-2.0 `LICENSE`/`NOTICE` and `LICENSES/` texts added, notices updated, dormant GPL VHS shader removed, KTEGAKI retained for P1–P3 historical fidelity as documented limitation, Perfect DOS relies on free listing + attribution, Arial remains build requirement, project art rights confirmed; see [known-issues.md](known-issues.md) KI-17 and [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md).

**Work**

1. Until deserialization is replaced, document that `.wiml` files must come from a trusted source and do not add an arbitrary map picker.
2. Decide whether prototype binaries may be distributed before the safe-format work is complete.
3. Inventory code/assets and third-party obligations, including the GPL shader and fonts. Add required notices and an owner-approved project license before release.

**Exit criteria**

- No release process presents untrusted binary maps as safe input.
- Maintainers have an explicit decision on prototype distribution.
- Every packaged third-party file has documented provenance and required notices.

---

## P1 — Remove crash/security blockers and define the support contract

### 1.1 Make scene loading fail safely

**Issues:** KI-05.  
**Depends on:** 0.2 regression tests.

**Work**

- Introduce explicit loading/ready/error states and validate required scene data before activation.
- Define behavior for absent player/text/background and missing/corrupt files.
- Dispose streams deterministically and preserve diagnostic errors.
- Implement the error dialogue’s promised return-to-menu behavior.

**Stage 2 status (2026-12-23):** implemented on branch `stage2-ki05-safe-scene-loading`; see [scene-loading.md](scene-loading.md). Headless tests/builds pass; executable/Menu rendering and Windows runtime remain outstanding validation. Roadmap 1.5 was decided on 2026-12-26 and implemented on 2026-12-28 (see the Stage 2 progress entry above).

**Validation gate**

All cases listed under KI-05 pass; repeated failed loads neither crash nor lock files, and no invalid scene reaches Battle.

### 1.2 Make battle entity removal deterministic

**Issues:** KI-06.  
**Depends on:** 0.2; independent of 1.1 except for integrated smoke tests.

**Work**

- Separate update/collision/removal phases.
- Remove the post-removal index access and correct emitter ownership.
- Ensure each surviving entity updates exactly once per tick.

**Validation gate**

All KI-06 edge cases and a long deterministic battle stress test pass without index exceptions, skipped updates, or wrong-entity removal.

**Stage 2 status (2026-12-28):** implemented with update/collision/removal phases, deferred reverse removals, correct emitter ownership and 7 new deterministic battle tests (79 total). See [testing.md](testing.md) and KI-06.

### 1.3 Replace dialogue index arithmetic with a tested parser

**Issues:** KI-07.  
**Depends on:** 0.2; should precede adding more script commands.

**Work**

- Define the dialogue/script grammar and completion/skip behavior.
- Use bounds-safe `int` positions and explicit parser states.
- Separate command recognition from command side effects.
- Keep current map text as a compatibility fixture.

**Validation gate**

The complete KI-07 test matrix passes, including malformed input, final-character wrapping, Unicode, long segments, and both existing maps.

**Stage 2 status (2026-12-28):** implemented with `DialogueParser`, a stateful `Dialog` typewriter and 18 dialogue tests (89 total); grammar/completion rules are documented in [dialogue.md](dialogue.md). Headless tests and Linux/Mono builds pass; windowed dialogue smoke remains unverified.

### 1.4 Repair screen/resource lifecycle

**Issues:** KI-08.  
**Depends on:** 0.2; can be parallel with 1.1–1.3 if changes are isolated.

**Work**

- Make screen transitions transactional and invoke cleanup exactly once.
- Connect game shutdown to state cleanup.
- Assign disposal ownership for manually created graphics resources.
- Roll back or safely isolate failed screen initialization.

**Validation gate**

Lifecycle call counts and resource measurements remain correct across repeated transitions, forced content failures, and game exit.

**Stage 2 status (2026-12-28):** implemented with disposable `IGameState`, transactional `GameStateManager` initialization/change, exactly-once Unload/Dispose cleanup, Startup cleanup wiring, owned texture disposal in `Menu`/`Dialog` and scene cleanup; 7 lifecycle tests pass (89 total). Headless call-count tests and Linux/Mono builds pass; live GPU-memory profiling and windowed exit validation remain unverified.

### 1.5 Decide and implement the supported-platform policy

**Issues:** KI-04, KI-13.  
**Depends on:** Build baseline; product decision required before implementation.

**Decision required**

Choose one of:

- **Windows legacy maintenance:** explicitly support a named Windows/runtime combination and provide controlled fallbacks for unavailable hardware information, audio, and devices.
- **Cross-platform DesktopGL:** abstract OS services, use portable paths, and implement/test non-Windows fallbacks.

**Owner decision (2026-12-26):** Cross-platform **DesktopGL** on **Windows, Linux and macOS**. This requires portable paths and safe fallbacks for WMI, user32, and `Console.Beep`.

**Stage 2 status (2026-12-28):** implemented the platform boundary and portable map paths; 14 platform tests join the existing 58 (72 total), and Linux/Mono Debug/Release builds pass. Windows/macOS runtime and human smoke validation remain pending; containment adapters are temporary until roadmap 4.3/4.4.

**Work after the decision**

- Replace hard-coded map separators with portable path construction if portability is retained.
- Introduce an `ISystemInfoProvider` boundary and a validated system-info DTO instead of passing positional formatted strings to the intro. Keep the legacy provider contained until roadmap 4.3 replaces its direct `System.Management`/WMI implementation with `Hardware.Info`.
- Define deterministic selection/defaults for missing, empty, multi-device, slow, and permission-denied hardware values. Move presentation truncation/parsing out of the provider.
- Isolate keyboard/file introspection behind an explicit capability and consent/restoration policy.
- Introduce one owned audio-service boundary, validate note/clip parameters, and contain playback failures. Keep `Console.Beep` only as a temporary legacy adapter until roadmap 4.4 removes it.

**Validation gate**

The complete smoke suite and every enabled script command pass on every claimed OS/architecture. Provider failures and timeouts produce safe intro values without blocking startup indefinitely. Unsupported capabilities fail gracefully and are accurately documented.

### 1.6 Replace binary map serialization without losing existing scenes

**Issues:** KI-03.  
**Depends on:** 0.2 fixture tests; ideally 1.1 validation states and 1.5 path policy.

**Owner decision (2026-12-22):** the definitive runtime map format should be **binary** (e.g. protobuf or a custom versioned binary layout), not JSON and never `BinaryFormatter`. The Stage 1 JSON export is migration/fixture data only.

**Work**

1. Define a versioned, data-only binary schema with required-field, size, path, text, audio-reference, and collection validation. Preserve the existing beep/synth/PCM flags and add an explicit synth-clip reference rather than overloading `beep_path`.
2. Implement a reader with no arbitrary runtime type activation.
3. Convert the two known maps through a deliberate migration path and retain originals as test inputs.
4. Document map versioning and compatibility policy before adding an external map picker.

**Stage 2 status (2026-12-23):** items 1–4 implemented for v1; see [map-format.md](map-format.md). Items 1.1 and 1.5 have since been implemented (KI-05 on 2026-12-23; cross-platform path policy on 2026-12-28); external picker is still deliberately absent until editor/versioning work.

**Validation gate**

Migrated maps preserve scene behavior; malformed/wrong-version/oversized inputs are rejected safely; full content smoke tests pass. Once this gate is green, `BinaryFormatter` is no longer on any supported map-loading path.

---

## P2 — Correct gameplay and presentation consistency

### 2.1 Make the intro phase machine deterministic

**Issues:** KI-09.  
**Depends on:** 0.2 timing tests; 1.5 if OS information/audio abstractions change.

Implement explicit phase-local timing/counting, restore or intentionally remove credits and phase 0, and decouple boot text lengths. Validate ordered transitions, variable frame deltas, skip behavior, and exactly one final scene transition.

**Stage 2 status (2026-12-29):** restored phase 0 and credits, added explicit per-phase timers/counters and separate `SysInfo`/`tmp` indices, made Enter skip one phase per update, and guarded the final screen factory once. Six intro tests (95 total) and Linux/Mono Debug/Release builds pass; windowed visual/audio intro smoke remains unverified. See [intro.md](intro.md) and KI-09.

### 2.2 Unify render, collision, and viewport geometry

**Issues:** KI-10.  
**Depends on:** 0.2 collision tests; product decision on hitbox style.

**Owner decision (2026-12-26):** use the most optimized approach, with a possible legacy demo toggle. Default collision should use **circle checks**; legacy mode keeps the original **per-pixel behavior, quirks included**. Implementation remains open for this roadmap item.

Derive logical bounds from the same scale/flip transforms used for rendering, update bounds on display changes, and document intentional hitbox sizes. Validate transparent-edge collisions, emitter scale, both player orientations, fullscreen, and supported aspect ratios.

**Stage 2 status (2026-12-29):** implemented default inscribed-circle hitboxes, legacy per-pixel toggle, virtual/render-scaled emitter drawing, and viewport refresh propagation; 4 new geometry tests join collision tests (99 total), and Linux/Mono Debug/Release builds pass. Windowed fullscreen/aspect smoke remains unverified. See [geometry.md](geometry.md) and KI-10.

### 2.3 Correct player and projectile behavior

**Issues:** KI-11, KI-12.  
**Depends on:** 0.2; coordinate with 2.2 for shared movement/geometry code.

- Initialize all player state through one constructor path.
- Specify and test jump/fire input edges, cooldowns, life rules, and fullscreen key handling.
- Initialize generic bullet positions and make angular units/trajectory consistent.
- Convert movement and timers to elapsed-time-based calculations where frame-rate independence is required.

**Validation gate**

Equivalent simulated time produces equivalent movement within tolerance at different update rates; input holds/repeats behave exactly once as specified; projectile spawn/orbit/fire tests pass.

**Stage 2 status (2026-12-29):** implemented common constructor initialization, time-based horizontal/jump/fire movement, press-edge jump/fire, `0.2s` cooldown, 4-bullet cap, `life <= 0` Game Over, viewport floor updates, fullscreen edge handling, initialized projectile positions, degree/radian-correct orbit and time-based fired/player-bullet motion; 7 tests bring the suite to 106. Linux/Mono Debug/Release builds pass; windowed input/smoke validation remains pending. See [player-projectiles.md](player-projectiles.md), KI-11 and KI-12.

### 2.4 Fix low-risk dormant utility defects

**Issues:** KI-18.  
**Depends on:** Utility golden tests; low urgency.

Correct multi-color gradient axes only after expected output is defined. Verify existing one-color UI textures are pixel-identical.

**Stage 2 status (2026-12-29):** normalized gradient axes now use X/(width-1) and Y/(height-1) for 3/4-color backgrounds with documented corner mappings; positive dimensions/color-count validation added; 4 pixel tests verify validation, one/two-color compatibility and 3/4-color axes (110 total). Linux/Mono Debug/Release builds pass; visual UI smoke remains unverified. See [testing.md](testing.md) and KI-18.

---

## P3 — Complete or explicitly withdraw prototype features

### 3.1 Create a feature-support inventory

**Issues:** KI-14.

For each menu option, scene flag, and engine placeholder, choose:

1. Implement and test.
2. Disable visibly with a clear “not available” behavior.
3. Remove through a versioned data/UI change.

Prioritize user-facing honesty over retaining nonfunctional controls. The enemy flag in `scenetest2.wiml`, resolution control, map selection, Game Over presentation, and audio fields need explicit decisions. Keep `beep_bgm`, `synth_bgm`, and `pcm_bgm` visible as planned features only when their implementation tracks below are scheduled; otherwise disable them until roadmap 4.4/4.5 is complete.

**Stage 2 status (2026-12-29):** inventory recorded in [feature-support.md](feature-support.md); nonfunctional Resolution option removed, fixed-map selection relabeled “Cargar Escena Demo”, Game Over presentation/restart/menu implemented, and unsupported map flags produce `FeatureSupport` diagnostics. Three tests bring the suite to 113; Linux/Mono Debug/Release builds pass. See [testing.md](testing.md) and KI-14.

### 3.2 Make the content/output manifest authoritative

**Issues:** KI-15; recheck KI-17.

Classify source-only, experimental, and runtime-required assets. Package both maps only if both are supported; compile/load VHS only if the effect is implemented and licensing is cleared. Add an output allowlist and content-load smoke test.

**Stage 2 status (2026-12-29):** `content-manifest.txt` is authoritative for all tracked asset files (9 runtime content, 1 runtime map; `scenetest2.ubm`/fixtures/source material excluded; VHS experimental excluded). `Content.mgcb` and project Content items now match; `tools/verify-output.sh` enforces output allowlist; 2 manifest/smoke tests bring suite to 115; Linux/Mono Debug/Release builds pass. KI-17 notices/provenance rechecked and drafted in `THIRD_PARTY_NOTICES.md`; full legal clearance/root license and actual OS/package smoke remain open. See [content-manifest.md](content-manifest.md), [testing.md](testing.md) and KI-15/KI-17.

### 3.3 Define the retro-audio content and behavior contract

**Issues:** KI-14; prepares the audio implementation in 4.4 and 4.5.  
**Depends on:** 1.3 for script parsing and 1.6 for new persistent audio references; can otherwise be designed in parallel.

**Work**

- Specify the existing note-sheet semantics, including rests, frequency/duration ranges, stop/retrigger behavior, and whether the legacy 32 Hz dialogue beep is preserved now that `Console.Beep` limits no longer apply.
- Define a small, deterministic FM clip/event format for the first synth release: tempo, sample-timed register/event scheduling, note on/off, instrument patches, looping, and end-of-clip behavior. Do not require General MIDI or PMD/FMP compatibility for the MVP.
- Version instrument/clip assets, validate sizes and event ordering, and record asset provenance/licenses.
- Define scene/script commands for play, stop, loop, volume, and transitions among beeper, synth, and future PCM channels without allowing unbounded queued playback.
- Capture reference note sequences and short original FM clips for regression/listening tests.

**Validation gate**

The data/behavior contract covers every enabled scene audio flag and existing `_us_beep*` command. Invalid clips are rejected safely, and all included audio/instrument assets have redistribution clearance.

**Stage 2 status (2026-12-29):** implemented `RetroAudioContract` validators and reference note/FM clip fixtures; legacy 32 Hz preserved, note ranges/limits documented, `USAGIFM 1` format/limits/loop/end validated, channels/commands/queue policy defined, and project-authored reference assets documented as cleared; 4 tests bring suite to 119. Linux/Mono Debug/Release builds pass; actual audio playback remains 4.4/4.5 and listening/OS validation pending. See [audio-contract.md](audio-contract.md) and KI-14.

### 3.4 Define the Structures editor scope and document workflow

**Issues:** KI-03, KI-14, KI-16; prepares the ImGui editor in 4.6.  
**Depends on:** 1.6 safe versioned scene schema; coordinate with 3.3 for audio asset references.

**Work**

- Scope the first editor to the `Structures` document model: current `scene` values (player/background/FX/enemy flags, enemy collection, beep/synth/PCM settings, asset references, and dialogue text) and their safe-schema successors. Do not serialize arbitrary live `Player`, `Enemy`, or projectile objects.
- Replace the untyped `ArrayList` enemy collection with validated typed entries before enabling enemy editing. Keep `notesbeeper` out of the initial editor because it is unused and has no public document contract; expose note/FM clip editors only after 3.3 defines real data types.
- Specify a host-independent editor document/session API with new/open/save/save-as, validation, dirty-state tracking, undo/redo, atomic save plus backup, and explicit handling of read-only/write-failed files. Never save through `BinaryFormatter` or silently overwrite the original fixture maps.
- Define in-game preview/reload behavior, content-root-relative asset picking, background preview, dialogue preview, and validation/error panels. Live gameplay inspection, if later desired, is a separate read-only debug feature rather than part of scene persistence.
- Choose an in-game development overlay as the first host. Evaluate a standalone desktop host only after the shared document and ImGui panels work in-game; standalone delivery is optional, not a second independently implemented editor.

**Validation gate**

Editor workflows and typed fields cover every supported safe-schema property. Round-trip fixtures prove that load -> edit -> save -> reload preserves data without arbitrary type activation, invalid assets are reported before save, and the same document/session API can be driven without MonoGame or ImGui.

**Stage 2 status (2026-12-29):** implemented the host-independent `SceneDocument`/`SceneEditorSession` API with typed enemy entries, every safe-schema field, undo/redo/dirty tracking, validation including content-root assets, atomic save + `.bak` backup, protected-fixture/read-only/write-failed handling, preview snapshot and reload; 5 headless tests bring suite to 124. Linux/Mono Debug/Release builds pass; the ImGui overlay was subsequently implemented in P4.6. See [editor-scope.md](editor-scope.md).

### 3.5 Run a prototype release candidate

**Depends on:** All intended P0–P3 scope.

- Execute clean builds, automated tests, content tests, and the full OS smoke matrix.
- Review output files, third-party notices, signing, and version identity.
- Record known limitations; do not silently label unfinished features as supported.

**Stage 2 status (2026-12-29):** clean Linux/Mono and Windows/MSBuild builds, 124 tests, content/output allowlist checks and human Release smoke on Linux and Windows (parity confirmed) passed and are recorded in [release-candidate.md](release-candidate.md); macOS is explicitly skipped. KI-17 notices/license decisions, KI-02 version/archive policy and KI-16 GitHub Actions Linux CI are implemented; unsigned Windows/Linux archives are verified locally and in CI; P4-scoped runtime audio/editor/WMI validation remains open, and archives carry the documented prototype limitations.

---

## P4 — Modernize and integrate hardware, audio, and tooling only after the baseline is green

### 4.1 Select target versions and libraries through small spikes

**Prerequisites:** Safe map format (1.6), regression tests (0.2), and a known-good legacy reference build.

Evaluate a currently supported .NET target and a deliberately selected MonoGame release. Confirm content-pipeline support for existing sprite fonts/textures/shaders, DesktopGL native dependencies, input/audio behavior, and the chosen OS matrix. Pin all selected versions and record licenses. Do not default to “latest” without compatibility evidence.

Include isolated spikes for the candidate libraries listed in [dependencies.md](dependencies.md#7-planned-integration-direction-not-yet-installed):

- `Hardware.Info` for the system-info provider.
- Spice86 PC Speaker/PIT components plus `Spice86.Audio`, or an equivalent managed PC Speaker renderer and the selected MonoGame audio output.
- `NukedOPL3Sharp` as the preferred C# Nuked-OPL3 core, with Spice86's OPL implementation as the fallback candidate.
- `ImGui.NET` plus a maintained, version-matched MonoGame renderer/input adapter for the Structures editor. Compare a maintained integration package with adapting the official XNA/MonoGame sample renderer; do not select an abandoned wrapper solely for convenience.

Verify that every selected component works on each claimed OS/architecture and has acceptable package/transitive licenses. For audio components, verify embedding without a complete DOS VM, deterministic PCM, and real-time CPU/allocation budgets. For ImGui, additionally verify native `cimgui` loading per runtime identifier, renderer/MonoGame API compatibility, font/UTF-8 support, DPI scaling, and keyboard/mouse capture. Select one mutually compatible .NET/MonoGame/library version set; do not add packages to the legacy .NET Framework 4.5 projects merely because a NuGet restore appears possible.

**Owner decision (2026-12-29 — refines the generic guidance above; NOT STARTED):** instead of one single MonoGame/.NET version set, select **two pinned host stacks sharing a `netstandard2.0` Core**: modern **`net10.0` + `MonoGame.Framework.DesktopGL` 3.8.6.1** and time-boxed legacy **`net48` + `MonoGame.Framework.DesktopGL` 3.6.0.1625** (fallback `net472` if 4.8 fails with MonoGame 3.6; never `4.5`). Candidate versions verified from NuGet metadata for the spikes: `Hardware.Info` 110.0.0.1 (MIT, `netstandard2.0`), `ImGui.NET` 1.91.6.1 (has `netstandard2.0` target), `NukedOPL3Sharp` 1.3.1 (`net10.0`/`net8.0`/`netstandard2.1`, `LGPL-2.1-only` — **modern host only**, never in `net48` or `netstandard2.0` Core). Full spike checklist in [p4-migration-plan.md](p4-migration-plan.md).

### 4.2 Migrate in small, reversible steps

Suggested order:

1. Move `Structures`/the new map DTOs to an SDK-style supported target while retaining compatibility tests.
2. Migrate game project format and explicit dependencies without changing gameplay.
3. Replace the machine-wide MonoGame installation assumptions with pinned package/tool restore.
4. Replace direct `System.Management`/WMI use with `Hardware.Info` (4.3), retain `user32` only behind its platform capability, and port threading and manifest/publishing behavior according to the P1 platform policy.
5. Replace `Console.Beep` with the shared software-audio pipeline (4.4), then implement the OPL3-like synth (4.5) in a separate feature commit.
6. Add the editor document/UI layers and in-game ImGui host (4.6) without coupling the runtime `Structures` schema to editor or rendering packages. Evaluate the standalone host from the same code afterward.
7. Update content build and CI; compare generated assets and runtime behavior against the baseline.

Each step should build and pass tests independently. Avoid mixing broad naming/style cleanup into migration commits.

**Owner decision (2026-12-29 — PLANNED, NOT STARTED):** the Core target for step 1 is **`netstandard2.0`** in a new `UsagiEngine.Core` project with **zero MonoGame references**. Alongside migrating `Structures`/map/editor code first, extract pure gameplay simulation behind Core ports, then build **two separate executables**: time-boxed legacy **`net48`** (MonoGame 3.6.0.1625, `net472` fallback only if needed) and primary **`net10.0`** (MonoGame 3.8.6.1). Never load both MonoGame versions in one process. Content `.xnb` files are rebuilt per host pipeline and `tools/verify-output.sh` gains explicit per-host/per-configuration allowlists (normal player vs dev/tools builds). Ordered extraction steps and test strategy are in [p4-migration-plan.md](p4-migration-plan.md) (sections 3, 7 and 9).

### 4.3 Replace direct WMI queries with `Hardware.Info`

**Issues:** KI-04, KI-13, KI-16.  
**Depends on:** 1.5 provider/DTO boundary and 4.1–4.2 compatible target/package restore.

**Work**

- Add the pinned `Hardware.Info` package behind `ISystemInfoProvider`; remove the game project's direct `System.Management` reference, `ManagementObjectSearcher` code, and manual WMI object lifetime handling.
- Refresh only BIOS, CPU, computer-system, and memory data required by the intro—never `RefreshAll()`—and map the results into the validated DTO. Keep formatting, unit conversion, truncation, and fallback text in the presentation layer.
- Define deterministic multi-CPU/BIOS selection and safe handling for null, empty, malformed, nonnumeric, unavailable, and permission-denied values. Preserve the BIOS-date, CPU-name/core/clock, memory, manufacturer, and model information needed by the current intro without fixed-position string assumptions.
- Run potentially slow discovery outside the render/update path with an explicit timeout/fallback policy. Do not create unbounded foreground threads or allow provider exceptions to prevent New Game.
- Record that **`Hardware.Info` still uses WMI internally on Windows**; this replaces application-owned WMI queries and adds Linux/macOS providers, but does not make Windows independent of WMI. Select `Hardware.Info.Aot` only if AOT/trimming becomes a requirement and its separate trade-offs are validated.

**Validation gate**

Provider fixtures cover missing/null/short/nonnumeric and multi-device data, slow/failing discovery, and exact intro formatting. No direct `System.Management` usage remains in game source. The intro reaches gameplay with safe fallback values on every supported OS, and clean-package restore plus third-party notices pass in CI.

**Owner decision (2026-12-29 — IMPLEMENTED IN P4.3 2026-12-29):** `Hardware.Info` is delivered on **both** hosts (modern `net10.0` and time-boxed legacy `net48`) using pinned **`Hardware.Info` 110.0.0.1** (`MIT`, `netstandard2.0` verified) behind shared `UsagiEngine.Platform` implementing `ISystemInfoProvider` with the existing timeout/fallback policy. P4.1 verified `System.Management` 8.0.0 binding on Windows `net48` (unverified at runtime on Windows) and non-WMI discovery on Linux Mono, and P4.3 added transitive DLLs to per-host allowlists/notices/archives. See [p4-migration-plan.md](p4-migration-plan.md) (section 4.3).

**Implementation status (2026-12-29, branch `Stage2-P4`): COMPLETE on both hosts.** Implemented in `UsagiEngine.Platform` (`netstandard2.0;net48`) with Hardware.Info `110.0.0.1`, Core `SystemInfoHardwareMapper`, selective BIOS/CPU/computer-system/memory refreshes, no direct application `System.Management` references or WMI query objects, per-host transitive allowlists/notices, 3 new deterministic tests (131 total) and `PlatformAdapterSmoke` pass on Linux `net10.0` and `net48`/Mono; Windows WMI binding and interactive runtime remain unverified.

### 4.4 Replace `Console.Beep` with software PC Speaker emulation

**Issues:** KI-13, KI-14, KI-16.  
**Depends on:** 3.3 audio contract, 4.1 audio spike, and one owned audio lifecycle from 1.5.

**Work**

- Prefer Spice86's PC Speaker/PIT implementation when its components can be reused independently; otherwise implement the equivalent managed 8253/PIT square-wave renderer. Use `Spice86.Audio` or MonoGame streaming audio for output based on the spike. Do not run a complete Spice86 DOS machine just to play a beep.
- Convert each note/rest to sample-accurate speaker gate/counter events and render PCM at a fixed sample rate. Preserve the defined legacy note sequences without `Thread.Sleep`, `Console.Beep` frequency restrictions, or one foreground thread per request.
- Replace `BeepThreading` and static thread ownership with a queued beep voice in `NeoRetroAudioEngine`. Define play/stop/retrigger semantics, bounded queues, cancellation on screen changes/exit, volume/mute controls, and clean device disposal.
- Mix beeper, FM, and future PCM voices through one shared mixer with headroom/limiting and explicit channel ownership. Device-open or playback failure must degrade to silence and log diagnostics without crashing gameplay.
- Keep synthesis deterministic and independently renderable to memory/WAV for tests; audio-device callbacks must not run game logic or perform unbounded allocation/blocking.

**Validation gate**

Automated PCM tests cover existing 32/80/98/130/146/155 Hz material, rests, invalid/overflow values, note duration, stop/retrigger, queue bounds, and shutdown. Output has no NaN/clipping or unexpected background threads. Listening tests confirm PC Speaker character and acceptable latency on all supported OSes, while CI passes with a silent/dummy audio device. No `Console.Beep` calls remain.

**Implementation status (2026-12-29, branch `Stage2-P4`): COMPLETE for deterministic Core/host wiring; live listening pending.** `UsagiEngine.Core/SharedAudioMixer.cs` provides `PcSpeakerSequence`/`PcSpeakerSynth`, fixed three-channel `SharedAudioMixer`, deterministic `PcmAudioConverter` (PCM16/WAV) and pull-driven `SharedRetroAudioService` (bounded one-slot pending replacement, 512-frame preallocated blocks, volume/mute, failure silence, stop/dispose). `4thof4th/5_OtherEngines/MonoGameAudioOutput.cs`/`MonoGameRetroAudioService.cs` connect it to both hosts via `DynamicSoundEffectInstance`; `GameStateManager`/`Startup.UnloadContent` stop/shut down audio. 8 new tests (138 total) pass; no `Console.Beep`/per-request threads remain. Listening/OS audio-device smoke and `beep_bgm` scene loading remain open.

### 4.5 Implement OPL3-like FM synthesis for PC-9801-inspired audio

**Issues:** KI-14, KI-15, KI-16.  
**Depends on:** 3.3 clip/instrument contract and 4.4 shared mixer/output.

**Work**

- Implement the empty `SynthEngine` path with the pinned `NukedOPL3Sharp` core (or the validated equivalent C# OPL3 core). Drive its register interface directly; the chip core alone is not a music player.
- Add a deterministic sample-based event scheduler and synth driver for tempo, 2-op/4-op voice allocation, note on/off, instrument/carrier volume, pitch/frequency changes, channel panning, percussion when enabled by the clip contract, loop points, and all-notes-off reset.
- Supply an original or redistribution-cleared instrument bank and clips that evoke the requested PC-9801-style FM sound. Connect `synth_bgm` and the new synth-clip reference to actual loading/playback; missing or disabled assets must fail visibly in diagnostics and safely at runtime.
- Resample the chip's stereo PCM into the shared mixer, apply headroom before summing with beeper/PCM, and expose independent FM/master volume, mute, stop, pause, and transition behavior. Reuse buffers and keep register generation, sequencing, mixing, and device output separately testable.
- Label the feature **OPL3-like / PC-9801-inspired**, not cycle-accurate PC-9801 audio. OPL3 (YMF262) is not the YM2608/OPNA used by common PC-9801 sound hardware and does not provide OPNA's SSG/ADPCM identity. If authentic PC-9801 playback later becomes a requirement, evaluate a maintained C# YM2608 core or a controlled binding to a core such as `ymfm` as a separate OPNA/SSG/ADPCM track.

**Validation gate**

Golden PCM/register-log tests prove deterministic note timing, patch changes, pitch, looping, voice stealing, reset, and stereo output against pinned references. Tests include malformed clips, missing banks, rapid scene transitions, simultaneous beeper/FM playback, and long-run underrun/allocation checks. Manual listening confirms the intended retro-FM character on every supported OS, all assets/notices are packaged, and no silent placeholder remains behind an enabled `synth_bgm` flag.

**Implementation status (2026-12-29, branch `Stage2-P4`): COMPLETE for modern deterministic/golden playback; live listening pending.** Core `FmSynth.cs`/`FmClipPlayback.cs` implement the `IFmSynth`/`FmPatch`/`StubFmSynth` contract, patch translation, event scheduler/looper, raw-register capability handling and content clip loader; `UsagiEngine.Fm.Nuked` adapts unmodified separate `NukedOPL3Sharp.dll` 1.3.1 modern-only; `sceneLoader` loads `synth_bgm` clips and appends diagnostics for missing/invalid clips; legacy host/archives use only `StubFmSynth`/no Nuked and FeatureSupport reports the legacy stub. 8 Core tests (146 total) + 5 modern `FmAdapterTests` pass; modern archives carry LGPL text/source/build/relink materials, legacy archives do not.

**Owner decision (2026-12-29 — Option B, IMPLEMENTED IN P4.5 2026-12-29):** FM uses `NukedOPL3Sharp` **1.3.1** only on the modern **`net10.0`** host behind Core's `IFmSynth` boundary, dynamically linking an **unmodified separate `NukedOPL3Sharp.dll`**. On the legacy **`net48`** time-boxed host, use a **simple silent `StubFmSynth` stub** — do **not** implement a second FM synthesizer there. Legacy `synth_bgm` remains unsupported/diagnosed via host-aware `FeatureSupport` (never silently claimed to play), which intentionally satisfies the feature-honesty rule on legacy through explicit unavailability rather than fake playback. `IFmSynth` (`netstandard2.0`, no MonoGame/Nuked types, plain `float[]` PCM buffers, 4-op `FmPatch`, `int` register address for OPNA `>= 0x100` banks, `SynthCapabilities`) must stay OPNA-forward compatible so a future OPNA backend can run on both hosts. Usagi code is Apache-2.0; Nuked stays `LGPL-2.1-only` (separate-DLL dynamic linking only, full license text, notices, exact corresponding source and relink docs in modern archives containing it; never in Core, never ILMerged/embedded, never modified-and-relicensed). `USAGIFM 1` v1 OPL3 register patches must not be blindly replayed into OPNA registers. Full contract and packaging checklist in [p4-migration-plan.md](p4-migration-plan.md) and [audio-contract.md](audio-contract.md) section 6.

### 4.6 Implement an ImGui Structures editor (in-game first, standalone optional)

**Issues:** KI-03, KI-14, KI-15, KI-16.  
**Depends on:** 1.4 lifecycle cleanup, 1.6 safe scene persistence, 3.4 editor contract, and 4.1–4.2 compatible runtime/renderer spike. Audio-specific editors additionally depend on 3.3.

**Work**

- Keep `Structures` limited to data/schema code. Add a host-independent editor document/session layer for validation, commands, undo/redo, dirty state, and safe file I/O; put reusable ImGui panels/view models in a separate tools layer so neither the game simulation nor standalone host owns persistence rules.
- Integrate the pinned `ImGui.NET`/MonoGame adapter as an explicitly owned tools overlay. Draw it after the scene, restore any changed graphics/rasterizer/blend/depth/sampler/viewport state, rebuild fonts/textures when required, and dispose renderer resources during screen/game shutdown.
- Provide explicit editors for every supported scene property: Boolean flags, validated background/audio asset references, multiline dialogue, and typed enemy entries/collections. Use schema metadata or handwritten property panels rather than reflection over private `BinaryFormatter` fields. Display unsupported/legacy values read-only instead of discarding them during save.
- Implement new/open/save/save-as, a validation-error panel, undo/redo, dirty-close confirmation, atomic save with backup, and schema-version migration through the same safe reader/writer used by the game. Restrict asset selection to approved content roots and never execute map content.
- Add an in-game debug/tools toggle with clear edit/preview mode. While ImGui wants keyboard/mouse input, prevent gameplay and global shortcuts from receiving it; define pause/simulation behavior so editing cannot mutate a collection during gameplay iteration. Preview from a cloned validated document and make live reload transactional with rollback on failure.
- Ship the overlay only in a development/tools configuration or behind an explicit opt-in tools build; normal player builds must not expose file-writing/editor controls. Package native `cimgui`, fonts, renderer notices, and platform runtime assets only for configurations that include the editor.
- After the in-game MVP, optionally add a thin standalone MonoGame tools host reusing the same document layer and ImGui panels. Supply portable file-dialog/path services and verify feature parity; do not create a second editor implementation or delay the in-game editor for this optional host.

**Validation gate**

Round-trip tests cover migrated versions of both existing maps, every supported field, Unicode/multiline text, empty/null collections, typed enemies, invalid asset paths, schema versions, undo/redo, dirty state, failed writes, and atomic backup recovery. Interactive tests cover input capture, gameplay pause/preview/reload, resize/fullscreen/DPI changes, repeated overlay/scene transitions, and resource cleanup. A normal release remains unchanged with the editor disabled; a tools build works on every claimed desktop OS, and standalone output—if shipped—produces byte-equivalent documents to the in-game host for the same edit sequence.

**Owner decision (2026-12-29 — IMPLEMENTED IN P4.6 2026-12-29):** the in-game ImGui overlay runs on **both** hosts during the legacy time-box (`net48` + MonoGame 3.6 and `net10.0` + MonoGame 3.8.6.1) only when the explicit tools property `UsagiTools=true` is set. Shared panels/controller live in `UsagiEngine.Tools` (`netstandard2.0`, `ImGui.NET 1.91.6.1`) over Core `SceneEditorSession`/`SceneDocument` and `SceneEditorController`; per-MonoGame-version renderers/input adapters are compiled separately into each host (`UsagiEngine.MonoGame36` / `UsagiEngine.MonoGame38`). Normal player builds and normal archives exclude editor controls, `UsagiEngine.Tools.dll`, `ImGui.NET.dll` and native `cimgui` via the per-host `tools/verify-output.sh` allowlists; tools builds use separate `bin-tools/` outputs and produce separate `*-tools-*` archives with ImGui.NET/Dear ImGui/cimgui MIT notices. F10 toggles the overlay, pauses simulation/input isolation while open, and supports edit/preview modes, all safe-schema fields, content-root asset picking, validation-blocked atomic `.ubm` save + `.bak`, dirty-close confirmation, transactional reload, dialogue/background preview and complete renderer/input/font/preview resource disposal. See [editor-tools.md](editor-tools.md), [editor-scope.md](editor-scope.md) section 3 and [p4-migration-plan.md](p4-migration-plan.md) section 4.6. Validation: 150 headless tests (including controller/asset/dialogue-preview/source-wiring and runtime debug/player/status/map-replacement tests), `EditorToolsSmoke` passes on `net10.0` and `net48`/Mono, both hosts' normal and tools Debug/Release builds pass allowlists, and package archives are verified locally. Interactive window/GPU rendering, live input capture, DPI/resize/fullscreen behavior and Windows/macOS tools runtime remain unverified in this headless environment. **2026-12-30 follow-up:** added the ImGui **Runtime Debug (Tools)** panel replacing `sceneLoader`'s SpriteBatch debug fields in tools builds (life, position, viewport, game status, emitter/bullet counts, feature diagnostics), `sceneLoader` debug-mode/player-life-position/game-status overrides, and validated **Load map in game** replacement through `GameStateManager.ChangeScreen` (failed load keeps current screen); the OS cursor is shown while the overlay is open and restored on close/disposal.

### 4.7 Reduce architectural coupling after behavioral parity

Once tests are green, consider:

- Constructor injection for game-state/content/OS/audio services.
- Pure simulation components separated from MonoGame rendering and static input.
- Immutable scene DTOs and validated runtime entities.
- Explicit resource ownership and centralized display/viewport state.
- Removal of unused template references and dead placeholders only after feature decisions.

These are maintainability improvements, not prerequisites for the correctness fixes.

**Owner decision (2026-12-29 — PLANNED, NOT STARTED):** simulation-to-MonoGame decoupling starts earlier as part of extracting `UsagiEngine.Core` (`netstandard2.0`, no MonoGame reference) in 4.2b, because Core cannot reference `MonoGame.Framework`. Step 4.7 then finishes constructor injection, immutable DTO cleanup and dead-template removal across both hosts after parity is green (without extending the legacy host past its section-8 retirement gate in [p4-migration-plan.md](p4-migration-plan.md)).

---

## Final ordered backlog

| Rank | Deliverable | Priority | Issues | Release/merge gate |
|---:|---|:---:|---|---|
| 1 | Reproducible legacy builds plus documented signing/versioning | P0 | KI-01, KI-02 | Two clean environments build with no undocumented manual inputs |
| 2 | Characterization tests plus recorded gameplay smoke baseline | P0 | KI-16 | Tests execute and reproduce the critical defects |
| 3 | Trusted-map containment and asset/license inventory | P0 | KI-03, KI-17 | No unsafe external-map claim; distribution obligations known |
| 4 | Safe scene loading/error states and stream disposal | P1 | KI-05 | Missing/corrupt/optional-data scenes cannot crash or leak handles |
| 5 | Deterministic battle removal | P1 | KI-06 | Collision/removal edge and stress tests pass |
| 6 | Bounds-safe dialogue parser | P1 | KI-07 | Existing and adversarial scripts pass without invalid indexing |
| 7 | Symmetrical state/resource lifecycle | P1 | KI-08 | Repeated/failed transitions and exit clean up exactly once |
| 8 | Documented OS support and safe OS/audio integrations | P1 | KI-04, KI-13 | Full smoke suite passes on every claimed platform |
| 9 | Versioned safe map format and migration of existing maps | P1 | KI-03 | No supported path uses `BinaryFormatter`; malformed maps are rejected |
| 10 | Deterministic intro/credits flow | P2 | KI-09 | Timing/phase tests and visual smoke test pass |
| 11 | Consistent collision/render/viewport geometry | P2 | KI-10 | Scale, flip, fullscreen, and aspect-ratio tests pass |
| 12 | Correct player input and projectile simulation | P2 | KI-11, KI-12 | Input, life, trajectory, and frame-rate tests pass |
| 13 | Dormant utility cleanup | P2 | KI-18 | Gradient golden tests pass; existing UI unchanged |
| 14 | Explicit feature and runtime-content inventory | P3 | KI-14, KI-15 | Every exposed option/asset is implemented, scheduled, or clearly excluded |
| 15 | Versioned beeper/FM clip, instrument, and playback behavior contract | P3 | KI-14 | Existing beeps and every enabled audio flag have validated, deterministic semantics |
| 16 | Structures editor scope and host-independent document workflow | P3 | KI-03, KI-14 | Every supported scene field has typed editing/validation and safe round-trip semantics |
| 17 | Prototype release candidate with notices/signing/versioning | P3 | KI-14 through KI-17 | Clean release checklist and full support-matrix validation |
| 18 | Pinned .NET/MonoGame modernization and library spikes in reversible stages | P4 | Cross-cutting | Behavioral parity and green tests after every migration step |
| 19 | `Hardware.Info` system-info provider replacing direct WMI | P4 | KI-04, KI-13 | No direct WMI code remains; fallback/multi-device/OS tests and intro smoke pass |
| 20 | Spice86 or equivalent software PC Speaker plus shared audio mixer | P4 | KI-13, KI-14 | No `Console.Beep`/per-beep threads remain; deterministic PCM and lifecycle tests pass |
| 21 | `NukedOPL3Sharp`-backed FM synth and PC-9801-inspired audio content | P4 | KI-14, KI-15 | `synth_bgm` plays validated clips through the mixer; golden/listening/license gates pass |
| 22 | ImGui Structures editor with in-game host and optional standalone host | P4 | KI-03, KI-14, KI-15 | Safe round trips, input/resource isolation, and tools/release packaging tests pass |

**Recommended immediate next action:** execute roadmap item 1 in a clean legacy Windows environment, then item 2 before changing production logic. Do not begin with a framework upgrade or broad rewrite.
