# Characterization and Binary Map Tests (Stage 2)

**Date:** 2026-12-23 (updated 2026-12-28)
**Branches:** `stage2-characterization-tests` (Step 1), `stage2-ki03-binary-map` (KI-03), `stage2-ki05-safe-scene-loading` (KI-05 and subsequent platform-boundary work)
**Scope:** Step 1 characterization tests for map data, dialogue parsing and collision behaviour, KI-03 binary map reader/writer and migration tests, KI-05 safe scene-loading/error-recovery tests, and KI-04/KI-13 platform-boundary/portable-path tests. KI-03 replaced runtime `BinaryFormatter` loading with `.ubm`; KI-05 added the explicit loading result and safe scene states; KI-04/KI-13 added cross-platform provider/fallback boundaries. Other Stage 2 steps were not implemented.

## 1. Purpose

These tests capture the current behaviour of the legacy code before later modernization. They are deliberately characterization tests: tests that encounter defects (for example KI-07 or KI-10) assert the current behavior rather than correcting it. Adding them does not resolve any known issue.

## 2. Test architecture

The test project is `tests/CharacterizationTests/CharacterizationTests.csproj`:

- **Legacy .NET Framework 4.5 console runner**, dependency-free, with a small custom assertion/runner implementation (`TestFramework.cs`, `Program.cs`). No NuGet packages or new libraries were added.
- **Runs on this host with Mono 6.8** (`xbuild` + `mono`). It does not require a GPU, display server, audio device, WMI, `user32.dll` or network access.
- **Map tests reference `ClassLibrary1/Structures.csproj` directly**, so the legacy `scene` DTO/`BinaryFormatter` fixture compatibility is exercised against the preserved `.wiml` files, and the new `SceneMapReader`/`SceneMapWriter` v1 format is exercised against the migrated `.ubm` files and malformed raw payloads.
- **Dialogue, collision, scene-loading and platform-logic tests link the actual production source files** (`4thof4th/1_Class/5_Dialog.cs`, `4thof4th/1_Class/4_sceneLoader.cs`, `4thof4th/4_GameStates/*`, `4thof4th/6_Utils/utils.cs`, `4thof4th/6_Utils/GamePaths.cs`, `4thof4th/5_OtherEngines/HostServices.cs`, `4thof4th/2_CharacterStructure/{character,Player,Enemy}.cs`, `4thof4th/3_BulletStructure/{BulletGeneric,PlayerBullet,BulletEmisor}.cs`) into the test assembly. Windows-only WMI/user32 implementations are not linked into the Linux test assembly.
- **`MonoGameShim.cs`** is a test-only compatibility shim implementing only the MonoGame value types, content-loading test hooks, and no-op graphics/input members referenced by those files. It is not loaded by the game and is not a replacement for MonoGame.
- **`TestMenuStub.cs`** supplies a headless `_4thof4th.Class.Menu` stand-in to verify that error recovery constructs, initializes and loads a menu screen through `GameStateManager`; the production `Menu` rendering/content is unchanged and not runtime-tested.
- **`TestDoubles.cs`** replaces the host-side `NEIO` and `NeoRetroAudioEngine` classes used by `Dialog`, recording/returning deterministic values (including keyboard-LED restore requests) instead of touching user32, files, environment variables or `Console.Beep`. Platform logic is separately exercised through portable production classes/fakes in `PlatformTests.cs`; actual Windows/macOS host calls remain unexecuted.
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

An optional substring argument filters test names, e.g. `./tests/run-tests.sh Dialogue_auto_wrap`. The process exits non-zero if any test fails. On Windows, MSBuild can build the same legacy `.csproj` and run the resulting `.exe`; this has **not** been executed on Windows in this step.

## 4. Characterized behaviour

### Map data (7 tests)

- Both `.wiml` fixtures deserialize with `BinaryFormatter` into `Structures.scene`; all ten private fields/properties and values are asserted, including exact dialogue text, null `enemylist` in both maps, `Enemy=true` with null list in `scenetest2` (KI-14), and nine semicolon-separated dialogue segments with `_us_kbr_en_` / `_us_beep2_` in `scenetest`.
- Private field names/types and `[Serializable]` metadata are asserted; payloads identify `Structures, Version=1.0.0.0` and type `scene` (KI-03 migration sensitivity).
- Constructor/property mapping to private fields (including `FX1` → `FX` and `Pcm_bgm`) and a full `BinaryFormatter` round-trip with a populated `ArrayList` are covered.
- Malformed inputs (empty, truncated, garbage) raise `SerializationException`; an unexpected serializable root (a `string`) deserializes without type enforcement and only becomes `null` through the loader's `as scene` cast (relevant to KI-03/KI-05).

### Dialogue parsing (15 tests)

