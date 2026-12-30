# Characterization and Binary Map Tests (Stage 2)

**Date:** 2026-12-23 (updated 2026-12-28)
**Branches:** `stage2-characterization-tests` (Step 1), `stage2-ki03-binary-map` (KI-03), `stage2-ki05-safe-scene-loading` (KI-05 and subsequent work)
**Scope:** Step 1 characterization tests for map data, dialogue and collision behaviour plus later tests for KI-03 binary maps, KI-05 scene loading/error recovery, KI-04/KI-13 platform boundaries (including P4.3 Hardware.Info mapping/source guards and P4.4 PC Speaker/mixer/lifecycle tests), KI-06 deterministic battle updates, KI-07 dialogue parser, KI-08 screen/resource lifecycle, KI-09 intro phase machine, KI-10 render/collision/viewport geometry, KI-11/KI-12 player/projectile behavior, KI-18 utility gradients, KI-14 feature-support/audio contract, KI-15 content manifest and P3.4 editor document/session API. KI-03 replaced runtime `BinaryFormatter` loading with `.ubm`; KI-05 added explicit results/states; KI-04/KI-13 added provider/fallback boundaries; KI-06 split battle updates into stable phases; KI-07 replaced dialogue index arithmetic with a bounds-safe parser; KI-08 made screen transitions transactional with exactly-once disposal; KI-09 made intro phases time-based/reset-safe and restored credits/phase 0; KI-10 added circle-by-default geometry with a legacy per-pixel toggle and viewport refresh; KI-11/KI-12 added constructor initialization, time/edge-based player controls and projectile orbit/fired motion; KI-18 normalized 3/4-color gradient axes and validation; KI-14 added unsupported-flag diagnostics, Game Over/menu honesty and audio contract validators; KI-15 added the authoritative content/output manifest and allowlist; P3.4 added the host-independent Structures editor document/session API. Other Stage 2 steps (for example modern framework migration) were not implemented.

## 1. Purpose

These tests began as characterization tests capturing legacy behaviour before fixes. Defects already addressed in Stage 2 (KI-03, KI-05, KI-06, KI-07, KI-08 and KI-04/KI-13 boundaries) now have regression tests for the corrected contracts; remaining defects such as KI-10 collision geometry still have tests asserting current quirks until their roadmap item is implemented.

## 2. Test architecture

The test project is `tests/CharacterizationTests/CharacterizationTests.csproj`:

- **Legacy .NET Framework 4.5 console runner**, dependency-free, with a small custom assertion/runner implementation (`TestFramework.cs`, `Program.cs`). No NuGet packages or new libraries were added.
- **Runs on this host with Mono 6.8** (`xbuild` + `mono`). It does not require a GPU, display server, audio device, WMI, `user32.dll` or network access.
- **Map tests reference `ClassLibrary1/Structures.csproj` directly**, so the legacy `scene` DTO/`BinaryFormatter` fixture compatibility is exercised against the preserved `.wiml` files, and the new `SceneMapReader`/`SceneMapWriter` v1 format is exercised against the migrated `.ubm` files and malformed raw payloads.
- **Dialogue, collision, scene-loading, lifecycle, intro, geometry, player/projectile and platform-logic tests link the actual production source files** (`4thof4th/1_Class/3_Intro.cs`, `4thof4th/1_Class/5_Dialog.cs`, `4thof4th/1_Class/DialogueParser.cs`, `4thof4th/1_Class/4_sceneLoader.cs`, `4thof4th/4_GameStates/*`, `4thof4th/6_Utils/utils.cs`, `4thof4th/6_Utils/CollisionGeometry.cs`, `4thof4th/6_Utils/GamePaths.cs`, `4thof4th/6_Utils/InputEdges.cs`, `4thof4th/5_OtherEngines/HostServices.cs`, `4thof4th/2_CharacterStructure/{character,Player,Enemy}.cs`, `4thof4th/3_BulletStructure/{BulletGeneric,PlayerBullet,BulletEmisor}.cs`) into the test assembly. Windows-only WMI/user32 implementations are not linked into the Linux test assembly. Production `Menu` is represented by `TestMenuStub` in headless tests; its texture-disposal/viewport-layout code is compiled in the game build but not exercised through the stub.
- **`MonoGameShim.cs`** is a test-only compatibility shim implementing only the MonoGame value types, content-loading test hooks, and no-op graphics/input members referenced by those files. It is not loaded by the game and is not a replacement for MonoGame.
- **`TestMenuStub.cs`** supplies a headless `_4thof4th.Class.Menu` stand-in to verify that error recovery constructs, initializes and loads a menu screen through `GameStateManager`; the production `Menu` rendering/content is unchanged and not runtime-tested.
- **`TestDoubles.cs`** replaces the host-side `NEIO` and `NeoRetroAudioEngine` classes used by `Dialog`, recording/returning deterministic values (including keyboard-LED restore requests and audio stop/shutdown calls) instead of touching user32, files or environment variables. Platform/audio logic is separately exercised through portable production classes/fakes in `PlatformTests.cs`/`AudioPlaybackTests.cs`; live host audio-device calls remain unexecuted headlessly.
- Tests read the original repository map fixtures in place (`4thof4th/maps/scenetest.wiml`, `scenetest2.wiml`) and the new migrated binary maps (`scenetest.ubm`, `scenetest2.ubm`); originals are untouched and both sets are preserved.