- Constructor splits on `;`, accepts an empty string, and throws `NullReferenceException` on `null` text.
- Typewriter timing (initial update primes delay, one character per update), `Z` advancing completed segments (including clearing the screen), `Z` ignored while incomplete, and `Enter` returning `true` immediately via the static `Keyboard.GetState()` even before typing starts.
- Empty intermediate/trailing segments require `Z` to skip.
- Auto-wrap behavior (KI-07): after 20 characters, if the next character is a space, a newline is appended to the screen text and the counter resets. Because the inserted newline counts toward `textonScreen.Length`, the completion check can match the source length one character early and leave the final source character untyped. If the final character itself reaches the wrap threshold (e.g. 20 `'a'` characters), indexing `text[0][length]` throws `IndexOutOfRangeException`.
- Byte-sized character/segment positions wrap after 256 characters; the count then restarts from index 0 while the screen text is longer than the source due to inserted newlines.
- All current script commands are characterized directly: `_us_kbr_en`/`_us_kbr_dis` set the flag and increment the segment index; `_us_get_user` and `_us_get_files` return stub values (`get_files` requests 5 entries and joins them with trailing commas); `_us_beep`/`_us_beep2` request the stored note sheets (`32/32` and two `80/1000` rows) without incrementing the segment index; unknown commands return `null` without side effects.
- Update-level command handling: `_us_unknown_` is stripped and waits for `Z`; malformed commands use `LastIndexOf('_')` and leave tail text (`_us_foo_bar` → `bar`, `_us_foo` → `foo`); inline commands are processed when the typewriter reaches them.
- Both repository map texts complete under `Z` progression and run their embedded commands (`scenetest` enables `kbr` and triggers one `_us_beep2` sheet; `scenetest2` triggers none); pressing `Enter` skips either map immediately without running commands.
- Side effects of `NEIO` (user/files/keyboard LEDs) and `NeoRetroAudioEngine` (threads/`Console.Beep`) are stubbed, not tested (KI-13).

### Collision behaviour (7 tests)

- `utils.IntersectPixels`: requires both alpha values non-zero at the same overlapping pixel; touching edges do not intersect; 1-pixel overlap and negative coordinates work; zero-area/non-overlapping rectangles return false; any non-zero alpha (including 1) counts as opaque.
- `utils.Isoutofscreen`: strict thresholds (`X > Width + 50`, `X < -400`, `Y > Height + 50`, `Y < -400`), with equality still on-screen; only `mainFrame.Width/Height` are used and the frame's `X/Y` origin is ignored (KI-10).
- `utils.charactervsbullets`: casts float positions to `int` (truncating toward zero, including negative fractions) and builds rectangles from the full sprite `Width/Height` at the entity position.
- Scaling and `SpriteEffects.FlipHorizontally` are ignored by collision data: a `0.15`-scaled, horizontally flipped `character` still collides using raw unscaled/unflipped texture pixels (KI-10).
- `BulletGeneric` ignores its constructor position argument and starts at `(0,0)`; `PlayerBullet` assigns the position and `Update()` moves it up by 9 pixels (KI-12).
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

### Platform boundary and portable paths (14 tests, KI-04/KI-13)

- **Portable map paths:** `GamePaths.MapPath` uses `Path.Combine("maps", fileName)` and rejects empty/rooted/separator-containing names.
- **System-info DTO/parser/formatter:** missing/whitespace/null values normalise to `Unknown`/zero, numeric parsing is invariant/non-negative, and the intro formatter preserves the legacy BIOS/CPU/memory strings and clock arithmetic.
- **Provider boundary:** the non-Windows fallback provider returns safe defaults; `SystemInfoLoader` returns fast results, times out slow providers, and falls back with diagnostics when a provider throws or returns null.
- **Desktop file service:** handles empty/missing/invalid directories, non-positive counts, fewer files than requested, Unicode names and preserves first characters by returning base names via portable APIs.
- **Audio boundary:** `NoteSheetValidator`/`LegacyConsoleBeepAudioService` reject malformed sheets, contain worker exceptions without aborting, copy note data, and report unsupported/silent fallback behavior.
- **Keyboard/consent policy:** non-Windows keyboard service is a safe no-op; `Dialog` requests restoration when `_us_kbr_dis`/Enter/completion/Dispose ends active keyboard control.
- Full count: **72 tests total** = 58 prior tests + 14 platform tests.

## 5. Limitations and unverified areas

- Tests were executed only with **Mono 6.8 on Linux** (Ubuntu 24.04); Windows/.NET Framework test execution and real MonoGame integration were **not** verified. Linux-only testing does not establish Windows compatibility.
- After the MonoGame SDK `3.6.0.1625` and Arial fonts were installed on this host, `xbuild 4thof4th.sln` builds both `Debug|Any CPU` and `Release|Any CPU` with 0 errors, all 10 content `.xnb` assets, `Structures.dll`, native SDL2/OpenAL libraries and the runtime map `maps/scenetest.ubm`; the legacy `.wiml` is fixture-only and not copied by the project, and legacy ClickOnce artifacts are no longer generated after their 2026-12-28 removal. This remains a Linux/Mono build; the executable was not launched and Windows/macOS execution was not verified. `4thof4th.sln` itself was not modified, and the test project is standalone.
- `MonoGameShim` implements minimal semantics only. Tests cover pure logic and value-type geometry, not rendering, content pipeline, graphics-device behavior or real input/audio devices.
- Platform boundary logic and non-Windows fallbacks are tested on Linux/Mono; the actual Windows WMI/user32/`Console.Beep` adapters and macOS runtime were not executed. `Dialog` keyboard restoration is verified through the test double, not live OS LED state (KI-04, KI-13).
- KI-05 scene initialization/error-recovery states are covered headlessly (including a Menu test stub); the production Menu rendering, real content failure paths, and executable runtime were not launched. Battle list mutation/removal loops (KI-06), emitter spawning geometry, intro state machine (KI-09), and dormant gradient branches (KI-18) remain uncovered.
- Map tests validate the two trusted repository fixtures and KI-03 reader/writer rules; no external map picker exists. Roadmap 1.5 now uses `GamePaths.MapPath`/`Path.Combine("maps", "scenetest.ubm")`; Linux/Mono builds produce the runtime map, but executable loading on Linux/macOS/Windows was not smoke-tested. Legacy `BinaryFormatter` fixture tests are not a runtime loading path. KI-05/platform tests do not verify the human Windows/desktop smoke path.
- `Dialog` and related classes are internal with private fields; tests inspect private state via reflection where needed, which is intentional for characterization but couples tests to current field names.