## 3. Running the tests

From the repository root on Linux with Mono:

```sh
./tests/run-tests.sh
```

Equivalent explicit commands:

```sh
xbuild tests/CharacterizationTests/CharacterizationTests.csproj /nologo /verbosity:minimal
mono tests/CharacterizationTests/bin/Debug/CharacterizationTests.exe
```

An optional substring argument filters test names, e.g. `./tests/run-tests.sh Dialogue_auto_wrap`. The process exits non-zero if any test fails. On Windows, the same legacy `.csproj` builds with VS 2017 MSBuild and the resulting `.exe` runs directly on .NET Framework 4.8 (verified on the Stage 1 Windows VM at 124/124 tests before later 2026-12-29 regression tests; Windows has not been re-run for the current 150-test total here). Console smoke runners are also run in CI: `PlatformAdapterSmoke` (Hardware.Info on net48/Mono + net10.0), `FmAdapterTests` (Nuked FM golden/panning/4-op/scheduler tests on net10.0) and `EditorToolsSmoke` (shared ImGui editor UI on net10.0 + net48/Mono).

P4.3 also adds `tests/PlatformAdapterSmoke` (`net10.0;net48`), run separately from the headless console suite and in CI:

```sh
dotnet build tests/PlatformAdapterSmoke/PlatformAdapterSmoke.csproj -c Debug --nologo -v:q
dotnet tests/PlatformAdapterSmoke/bin/Debug/net10.0/PlatformAdapterSmoke.dll
mono tests/PlatformAdapterSmoke/bin/Debug/net48/PlatformAdapterSmoke.exe
```

This smoke verifies the real `Hardware.Info` 110.0.0.1 provider on Linux for both host dependency graphs (`net10.0` package graph and `net48`/Mono framework graph) and requires a successful non-zero-memory snapshot. Windows/macOS provider execution remains unverified.

P4.5 adds the modern-only FM adapter test runner:

```sh
dotnet run --project tests/FmAdapterTests/FmAdapterTests.csproj -v:q
```

It exercises the real pinned `NukedOPL3Sharp.dll` through `UsagiEngine.Fm.Nuked` and Core's scheduler (deterministic golden PCM hashes, stereo panning, reset/note-off/pitch/4-op, loop continuation, bounded beeper+FM mixing).

## 4. Characterized behaviour

### Map data (7 tests)

- Both `.wiml` fixtures deserialize with `BinaryFormatter` into `Structures.scene`; all ten private fields/properties and values are asserted, including exact dialogue text, null `enemylist` in both maps, `Enemy=true` with null list in `scenetest2` (KI-14), and nine semicolon-separated dialogue segments with `_us_kbr_en_` / `_us_beep2_` in `scenetest`.
- Private field names/types and `[Serializable]` metadata are asserted; payloads identify `Structures, Version=1.0.0.0` and type `scene` (KI-03 migration sensitivity).
- Constructor/property mapping to private fields (including `FX1` → `FX` and `Pcm_bgm`) and a full `BinaryFormatter` round-trip with a populated `ArrayList` are covered.
- Malformed inputs (empty, truncated, garbage) raise `SerializationException`; an unexpected serializable root (a `string`) deserializes without type enforcement and only becomes `null` through the loader's `as scene` cast (relevant to KI-03/KI-05).

### Dialogue parsing (18 tests, KI-07)

- Constructor splits on `;`, accepts empty/trailing segments, and throws `NullReferenceException` on `null` text before allocating its texture.
- Typewriter timing preserves the initial-delay update and one visible unit per timed update; `Z` advances completed segments and clears the screen, is ignored while incomplete, and repeated `Z`/`Enter` after completion is safe. `Enter` skips immediately using the supplied `KeyboardState` (static `Keyboard.Current` is ignored).
- Empty, trailing and command-only segments wait for `Z` consistently.
- Auto-wrap keeps the legacy 20-unit/next-space newline rule but tracks source position independently: the final source character is still typed after the inserted newline, and reaching the wrap threshold at the final character no longer indexes past the end.
- Long text (300 characters) types completely without the former >=256-character byte-position wrap; Unicode text preserves surrogate pairs (`ñ😀x` typed as 3 visible units); ordinary underscores are literal text.
- Script commands execute when reached without mutating segment indices or source text: `_us_kbr_en`/`_us_kbr_dis` set the flag; `_us_get_user` and `_us_get_files` return stub values (`get_files` requests 5 entries and joins with trailing commas); `_us_beep`/`_us_beep2` request the stored note sheets (`32/32` and two `80/1000` rows).
- Well-formed unknown commands (including internal underscores like `_us_foo_bar_`) are stripped and wait for `Z`; unterminated `_us_foo_bar` / `_us_foo` are literal text; inline `_us_beep_` executes when the typewriter reaches it.
- Both repository map texts complete under `Z` progression and run embedded commands (`scenetest` enables `kbr` and triggers one `_us_beep2` sheet; `scenetest2` triggers none); `Enter` skips either map without running commands.
- Side effects of `NEIO`/`NeoRetroAudioEngine` remain stubbed; grammar and completion rules are documented in [dialogue.md](dialogue.md).

### Collision behaviour (7 tests)

- `utils.IntersectPixels`: requires both alpha values non-zero at the same overlapping pixel; touching edges do not intersect; 1-pixel overlap and negative coordinates work; zero-area/non-overlapping rectangles return false; any non-zero alpha (including 1) counts as opaque.
- `utils.Isoutofscreen`: strict thresholds (`X > Width + 50`, `X < -400`, `Y > Height + 50`, `Y < -400`), with equality still on-screen; only `mainFrame.Width/Height` are used and the frame's `X/Y` origin is ignored (KI-10).
- `utils.charactervsbullets`: default `CollisionMode.Circle` uses scaled inscribed-circle bounds and ignores transparent pixels; `CollisionMode.LegacyPerPixel` preserves old cast-to-int positions, full-texture bounds, per-pixel alpha and unscaled/unflipped quirks. (P2.3 changed bullet initial positions/time-based movement; see Player/projectile section below.)
- Enemy has no implemented collision/update behavior, and the emitter class was not linked because it requires content loading; its scale mismatch roots in the same `character` bounds behavior covered above (KI-10/KI-14).

### Binary map format and migration (12 tests, KI-03)

- Both migrated `.ubm` files (`scenetest.ubm`, `scenetest2.ubm`) load through `SceneMapReader` with the same scene values as their preserved `.wiml` originals, including audio flags, paths and text; `SynthClipPath` is empty for legacy maps and original `.wiml`/`.json` fixtures remain present.
- Documented v1 raw layout reading and deterministic writer round-trip cover all fields, populated `enemylist`, null versus empty list, Unicode/newline text, distinct `beep_path` and explicit `synth_path`, and header magic/version/little-endian payload length.
- Malformed input tests reject empty/short headers, bad magic, truncated data, trailing bytes, trailing payload data, declared payload length mismatches and unsupported versions (`0`, `2`, `65535`) with specific `SceneMapErrorCode` values.
- Oversize tests reject files/streams over 1 MiB, declared payload over the limit, oversized declared path/text lengths, oversized collection counts and oversized collection items.
- Validation tests reject invalid boolean bytes, traversal/absolute/drive/empty-segment/control paths, missing audio paths when flags are enabled, invalid UTF-8 text and NUL text; writer rejects invalid/null fields and non-string `enemylist` entries.
- Full count after KI-03: **41 tests** = 29 original characterization tests unchanged + 12 binary map tests.

### Scene loading and error recovery (17 tests, KI-05)

- **`SceneMapLoadingTests` (7):** `SceneMapLoader.LoadFile` results for missing files/directories (`MissingMap`), unreadable directory path (`UnreadableMap`), malformed/truncated/semantic-invalid files (`InvalidMap` with format codes), wrong version (`UnsupportedMapVersion`), null/empty/whitespace path (`InvalidPath`), valid repository maps, and a valid map with empty optional values. Temp fixtures are isolated and failed files can be deleted immediately.
- **`SceneLoaderTests` (10):** actual `sceneLoader` with headless MonoGame shim/content/boundary doubles: both repository maps initialize in `Talking` with player/dialogue/background/two emitters; `load` returns explicit results and clears failed scene state; empty optional values initialize/transition safely; `Loading` update is safe before load; missing map enters `Error`, clears partial state, and returns to an initialized/loaded Menu stub via Z; repeated failures then valid map load; missing background `ContentLoadException` enters error/recovery; unexpected `InvalidOperationException` propagates; `Player=false` is rejected safely with recovery; null dialogue state during `Update` does not crash.
- Full count at KI-05: **58 tests total** = 29 original characterization tests unchanged + 12 KI-03 binary tests + 17 KI-05 tests.
- See [scene-loading.md](scene-loading.md) for the result contract, states, failure table and recovery details.

### Platform boundary and portable paths (17 tests, KI-04/KI-13, P4.3)

- **Portable map paths:** `GamePaths.MapPath` uses `Path.Combine("maps", fileName)` and rejects empty/rooted/separator-containing names.
- **System-info DTO/parser/formatter:** missing/whitespace/null values normalise to `Unknown`/zero, numeric parsing is invariant/non-negative, and the intro formatter preserves the legacy BIOS/CPU/memory strings and clock arithmetic.
- **Provider boundary:** the non-Windows fallback provider returns safe defaults; `SystemInfoLoader` returns fast results, times out slow providers, and falls back with diagnostics when a provider throws or returns null.
- **Hardware.Info mapper fixtures:** `SystemInfoHardwareMapper` deterministically selects ordinal-minimum BIOS/CPU/computer-system records regardless of enumeration order, handles missing/null/short/nonnumeric fields with safe defaults, and preserves intro formatting.
- **P4.3 source/package guard:** game/Core/Platform C# sources contain no direct `System.Management`, `ManagementObject*` or `RefreshAll` tokens; host projects have no direct `System.Management` reference; `UsagiEngine.Platform` pins `Hardware.Info` `110.0.0.1` and invokes the four selective refresh methods.
- **Live adapter smoke:** `tests/PlatformAdapterSmoke` exercises the actual `Hardware.InfoSystemInfoProvider` through `SystemInfoLoader` on Linux `net10.0` and `net48`/Mono (see above).
- **Desktop file service:** handles empty/missing/invalid directories, non-positive counts, fewer files than requested, Unicode names and preserves first characters by returning base names via portable APIs.
- **Audio boundary:** P4.4 `AudioPlaybackTests` cover PC Speaker/mixer validation/failure behavior and lifecycle hooks; `SilentRetroAudioService` remains the explicit no-device fallback.
- **Keyboard/consent policy:** non-Windows keyboard service is a safe no-op; `Dialog` requests restoration when `_us_kbr_dis`/Enter/completion/Dispose ends active keyboard control.
- Full count at platform boundary: **72 tests total** = 58 prior tests + 14 platform tests, later extended to **75** by the 3 P4.3 mapper/source-guard tests. (The TestDoubles `NEIO` also returns a deterministic system-info result for intro tests.)

### Battle update and removal (7 tests, KI-06)

- `BattleUpdate_last_bullet_hit_removes_bullet_and_decrements_life`: hitting/removing the only bullet no longer indexes past the shrunk list.
- `BattleUpdate_offscreen_bullet_removes_from_owning_emitter`: off-screen removal from the second emitter leaves the first emitter's bullet untouched.
- `BattleUpdate_surviving_emitters_update_even_after_earlier_removal`: an off-screen emitter removed at index 0 does not skip the surviving emitter's spawn/update.
- `BattleUpdate_enemy_bullets_update_exactly_once_per_tick`: position/time accumulation confirms one update per tick (preserving KI-12's radian/degree quirk).
- `BattleUpdate_multiple_hit_and_offscreen_bullets_remove_without_skipping`: adjacent bullets hitting the player are each processed once and removed without skipping.
- `BattleUpdate_player_bullets_remove_only_hit_emitters_and_all_offscreen_bullets`: player bullets destroy the correct emitters, survive collisions as before, and all off-screen player bullets are removed in one tick.
- `BattleUpdate_stress_preserves_collection_invariants`: 2,000 deterministic ticks with held fire verify bounded, duplicate-free collections, survival of `Battle` state and at least one emitter destroyed.
- Full count at KI-06: **79 tests total** = 72 prior tests + 7 KI-06 tests.

### Screen/resource lifecycle (7 tests, KI-08)

- Add/remove screen calls Initialize and LoadContent once, then UnloadContent and Dispose once on removal; repeated removal is safe.
- ChangeScreen initializes/loads the replacement before cleanup, then cleans the old screen once; update/draw go only to the replacement.
- Failed LoadContent during ChangeScreen leaves the previous screen active/unreleased, cleans the failed screen's partial resources, and later replacement still works.
- Failed AddScreen during LoadContent or Initialize leaves the existing stack unchanged and cleans the failed screen once.
- UnloadContent cleans the entire stack exactly once and subsequent cleanup/update/draw/remove is safe.
- `Dialog.Dispose` disposes its owned texture, releases keyboard LED control once, and is idempotent.
- Removing a `sceneLoader` invokes its UnloadContent/Dispose path: its Dialog texture is disposed and player/dialogue/emitter references are cleared.
- Full count at KI-08: **89 tests total** = 79 prior tests + 3 expanded dialogue tests + 7 lifecycle tests.

### Code-review lifecycle cleanup (4 tests, 2026-12-29)

- Failed `Initialize`/`LoadContent` rethrows the original exception even when cleanup's `UnloadContent`/`Dispose` also throw; cleanup failures are attached to `Exception.Data` (`CleanupException`/`CleanupExceptions`) and both cleanup steps still run exactly once.
- `ClearScreens`/`UnloadContent` pops all entries and attempts every cleanup even when a middle screen throws; stack becomes empty with no repeated cleanup on later calls.
- Failed `ChangeScreen` when old-screen cleanup throws cleans the newly created screen, empties the old stack and leaves no partial active screen.
- Headless `Startup` lifecycle test (using the extended MonoGame shim) verifies `UnloadContent` disposes and nulls `spriteBatch` in `finally`, even when manager/state cleanup throws.
- Full count: **128 tests total** = 124 prior tests + 4 cleanup tests; P4.3 added 3 tests (131), P4.4 added 8 tests (138), and P4.5 added 8 Core tests (146 total), and P4.6 adds 1 controller test + 1 tooling-wiring test, and the 2026-12-30 runtime debug/map-load update adds 2 `sceneLoader` runtime-override/map-replacement tests for **150 total in the headless suite**, plus 5 modern-only `FmAdapterTests` and `EditorToolsSmoke` on both target frameworks.

### Hardware.Info system-info migration (3 tests, P4.3)

- `Platform_SystemInfoHardwareMapper_selects_multi_device_records_deterministically` covers multiple BIOS/CPU/computer-system records, ordinal selection independent of enumeration order, and exact snapshot fields.
- `Platform_SystemInfoHardwareMapper_handles_missing_null_and_malformed_records` covers null lists/records, null/whitespace values, short BIOS date formatting, nonnumeric cores/clock/memory and exact fallback intro line.
- `Platform_GameSource_has_no_direct_SystemManagement_or_RefreshAll` scans production sources and projects for direct WMI/`RefreshAll` usage and verifies the Platform adapter's Hardware.Info pin and selective refresh calls.
- Existing timeout/exception/null-result tests remain unchanged for the shared `SystemInfoLoader` boundary.
- Live adapter smoke on Linux `net10.0` + `net48`/Mono returned live CPU/memory data through the pinned Hardware.Info package; Windows/macOS remain unverified.

### FM synthesis contract/scheduler/adapter (8 Core + 5 modern tests, P4.5)

- Core `Fm_StubFmSynth_is_silent_safe_and_capabilityless`: `StubFmSynth` reports unavailable/None, ignores null/invalid controls, zero-fills Render slices, stays silent after dispose and disposes idempotently.
- `Fm_PatchTranslator_translates_reference_patch_and_rejects_invalid_registers`: translates the reference USAGIFM patch fields (2 ops, algorithm/feedback/pan/defaults) and rejects unsupported registers/more than four operators.
- `Fm_Scheduler_events_timing_pitch_register_loop_and_voice_steal`: exact output-frame event timing, register writes, MIDI-note pitch frequencies, active-voice release/steal on re-note-on, non-loop end release, loop wrap event repetition/gain and Stop release using a register-log fake synth.
- `Fm_Scheduler_skips_raw_registers_without_capability`: skips `reg` events with explicit LastDiagnostic when backend lacks `RawRegisters`.
- `Fm_ClipAssetLoader_loads_and_rejects_missing_or_invalid_files`: loads runtime `audio/synth_clip` (extensionless/explicit), rejects missing/traversal/absolute/invalid files without partial clip.
- `Fm_FeatureSupport_uses_host_capabilities`: modern capability suppresses the synth diagnostic; legacy/default capability emits stub diagnostic.
- `Fm_SharedRetroAudioService_mixes_with_beeper_and_honors_volume_mute_stub`: FM channel + beeper share mixer/headroom, FM volume/mute/stop work, stub backend reports diagnostic and stays silent, pending request slot clears.
- `Fm_SceneLoader_plays_loaded_clip_and_reports_missing_or_stubbed`: valid `synth_bgm` map loads/plays the clip on modern capability; missing clip and legacy stub append visible diagnostics and never call synth playback.
- Modern `tests/FmAdapterTests` (5 PASS): deterministic direct Nuked PCM golden hash, panning 0/50/100 channel sums, reset/note-off/pitch/4-op output, reference-clip scheduler golden hash + loop continuation, and bounded beeper+FM `SharedRetroAudioService` pumping with the real Nuked adapter.
- `ContentManifest` now classifies one `runtime-audio` asset (`Content/audio/synth_clip.fmclip`) in addition to 9 runtime-content XNB and 1 runtime map; `verify-output.sh` checks/packages it.
- Live listening/FM character/device latency and Windows/macOS audio execution remain unverified; tests prove deterministic PCM/register/lifecycle behavior headlessly.

### PC Speaker audio and shared mixer (8 tests, P4.4)

- Reference note sheets (`intro_melody`, `us_beep`, `us_beep2`) render exact durations; 32/80/98/130/146/155 Hz square-wave transition counts match expected frequencies; output is finite/bounded.
- PC Speaker rests render silence, tone boundaries are exact, and invalid/negative/overflow/high-row/total-duration sequences are rejected.
- Shared mixer sums beeper/synth/pcm slots with fixed 0.25 per-channel headroom, clamps/constrains NaN/Infinity, supports channel/master volume and mute, stops channel sources, and enforces beeper ownership.
- `SharedRetroAudioService` rejects malformed sheets with `LastError`, requires host `Pump()` (no background thread), reports submit/start/sample-rate/no-output failures as silence, stops active/pending playback, bounds pending replacement to one slot (latest wins), disposes idempotently and confirms stop/retrigger/shutdown behavior.
- `PcmAudioConverter` writes deterministic 16-bit stereo PCM/WAV headers/data, clamps over-range and NaN/Infinity samples, and validates buffer bounds.
- `GameStateManager` stops audio on screen change/remove/clear and `Startup.UnloadContent` shuts down audio even when screen cleanup fails.
- Source guard verifies no `Console.Beep`, `new Thread`, `Thread.Sleep` or legacy beep adapter remains in audio/host source, and that `DynamicSoundEffectInstance`/`BufferNeeded` and `PcSpeakerSynth` are wired.
- Live listening/character/latency on real audio devices and Windows/macOS/Mono audio smoke remain unverified; tests exercise deterministic PCM/output-boundary behavior only.

### Intro phase machine (6 tests, KI-09)

- Starts at `phase0`; controlled GameTime advances through `phase0 → phase1 → phase2 → phase3 → phase4 → phase5`, plays the beep once, shows credits, and invokes the injected final-screen factory exactly once even after extra updates.
- `SysInfo` (2-line fixture) and `tmp` (8-line fixture) use separate lengths/indices; every boot line/memory result appears once and all loader lines are consumed despite the length mismatch.
- Zero-length `SysInfo`, `tmp`, `credits` and zero memory complete all phases and transition safely.
- Small (`0.1s`) and large (`1.3s`) update deltas produce the same ordered phase sequence and single beep/transition.
- `Enter` skips exactly one phase per update and skips credits at phase 5, with only one final transition.
- Credits show each entry for `CreditDuration` and do not exit early.
- Full count at KI-09: **95 tests total** = 89 prior tests + 6 KI-09 intro tests.
- See [intro.md](intro.md) for the phase timeline and skip/credits rules.

### Geometry and viewport (4 tests, KI-10)

- Render bounds/circles track `0.15` and arbitrary scales and keep center/radius unchanged under horizontal flip; non-square sprites use the inscribed circle.
- `BulletEmisor` stores its `0.15` scale, computes scaled hitbox/bounds, and draws at that scale when addressed through a `character` reference.
- `Player.Draw` through a `character` reference draws player bullets plus the base sprite.
- Viewport changes refresh `mainFrame`, call `sceneLoader.OnViewportChanged`/`Player.UpdateViewport`, and change battle off-screen removal thresholds; a bullet at x=1600 survives in a 1920-wide frame and is removed in a 1280-wide frame.
- Full count at KI-10: **99 tests total** = 95 prior tests + 4 geometry tests.
- See [geometry.md](geometry.md) for the collision policy and legacy toggle.

### Player input and projectile motion (7 tests, KI-11/KI-12)

- Both `Player` constructors initialize non-null bullets and common state; custom-position player updates safely.
- Jump requires a new grounded Z press; holding does not re-trigger; a new press after landing jumps; 0.01 s × 40 and 0.1 s × 4 produce the same position/horizontal movement.
- Fire requires a new X press; holding does not repeat; cooldown blocks early presses; `0.2s` cooldown permits further shots; cap remains 4.
- Game Over triggers at `life <= 0`, Z restart resets life to 4/Battle, negative life also Game Over.
- `InputEdges` fullscreen chord only fires on transition from not-chord to chord; held Alt+Enter does not repeat.
- `BulletGeneric` constructor position is preserved; 0.5s single vs split orbit steps match; 360° wrap is continuous; 5s single step vs ten0.5s steps produce matching fired trajectory; expected fired position after orbit→fire.
- `PlayerBullet` time-based movement matches single 0.1s vs split 0.05s steps.
- Full count at KI-11/KI-12: **106 tests total** = 99 prior tests + 7 player/projectile tests.
- See [player-projectiles.md](player-projectiles.md) for input/projectile specifications.

### Dormant utility gradients (4 tests, KI-18)

- Validation rejects non-positive width/height, more than four background colors and more than three border colors.
- One-color background output matches an equivalent two-same-color gradient pixel-for-pixel and stays solid inside the border.
- Two-color background interpolates horizontally only (top/bottom rows identical at same X).
- Three-color mapping (TL=0, TR/BL=1, BR=2) and four-color mapping (TL=0, BL=1, TR=2, BR=3) match normalized X/(width-1) and Y/(height-1) interpolation on non-square textures.
- Full count at KI-18: **110 tests total** = 106 prior tests + 4 utility gradient tests.

### Feature-support diagnostics and Game Over (3 tests, KI-14)

- `FeatureSupport` reports diagnostics for every implemented-format but unsupported flag (`FX`, `enemy`, `enemylist`, `beep_bgm`, `synth_bgm`, `pcm_bgm`) and returns none for supported scenes.
- `sceneLoader.FeatureDiagnostics` is empty for `scenetest` and contains an Enemy diagnostic for `scenetest2`.
- Game Over draw emits GAME OVER/restart instructions; Z restores life/Battle; X returns to the initialized/loaded Menu test stub.
- Full count at KI-14: **113 tests total** = 110 prior tests + 3 feature-support tests.
- See [feature-support.md](feature-support.md) for explicit menu, scene-field and placeholder decisions.

### Content manifest and output allowlist (2 tests, KI-15)

- Manifest classifies every tracked asset file exactly once: 9 runtime content, 1 runtime map, 19 source-only (no experimental entries; removed VHS shader is absent); all paths exist.
- `Content.mgcb` contains exactly the 9 runtime `/build:` entries; source-only files are excluded; csproj copies only `maps/scenetest.ubm` and excludes `scenetest2`/removed VHS shader.
- Smoke test loads all 9 runtime content logical names through the headless content path.
- `tools/verify-output.sh` provides the release output allowlist (run during roadmap 3.5).
- Full count at KI-15: **115 tests total** = 113 prior tests + 2 content-manifest tests.
- See [content-manifest.md](content-manifest.md) and [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md).

### Retro-audio contract (4 tests, P3.3 / KI-14)

- Legacy note sheets validate reference Intro/us_beep/us_beep2 sequences, boundary frequencies/durations, total/row limits and reject rests (0 Hz) and malformed sheets.
- `USAGIFM 1` reference clip parses with patch/note/register/loop/end data and expected counts.
- Malformed/unsupported-version/missing-end/unsorted/out-of-range/unknown-patch/oversized FM clips reject safely.
- Contract channel names (`beeper`, `synth`, `pcm`), legacy `_us_beep*` tokens and planned `_us_audio_*` command families are covered.
- Full count at P3.3: **119 tests total** = 115 prior tests + 4 audio-contract tests.
- See [audio-contract.md](audio-contract.md) and `docs/audio/reference.fmclip`.

### Structures editor document/session (5 tests, P3.4)

- `SceneEnemyEntry` rejects invalid entries; typed document round-trips all safe-schema fields through `SceneMapWriter`/`SceneMapReader` and preserves null vs empty enemy lists.
- New/edit/undo/redo/dirty branching and no-path save status behave deterministically.
- Open repository map copy, edit, atomic save with `.bak` backup holding original bytes, reopen round-trip, preview snapshot clone and reload-from-disk reset.
- Invalid schema, missing content-root assets, wrong extension and protected fixture destinations block save explicitly without writing.
- Read-only destination returns `ReadOnly` without changing bytes; directory-as-file destination returns `WriteFailed`.
- Full count at P3.4: **124 tests total** = 119 prior tests + 5 editor-session tests.
- See [editor-scope.md](editor-scope.md); these document/session tests run without MonoGame/ImGui.

### Structures editor tools overlay (4 tests + native smoke, P4.6)

- `EditorController_preview_readonly_assets_dialogue_and_transactional_reload` covers `SceneEditorController`: safe content-root asset listing, read-only cloned preview mode, side-effect-free dialogue command preview, validation-blocked saves and transactional reload rollback on corrupt files.
- `EditorTooling_projects_adapters_allowlists_and_notices_are_wired` verifies Core stays MonoGame/ImGui-free, `UsagiEngine.Tools` pins `ImGui.NET 1.91.6.1`, both host projects gate tools compilation/adapters by `UsagiTools=true` with separate `bin-tools/` outputs, allowlist/package scripts include tools profiles/archives/licenses and repository has no `imgui.ini`. It also guards the runtime debug host wiring and suppression of the legacy SpriteBatch debug HUD in tools builds.
- `SceneLoader_runtime_debug_overrides_and_status` covers debug toggling, player life/position overrides (floor clamping/airborne), game status overrides (`Battle`/`Talking`/`GameOver` and invalid rejection), and diagnostic/bullet-count getters used by the ImGui Runtime Debug panel.
- `SceneLoader_TryReplaceScreenWithMap_validates_and_replaces_screen` covers pre-validated map replacement: failed/missing map load leaves the current screen intact; successful load replaces the active screen with a fresh debug-flag-preserving `sceneLoader`.
- `tests/EditorToolsSmoke` creates a real `ImGui.NET` context on `net10.0` and `net48`/Mono, renders `EditorOverlayUi` draw data including Runtime Debug panel (fake runtime host) and dirty-close modal frames, checks font atlas creation/dialogue preview and confirms no `imgui.ini` side effect.
- Full current count: **150 tests total** = 146 after P4.5 + 1 controller test + 1 tooling wiring test + 2 runtime debug/map-load tests, plus **5 modern `FmAdapterTests`** and **1 `EditorToolsSmoke` per target framework**.
- Host-specific tools builds (`UsagiTools=true`) are verified for both legacy and modern Debug/Release outputs and allowlists; real GPU/window/input behavior is an unverified manual gate.

## 5. Limitations and unverified areas

- Tests were executed with **Mono 6.8 on Linux** (Ubuntu 24.04: **150/150** after the 2026-12-29 P4.6 tests and 2026-12-30 runtime debug/map-load tests; plus **5/5** modern `FmAdapterTests`, `PlatformAdapterSmoke` on `net10.0` + `net48`/Mono and `EditorToolsSmoke` on `net10.0` + `net48`/Mono) and historically with **.NET Framework 4.8 on Windows** via VS 2017 MSBuild (124/124 before later tests; not re-run on Windows in this environment). Real MonoGame/GPU/input/audio-device integration was not verified; Windows-only host adapters (`user32`, Windows WMI binding inside Hardware.Info), live PC Speaker/FM listening and latency, interactive ImGui rendering/input/DPI/reload/resource smoke and actual windows on macOS were not individually asserted by this headless suite.
- After the MonoGame SDK `3.6.0.1625` and Arial fonts were installed on this host, `xbuild 4thof4th.sln` builds both `Debug|Any CPU` and `Release|Any CPU` with 0 errors, all 9 current runtime content `.xnb` assets, `Structures.dll`, native SDL2/OpenAL libraries and the runtime map `maps/scenetest.ubm`; the legacy `.wiml` is fixture-only and not copied by the project, and legacy ClickOnce artifacts are no longer generated after their 2026-12-28 removal. On the Stage 1 Windows VM (VS Build Tools 2017/MSBuild 15.9), `4thof4th.sln` also builds Debug and Release with 0 errors, the same 9 content assets, `maps/scenetest.ubm` and native libraries, and the owner verified the Release executable in parity with Linux. macOS is explicitly skipped. `4thof4th.sln` itself was not modified, and the test project is standalone.
- `MonoGameShim` implements minimal semantics only. Tests cover pure logic and value-type geometry, not rendering, content pipeline, graphics-device behavior or real input/audio devices.
- Platform boundary/audio logic is tested on Linux/Mono; Windows WMI/user32 adapters were only covered indirectly by the historical Windows smoke run, and live PC Speaker/device playback/listening is not asserted headlessly. macOS is explicitly skipped. `Dialog` keyboard restoration is verified through the test double, not live OS LED state (KI-04, KI-13).
- KI-05 scene initialization/error-recovery states, KI-06 battle removal, KI-07 dialogue parser, KI-08 lifecycle call counts, KI-09 intro phase transitions, KI-10 geometry/viewport refresh, KI-11/KI-12 player/projectile input/motion, KI-18 utility gradients, KI-14 feature diagnostics/Game Over recovery/audio contract, KI-15 content manifest/allowlist, P3.4 editor document/session workflows and P4.6 controller/UI/allowlist wiring are covered headlessly (including a Menu test stub, a shim Texture2D/draw recorder, an injected intro transition factory and native ImGui context smoke without a GPU). Human interactive smoke on Linux and Windows passed for earlier stages (Windows Release verified in parity with Linux); macOS is skipped. Live GPU-memory profiling, interactive ImGui overlay rendering/input/DPI behavior, audio listening, extreme aspect-ratio checks and real GamePad input remain unverified/unperformed; per-OS unsigned archive packaging/version validation is implemented via `tools/package-release.sh` and documented in [releasing.md](releasing.md). P3.5 Linux and Windows builds, output allowlist and the 124-test baseline gate are recorded in [release-candidate.md](release-candidate.md); the current Linux suite is **150 tests** after P4.6 editor/runtime tests plus **5 modern FmAdapterTests**, `EditorToolsSmoke` on both `net10.0`/`net48`, and GitHub Actions Linux CI (`.github/workflows/ci.yml`, `ubuntu-24.04`) runs tests, Hardware.Info adapter smoke, Nuked FM adapter tests, editor tools smoke, normal and tools Debug/Release builds/allowlists, modern per-RID normal/tools publishes (`linux-x64`/`win-x64`) and normal/tools archive packaging/upload (primary modern archives are ELF/Windows builds; legacy Mono archives use `-legacy-` names; Windows/macOS runtime smoke is not automated). P4-scoped runtime audio/editor interactive and Windows/macOS OS validation remain open.
- Map tests validate the two trusted repository fixtures and KI-03 reader/writer rules; no external map picker exists. Roadmap 1.5 now uses `GamePaths.MapPath`/`Path.Combine("maps", "scenetest.ubm")`; Linux and Windows builds produce the runtime map and human smoke runs passed on both platforms, while macOS is explicitly skipped. Legacy `BinaryFormatter` fixture tests are not a runtime loading path. KI-05/platform/lifecycle tests do not individually verify the human Windows/desktop smoke paths.
- `Dialog` and related classes are internal with private fields; tests inspect private state via reflection where needed, which is intentional for characterization but couples tests to current field names.
