# Known Issues and Investigation Log

**Audit revision:** `5b08a95` (`0.1.0-alpha`)  
**Audit date:** 2026-12-21

## How to read this log

- **Confirmed:** directly established from source/configuration, a command result, or successful map inspection. It does not imply that a runtime crash was observed.
- **Partially confirmed:** the defective construct is present, but its trigger, user impact, or original-toolchain behavior still needs runtime confirmation.
- **Hypothesis:** a plausible risk that requires an environment test or a design decision.
- **Severity:** impact if the affected path is in scope. “High” does not mean every player reaches the issue in the current prototype.
- No source fixes or dependency upgrades were performed during this audit.

## Summary

| ID | Issue | Severity | Status |
|---|---|---:|---|
| KI-01 | Full build is not reproducible on the audit host | High | Resolved on Stage 1 Windows VM: Debug and Release build after VC++ runtimes and disabling manifest signing; gameplay unverified |
| KI-02 | Signing input is absent and release version identity is inconsistent | Medium | Resolved for P1–P3 (2026-12-29): ClickOnce removed 2026-12-28; `Version.props`/tag policy, `Structures` compatibility pin, unsigned per-OS archive script and verified Windows/Linux archives recorded in [releasing.md](releasing.md) |
| KI-03 | Maps use unsafe/obsolete `BinaryFormatter` | High | Resolved on runtime path in Stage 2: validated `.ubm` v1 reader; legacy `.wiml` fixtures remain fixture-only, external picker absent |
| KI-04 | DesktopGL/LINUX configuration conflicts with Windows-only implementation | High | Owner decision 2026-12-26: cross-platform DesktopGL (Windows/Linux/macOS); Stage 2 path/OS boundary + P4.3 Hardware.Info + P4.4 PC Speaker/MonoGame audio implemented; Windows/macOS OS runtime matrix unverified |
| KI-05 | Scene loading can enter null/invalid states and leaks failed-load streams | High | Resolved in Stage 2 headless validation: explicit result/states, stream disposal, error-dialogue menu recovery; runtime/Menu rendering and Windows unverified |
| KI-06 | Battle updates mutate lists while continuing to index them | High | Resolved in Stage 2 headless validation: phased updates, deferred removals, correct emitter ownership; 79 tests pass; runtime smoke unverified |
| KI-07 | Dialogue indexing and script parsing have out-of-range paths | High | Resolved in Stage 2 headless validation: bounds-safe int tokenizer/parser, explicit states, 18 dialogue tests (89 total); windowed smoke unverified |
| KI-08 | Screen/resource cleanup is not connected to transitions | Medium | Resolved in Stage 2 headless validation: transactional manager, disposable states, owned texture cleanup, 7 lifecycle tests; 2026-12-29 code-review cleanup adds Startup spriteBatch disposal and exception-safe/stack-safe cleanup (4 tests, 128 total); live profiling unverified |
| KI-09 | Intro state machine makes credits unreachable and has fragile transitions | Medium | Resolved in Stage 2 headless validation: explicit timed phases, restored phase 0/credits, array-length decoupling, skip/transition guards, 6 intro tests (95 total); windowed smoke unverified |
| KI-10 | Rendering, collision, and viewport geometry can disagree | Medium | Resolved in Stage 2 headless validation: default scaled inscribed-circle hitboxes, legacy per-pixel toggle, virtual drawing, viewport refresh, 4 geometry tests (99 total); windowed smoke unverified |
| KI-11 | Player constructors/input/update logic contain correctness traps | Medium | Resolved in Stage 2 headless validation: common init, edge/cooldown/time-based input, life<=0 Game Over, fullscreen edge; 7 player/projectile tests (106 total) |
| KI-12 | Generic projectile initialization and angular movement are inconsistent | Medium | Resolved in Stage 2 headless validation: constructor position, degree/radian-correct time-based orbit/fired motion, time-based player bullets; 106 total tests |
| KI-13 | OS-information, file, keyboard, and beep integrations lack compatibility boundaries | Medium | Owner decision 2026-12-26 cross-platform; bounded provider/audio/keyboard boundaries implemented 2026-12-28; P4.3 replaced direct WMI with Hardware.Info; P4.4 replaced Console.Beep/threads with PC Speaker mixer+streaming; live Windows/macOS audio/kbd smoke unverified |
| KI-14 | Several exposed feature flags/options have no implementation | Low | Stage 2 inventory/diagnostics + P4.4 PC Speaker + P4.5 modern Nuked FM playback/legacy stub; `synth_bgm` supported modern/diagnosed legacy; `beep_bgm` loader/PCM/enemy/FX remain explicitly diagnosed |
| KI-15 | Content and map packaging have drifted from the source inventory | Low | Resolved/updated: authoritative manifest (9 runtime content +1 runtime-audio `synth_clip.fmclip` +1 runtime map), output allowlists, smoke and modern/legacy archive packaging; legacy excludes Nuked while modern ships LGPL/source/relink materials |
| KI-16 | There is no automated regression or CI safety net | High (maintenance) | Resolved 2026-12-29 (count updated 2026-12-30): 150 headless tests + 5 modern FmAdapterTests + EditorToolsSmoke on both target frameworks, Hardware.Info adapter smoke, normal/tools per-host output allowlists and GitHub Actions Linux workflow build Debug/Release, run tests and package archives; live audio listening, interactive ImGui GPU/input validation and Windows/macOS runtime smoke are not automated |
| KI-17 | Third-party licensing/provenance is not release-ready | Medium (release) | Resolved for P1–P3 by owner decisions (2026-12-29): Apache-2.0 `LICENSE`/`NOTICE`, `LICENSES/` texts and updated notices added; GPL VHS shader removed; KTEGAKI retention accepted as documented P1–P3 limitation (revisit P4) |
| KI-18 | Multi-color UI gradients use inconsistent axes | Low | Resolved in Stage 2 headless validation: normalized X/Y axes, documented corner mappings, validation and 4 pixel tests (110 total) |

---

## KI-01 — Full build is not reproducible on the audit host

**Affected files/modules**

- `4thof4th.sln`
- `4thof4th/4thof4th.csproj`
- `ClassLibrary1/Structures.csproj`
- `4thof4th/Content/Content.mgcb`

**Evidence**

- Both projects target .NET Framework 4.5.
- The main project requires machine-installed MonoGame 3.x content targets (`4thof4th.csproj:178`) and a DesktopGL assembly (`:94-96`). The `v3.0` path is the installer layout, not proof of MonoGame 3.0: the Stage 1 VM has MonoGame SDK 3.6.0.1625 installed there. The exact original MonoGame version is not recorded; see `dependencies.md`.
- No package/lock/tool-bootstrap files exist.
- `dotnet build 4thof4th.sln --no-restore --nologo` failed with `MSB4019` (MonoGame targets absent) and `MSB3644` (.NET Framework 4.5 reference assemblies absent).
- `xbuild 4thof4th.sln /nologo /verbosity:minimal` compiled `Structures` but failed on the same missing MonoGame targets.

**Severity:** High for maintenance and onboarding.

**Status:** Confirmed on the audited Linux host. On the Stage 1 Windows VM (VS Build Tools 2017, MonoGame SDK 3.6.0.1625), after installing the VC++ 2013, 2012, and 2010 runtimes imported by the installed MonoGame 3.6 content-tool DLLs and disabling manifest signing (`SignManifests=false`, KI-02), both `Debug|Any CPU` and `Release|Any CPU` solution builds succeed (0 errors; `CS0169` warnings only). `Structures`, `4thof4th.exe`, all 10 content `.xnb` assets, `maps\scenetest.wiml`, managed assemblies, and x86/x64 native libraries are produced under `4thof4th\bin\DesktopGL\AnyCPU\<Configuration>\`. The game has not yet been played; reproducibility on a second clean environment and the full baseline remain open.

**Suggested investigation or fix**

1. Provision a disposable legacy build environment matching Visual Studio 2017, .NET Framework 4.5 targeting tools, and the confirmed MonoGame 3.x DesktopGL/content pipeline (Stage 1 VM: 3.6.0.1625; exact original version unconfirmed). Include the VC++ runtimes imported by the installed MonoGame content-tool DLLs (on 3.6.0.1625: VC++ 2013 x64 for `FreeImage.dll`; VC++ 2012 x64 for `freetype6.dll`; VC++ 2010 x64 is imported by `nvtt.dll`/`Assimp64.dll` but its necessity for this content set is unconfirmed; see `dependencies.md`).
2. Record exact installer versions, installation paths, environment variables, fonts, and native prerequisites.
3. Capture a known-good build before changing target frameworks or MonoGame versions. Later, migrate in a separately validated roadmap phase rather than mixing an upgrade with bug fixes.

**How to validate**

- From a clean checkout in the documented environment, build Debug and Release without manually copying files from another developer’s machine.
- Verify managed assemblies, built content, both map files intended for distribution, and native SDL2/OpenAL dependencies in the output.
- Repeat from a second clean environment or CI agent using only documented steps.

---

## KI-02 — Signing input is absent and release version identity is inconsistent

**Affected files/modules**

- `4thof4th/4thof4th.csproj:28-29,58-70,151`
- `4thof4th/Properties/AssemblyInfo.cs:35-36`
- `ClassLibrary1/Properties/AssemblyInfo.cs:35-36`
- `.gitignore:193`
- ClickOnce/publish configuration and Git tags

**Evidence**

- `ManifestKeyFile` names `4thof4th_TemporaryKey.pfx`; the file is also a project item.
- Manifest generation and signing are enabled, and a certificate thumbprint is configured.
- No `.pfx` exists in the checkout. `.gitignore` excludes all `.pfx` files.
- The Git tag is `0.1.0-alpha`, both assembly versions are `1.0.0.0`, and ClickOnce `ApplicationVersion` is `1.0.0.*`; there is no documented mapping among these identities.
- Stage 1 Windows VM confirmation: the normal `Debug|Any CPU` solution build reached `ResolveKeySource` and failed with warning `MSB3327` and error `MSB3323` ("Unable to find manifest signing certificate in the certificate store"). No certificate matching the configured thumbprint was in `CurrentUser\My` or `LocalMachine\My`.
- Stage 1 mitigation (human-approved): `<SignManifests>false</SignManifests>` was set in `4thof4th.csproj`; Debug and Release solution builds then succeeded. `GenerateManifests` remains `true`, so ClickOnce artifacts (`4thof4th.application`, `4thof4th.exe.manifest`, `app.publish\`) are still generated but unsigned, and the legacy `ManifestCertificateThumbprint`/`ManifestKeyFile` properties remain.

**Severity:** Medium for build/release reproducibility; resolved for local Stage 1 builds, still relevant to publishing and release identity.

**Status:** Build impact confirmed on the Stage 1 Windows VM and mitigated by disabling manifest signing. **Owner decision (2026-12-26):** the old 2017 signing setup was a packaging mistake; drop ClickOnce and ship per-OS archives. On 2026-12-28 the legacy ClickOnce manifest/signing properties, temporary key item and bootstrapper prerequisite were removed from `4thof4th.csproj`; tests and Linux/Mono Debug/Release builds pass. The Stage 1 baseline artifacts in [baseline.md](baseline.md) remain historical evidence of the pre-decision build.

**Resolved for P1–P3 (2026-12-29):** implemented the release policy in [releasing.md](releasing.md):
- `Version.props` is the single SemVer source (`0.2.0-rc.2` current); builds generate `AssemblyVersion`/`FileVersion` (`0.2.0.0`) and `AssemblyInformationalVersion` (`0.2.0-rc.2`). `Structures.dll` keeps `AssemblyVersion 1.0.0.0` for preserved legacy `.wiml` fixture compatibility while following the product File/Informational versions.
- Release tags use annotated `v<Version>` on the packaged commit; historical `baseline-windows` is retained as historical evidence.
- Signing/ClickOnce remains dropped; archives are explicitly unsigned.
- `tools/package-release.sh` verifies version consistency, clean tree/tag (or explicit `--allow-untagged`), output allowlists and assembly versions, publishes the modern `net10.0` host per RID, then creates primary `dist/4thof4th-<version>-windows.zip` / `-linux.tar.gz` (optional unverified `-macos.tar.gz`) plus explicit `-legacy-windows`/`-legacy-linux`/`-legacy-macos` Mono `net48` rollback archives, each with `LICENSE`, `NOTICE`, `THIRD_PARTY_NOTICES.md`, `LICENSES/`, `BUILD-INFO.txt` and `dist/SHA256SUMS`.
- `v0.2.0-rc.1` remains the published tag before the cleanup fix; after the `Startup`/`GameStateManager` cleanup commit, the version was bumped to `0.2.0-rc.2` without rewriting the published rc.1 tag. Windows and Linux rc.2 archives are verified with `--allow-untagged` and the local annotated `v0.2.0-rc.2` tag; macOS continues to require explicit verification before support claims.
- CI release packaging is handled by the GitHub Actions Linux workflow (KI-16); archive signing by an OS vendor remains an explicit future decision if ever needed.

**Suggested investigation or fix**

Keep ClickOnce removed; do not commit private release keys or assume the original certificate can be reconstructed. Add reproducible per-OS archive packaging (roadmap 3.5) and define how Git tags, assembly/file versions, archive names, and displayed versions map to the source tag. If code signing is later required for an OS, choose and document a deliberately managed process.

**How to validate**

- Build and publish from a clean checkout using the documented signing choice.
- Confirm local builds do not request an unavailable key.
- If signing is retained, verify the resulting manifest signature and certificate chain using the intended release process.
- Inspect a release artifact and verify its assembly, file, installer/manifest, and displayed versions follow the documented policy and map to the source tag.

---

## KI-03 — Maps use unsafe and migration-sensitive `BinaryFormatter`

**Affected files/modules**

- `4thof4th/1_Class/4_sceneLoader.cs:38-52`
- `ClassLibrary1/scene.cs`
- `4thof4th/maps/*.wiml`
- Future map-loading UI or external map support

**Evidence**

- `sceneLoader.load` passes file bytes directly to `new BinaryFormatter().Deserialize(...)` with no trust or schema validation.
- Both `.wiml` files contain serialized `Structures.scene` object graphs; they are not XML.
- Payloads identify `Structures, Version=1.0.0.0` and the global type `scene`.
- Current menu paths are fixed to a repository map, so there is no demonstrated remote input path or general file picker today.

**Severity:** High if maps can be replaced or obtained from untrusted sources; High as a modern-runtime migration blocker even for trusted maps.

**Status:** Resolved for supported runtime map loading in Stage 2 KI-03 (branch `stage2-ki03-binary-map`, 2026-12-23). Runtime maps now use the custom versioned `USAGIMAP` v1 binary format (`.ubm`) via `Structures.SceneMapReader`/`SceneMapWriter`, with strict validation and no runtime type activation; both repository maps were deliberately migrated from Stage 1 JSON fixtures while preserving original `.wiml`/`.json` files. `BinaryFormatter` is absent from supported runtime paths; legacy `.wiml` fixtures and the historical `WimlToJson` helper are fixture-only. 41 tests pass (29 existing + 12 new) and Linux/Mono Debug/Release builds pass; executable runtime/Windows remains unverified. Dependencies 1.1/1.5 remain open, so no external map picker was added. See [map-format.md](map-format.md) and [testing.md](testing.md).

**Suggested investigation or fix**

Immediately document that only trusted local maps are supported and avoid exposing arbitrary map loading. Then design a versioned, data-only **binary** format (owner preference, 2026-12-22: protobuf or a custom versioned binary layout; not JSON and never `BinaryFormatter`) with explicit DTO validation and no runtime type activation. Preserve the two existing maps as compatibility fixtures and write a deliberate one-way migration/export process; the Stage 1 JSON export is migration/fixture data only. Do not treat a new serializer as sufficient without validating paths, text lengths, collection sizes, and required fields.

**How to validate**

- Existing trusted maps are migrated and produce equivalent scene data.
- Empty, truncated, malformed, oversized, wrong-version, and unexpected-type inputs are rejected without code execution or partial scene activation.
- A round-trip test covers every supported scene property.
- Tests prove renamed implementation classes do not silently invalidate the new data format.

---

## KI-04 — DesktopGL/LINUX configuration conflicts with Windows-only implementation

**Affected files/modules**

- `4thof4th/4thof4th.csproj:15,37,46,94-149`
- `4thof4th/1_Class/2_Menu.cs:149-150`
- `4thof4th/1_Class/3_Intro.cs:106,148-156`
- `4thof4th/5_OtherEngines/NEIO.cs`
- `4thof4th/5_OtherEngines/NeoRetroAudioEngine.cs`

**Evidence**

- DesktopGL, `LINUX`, Linux SDL2/OpenAL libraries, and macOS libraries imply a cross-platform intent.
- New Game requires `System.Management` WMI queries against `root\CIMV2`.
- Dialogue can P/Invoke `user32.dll!keybd_event`.
- Both scene entry paths use `@"maps\scenetest.wiml"`; on Unix-like .NET runtimes a backslash is not a portable directory separator.
- Beep behavior depends on `Console.Beep` platform support.

**Severity:** High if Linux/DesktopGL portability is a requirement; lower if the project is explicitly Windows-only.

**Status:** Confirmed platform-specific constructs and nonportable paths. Exact exception types on each Mono/.NET/OS combination were not runtime-tested. **Owner decision (2026-12-26):** cross-platform DesktopGL on Windows, Linux and macOS, with portable paths and safe fallbacks for WMI, user32 and `Console.Beep`. Implemented in Stage 2 on 2026-12-28: `GamePaths.MapPath`/`Path.Combine` replaced runtime map path literals; `PlatformHostServices` selects contained Windows adapters or Linux/macOS fallbacks/no-ops through `ISystemInfoProvider`, `IKeyboardLedService`, `IDesktopFileService`, `IUserInfoProvider` and `IRetroAudioService`; system-info discovery has a bounded timeout and DTO/formatter; 14 platform tests bring the suite to 72 passing tests and Linux/Mono Debug/Release builds pass. **P4.3 update (2026-12-29):** application-owned WMI/`System.Management` was replaced by shared `UsagiEngine.Platform` Hardware.Info 110.0.0.1 behind `ISystemInfoProvider` on both hosts and all platforms (3 new mapper/source-guard tests bring the suite to 131); Hardware.Info still uses WMI internally on Windows and native OS sources elsewhere. Legacy `net48`/modern `net10.0` Linux adapter smoke passes; actual Windows/macOS executable smoke remains unverified. **P4.4 update (2026-12-29):** `Console.Beep` and per-request threads were replaced by the shared Core PC Speaker mixer (`PcSpeakerSynth`/`SharedAudioMixer`/`SharedRetroAudioService`) and host `DynamicSoundEffectInstance` output on both hosts; screen changes/exit cancel/shut down audio, device failures become diagnosed silence, and 8 deterministic tests bring the suite to 138. Live listening/latency on real audio devices remains unverified.

**Suggested investigation or fix**

First decide and document the supported OS matrix. For portability, use `Path.Combine`, isolate OS features behind interfaces, provide safe non-Windows implementations, and handle unavailable audio/device services. If the prototype is intentionally Windows-only, state that clearly and avoid treating copied Unix native libraries as evidence of support. Preserve intentional game effects while making them consented and platform-appropriate.

**How to validate**

- Verify the discovered hardware values and fallback/error paths do not block New Game or crash the intro on every claimed OS.
- Run menu -> New Game -> intro -> dialogue -> battle on every claimed OS.
- Direct-load a map from a path containing spaces and platform-native separators.
- Exercise every enabled `_us_..._` command; unsupported capabilities should produce a controlled fallback, not terminate the game.
- Verify the correct native x64/x86 libraries load for each published architecture.

---

## KI-05 — Scene loading can enter null/invalid states and leak failed-load streams

**Affected files/modules**

- `4thof4th/1_Class/4_sceneLoader.cs:38-84,86-126,129-170`
- `ClassLibrary1/scene.cs`

**Evidence**

- When `load(map)` returns false, only `s` is created; `player`, `font`, and `fontDOS` remain null (`:61-77`).
- Every `Update` ends with `if (player.life < 0)` without a null check (`:125`), so a failed map load or a valid map with `Player=false` has a direct null dereference path on the first update.
- `Talking` mode calls `s.Update` even when a successfully deserialized scene has `Text=null` (`:122`).
- The error dialogue says `Z` returns, but dialogue completion switches to `Battle`; no return-to-menu transition exists (`:73,122`).
- `FileStream.Close()` is only reached after successful deserialization. Exceptions return without `finally`/`using`, potentially retaining the file handle (`:40-51`).
- Broad catches collapse all loading failures to `false`, removing actionable diagnostics.

**Severity:** High: common error paths can crash instead of showing the intended error UI.

**Status:** Confirmed by control-flow inspection; not runtime-observed in the original audit. Implemented in Stage 2 KI-05 (branch `stage2-ki05-safe-scene-loading`, 2026-12-23): `SceneMapLoader`/`SceneMapLoadResult` distinguish `Success`, `MissingMap`, `UnreadableMap`, `InvalidMap`, `UnsupportedMapVersion` and `InvalidPath`; expected failures produce diagnostics while unexpected exceptions propagate. `sceneLoader` uses `Loading`/`Talking`/`Battle`/`GameOver`/`Error`, clears partial state on failure/content errors, requires `Player=true` for playable scenes, guards null player/dialogue update paths, and returns to `Menu` from the error dialogue. 17 new headless tests (58 total) and Linux/Mono Debug/Release builds pass; the executable, production Menu rendering and Windows runtime remain unverified. See [scene-loading.md](scene-loading.md) and [testing.md](testing.md). The map path literals were replaced with `GamePaths.MapPath` on 2026-12-28 after the 2026-12-26 cross-platform decision (KI-04); runtime smoke validation remains open.

**Suggested investigation or fix**

Introduce explicit Loading/Ready/Error states and prevent gameplay updates until required dependencies are valid. Define whether player and text are optional and provide safe behavior for each. Dispose streams with `using`, retain/log a useful error, and implement the promised return action. Avoid a blanket catch for programming errors.

**How to validate**

Test all of the following without a null-reference exception or locked file:

- Missing file, absent directory, empty/truncated file, wrong payload type, and unreadable file.
- Valid scenes with `Player=false`, `Text=null`, empty background, and missing background content.
- Pressing `Z` on the error dialogue returns to the menu.
- A failed file can immediately be reopened/deleted on Windows, demonstrating handle release.

---

## KI-06 — Battle updates mutate lists while continuing to index them

**Affected files/modules**

- `4thof4th/1_Class/4_sceneLoader.cs:95-119`
- `4thof4th/3_BulletStructure/BulletEmisor.cs`
- `4thof4th/2_CharacterStructure/Player.cs`

**Evidence**

- After a player collision removes `bulletsonDisplay[j]`, the same index is immediately read for the off-screen check (`:103-107`). Removing the last element makes that access invalid; otherwise it examines a different bullet and skips one.
- The off-screen branch removes `bulletList[j].bulletsonDisplay[j]` instead of using emitter index `i` (`:106-108`). With multiple emitters this can remove the wrong bullet or throw.
- If an emitter itself is removed at `:100`, execution continues using `bulletList[i]`.
- Player bullets and emitters are also removed inside forward loops (`:111-118`), causing skipped elements and index/lifetime hazards.

**Severity:** High: ordinary collision/off-screen events can crash or corrupt battle behavior.

**Status:** Confirmed unsafe list operations. Exact first crash timing depends on gameplay and list ordering. **Resolved for headless runtime paths in Stage 2 (2026-12-28):** `sceneLoader.UpdateBattle` separates update, collision/expiry and removal phases, defers removals until collections are stable, removes bullets from the owning emitter and applies removals from the end. Seven deterministic tests cover last-bullet hits, multi-emitter off-screen ownership, emitter removal before surviving updates, exactly-once bullet updates, adjacent hit removals, player-bullet/offscreen removals and a 2,000-tick invariant stress run (79 total passing tests); Linux/Mono Debug/Release builds pass. Executable/windowed battle smoke validation remains pending; unrelated projectile/geometry issues (KI-10, KI-11, KI-12) remain open.

**Suggested investigation or fix**

Separate update, collision detection, and removal. Collect entities to remove and apply removals after iteration, or iterate backward with clear ownership. Never index an element after removing it. Give collision events explicit results such as `hit` and `expired` rather than embedding list changes throughout nested loops.

**How to validate**

- Hit the only/last bullet in an emitter.
- Expire bullets from two emitters where outer and inner indices differ.
- Destroy an emitter while player bullets remain.
- Remove adjacent bullets in the same update and verify every remaining bullet updates exactly once.
- Run a deterministic battle stress test for several thousand updates with invariant checks on counts and indices.

---

## KI-07 — Dialogue indexing and script parsing have out-of-range paths

**Affected files/modules**

- `4thof4th/1_Class/5_Dialog.cs:22-89`
- Map dialogue strings in `4thof4th/maps/*.wiml`

**Evidence**

- After appending a character, `dialog_cont[1]` is incremented; auto-wrap then reads `text[dialog_cont[0]][dialog_cont[1]]` (`:40-46`). When the appended character is the final character at that wrap threshold, the index equals the string length.
- Character and segment positions are bytes (`:19`), so long text can wrap the character index rather than safely addressing it.
- Script parsing uses the segment’s `LastIndexOf('_')`, not a validated next delimiter (`:49-51`). Malformed commands or later underscores can produce incorrect substrings/replacements.
- Script commands can increment the segment index inside parsing (`:78-79`), making bounds and state transitions difficult to reason about.
- The primary map contains real `_us_kbr_en_` and `_us_beep2_` commands, so this is active parser code rather than an unused experiment.

**Severity:** High for map-driven dialogue robustness.

**Status:** Confirmed unsafe paths in source. No full graphical dialogue run was performed at audit time. **Resolved for headless runtime paths in Stage 2 (2026-12-28):** added `DialogueParser` with `int` positions, surrogate-pair-safe text units and explicit `_us_name_` tokens; `Dialog` uses separate segment/position/pending-output state, commands no longer mutate segment indices or source text, Enter uses the supplied keyboard state, empty/command-only segments consistently wait for `Z`, and unterminated commands are literal text. The expanded 18-test dialogue matrix covers both repository scripts, Unicode, >255-character text, final-character wrapping, malformed/unknown/inline/adjacent commands and repeated input (89 total tests pass with lifecycle tests); Linux/Mono Debug/Release builds pass. Windowed dialogue smoke validation remains pending. See [dialogue.md](dialogue.md) and [testing.md](testing.md).

**Suggested investigation or fix**

Replace index arithmetic with a small, explicit lexer/state machine: TextSegment, Command, SegmentComplete, DialogueComplete. Use `int`, validate delimiters and lengths before indexing, and keep command side effects separate from parsing. Specify whether Enter skips a segment/dialogue and whether commands are standalone tokens or inline text.

**How to validate**

Create table-driven tests for:

- The current primary and secondary map scripts.
- Empty text/segments, final-character wrapping, lines longer than 255 characters, and multibyte Unicode.
- Unknown, unterminated, adjacent, and inline commands; strings containing additional underscores.
- Last-segment completion and repeated `Z`/Enter input.
- Assertions that no input can produce a negative or out-of-range index.

---

## KI-08 — Screen/resource cleanup is not connected to transitions

**Affected files/modules**

- `4thof4th/4_GameStates/GameStateManager.cs:33-85,104-109`
- `4thof4th/1_Class/1_Startup.cs:48-51`
- `4thof4th/1_Class/2_Menu.cs:102-120`
- `4thof4th/1_Class/5_Dialog.cs:22-31`

**Evidence**

- `RemoveScreen`, `ClearScreens`, and `ChangeScreen` pop states without invoking `UnloadContent`.
- `Startup.UnloadContent` does not call `GameStateManager.UnloadContent`.
- Menu and dialogue create `Texture2D` objects directly, outside `ContentManager`, but their `UnloadContent`/owning code does not dispose them.
- `AddScreen` pushes a state before initialization/loading; if either throws, a partial state remains on the stack.

**Severity:** Medium: repeated transitions can retain resources and failed transitions can leave inconsistent state.

**Status:** Confirmed lifecycle gap. Actual GPU-memory growth requires profiling with a working build. **Resolved for headless runtime paths in Stage 2 (2026-12-28):** `IGameState` is disposable; `GameStateManager` initializes/loads before committing, preserves the active screen when a replacement fails and cleans the failed state, invokes `UnloadContent` then `Dispose` exactly once for remove/clear/change/exit, and `Startup.UnloadContent` calls manager cleanup. `Menu` disposes its directly created rectangle textures, `Dialog` idempotently disposes its owned texture and releases keyboard restoration, and `sceneLoader` cleanup runs through unload/dispose. Seven lifecycle tests cover add/remove/change, failed initialize/load, stack cleanup, owned texture disposal and scene cleanup (89 total tests at that gate). **Code-review cleanup fixed 2026-12-29:** `Startup.UnloadContent` disposes and nulls `spriteBatch` in `finally` even if manager cleanup throws; `GameStateManager` now attempts both `UnloadContent` and `Dispose` per screen while recording failures, preserves original initialize/load exceptions with cleanup failures attached in `Exception.Data`, empties the stack across all screens on `ClearScreens`/`ChangeScreen`, and cleans a newly loaded screen if old-screen cleanup fails. Four regression tests bring the suite to **128 passing tests** on Linux/Mono; Debug build passes. Live GPU-resource/memory measurement and windowed exit smoke remain unverified.

**Suggested investigation or fix**

Define ownership and a symmetrical lifecycle. Unload/dispose an outgoing state exactly once, call manager cleanup from `Startup`, and initialize a new state successfully before committing it as current (or roll back on failure). Clarify which resources belong to `ContentManager` and which require explicit `Dispose`.

**How to validate**

- Instrument a test state to record Initialize/Load/Unload/Dispose counts across add, remove, change, failure, and game exit.
- Repeat menu/intro/scene transitions many times while measuring GPU resources/memory.
- Force content loading to fail and verify no half-loaded screen becomes active and prior resources are released.

---

## KI-09 — Intro state machine makes credits unreachable and has fragile transitions

**Affected files/modules**

- `4thof4th/1_Class/3_Intro.cs:45-111,142-160`

**Evidence**

- `refresh_loading` cycles `cont` only from 0 through 3 because `loading` has four entries (`:11,111`).
- Phase 5 changes scene unless `cont == credits.Length` (`:103-106`), but `credits.Length` is 5. That value is unreachable, so the scene change occurs on the first phase-5 update.
- There is no phase-5 credits drawing path; phase 5 draws the previous boot string and loading spinner (`:134-136`).
- The phase-3 completion branch transitions when `timeout < timeoutw`, rather than after exceeding the delay (`:83`), and timeout is not advanced during the preceding memory increment branch.
- Phase 4 checks `SysInfo.Length` while indexing `tmp` (`:88-93`). They currently both have eight entries, but this is coincidental coupling.
- Initialization starts at `phase1`, not `phase0` (`:147`); whether phase 0 is intentionally disabled needs design confirmation.

**Severity:** Medium: the credits data is unreachable and intro timing is fragile.

**Status:** Confirmed statically except whether skipped phase 0 is intentional. **Resolved for headless runtime paths in Stage 2 (2026-12-29):** `Intro` starts at `phase0` and uses explicit time-based phase timers/counters through title warm-up, clock sweep, glitch beat, BIOS POST (`SysInfo` indexed separately from `tmp`), loader (`tmp.Length`), and credits (`CreditDuration` per entry) before transitioning via an injected factory exactly once. Enter advances exactly one phase per update and skips credits at phase 5; zero-length boot/loader/credit arrays complete safely; memory and progress text no longer depend on string replacement. Six deterministic tests cover ordered transitions, array decoupling, zero-length arrays, small/large frame deltas, skip behavior and credits (95 total tests pass); Linux/Mono Debug/Release builds pass. Windowed visual/audio intro smoke validation remains pending. See [intro.md](intro.md) and [testing.md](testing.md).

**Suggested investigation or fix**

Write the intended phase timeline first. Give each phase its own elapsed timer and data count, use the array actually being consumed, and make credits an explicit state or remove the dead code if intentionally out of scope. Keep all transitions deterministic and skippable if desired.

**How to validate**

- Drive `Update` with controlled `GameTime` values and assert the complete ordered phase sequence.
- Verify every text/boot entry is consumed exactly once and credits remain visible for the specified duration or until skipped.
- Test very small/large frame deltas and zero-length credit/text arrays.
- Confirm the final transition constructs exactly one scene.

---

## KI-10 — Rendering, collision, and viewport geometry can disagree

**Affected files/modules**

- `4thof4th/3_BulletStructure/BulletEmisor.cs:14-19,32-36`
- `4thof4th/6_Utils/utils.cs:10-39`
- `4thof4th/2_CharacterStructure/character.cs:57-70`
- `4thof4th/2_CharacterStructure/Player.cs:53-57`
- `4thof4th/4_GameStates/GameStates.cs:14-19`

**Evidence**

- The emitter loads a 256x256 sprite and draws it at scale `0.15`, but `character.getBoxZone` returns the original sprite and `utils.charactervsbullets` uses full `Width`/`Height`. Its collision area is therefore based on 256x256 rather than the displayed 38.4x38.4.
- Collision pixel data ignores `SpriteEffects.FlipHorizontally`, even though the player flips its rendering.
- `Player.Draw` and `BulletEmisor.Draw` hide the non-virtual `character.Draw` rather than overriding it. Current derived-typed call sites work, but drawing these entities through a `character` reference would omit player bullets and use base emitter rendering without its `0.15` scale (`Player.cs:53-58`; `BulletEmisor.cs:32-36`; `character.cs:68-71`).
- `mainFrame` is captured only in the `GameState` constructor. Fullscreen/resolution changes do not update that rectangle, while drawing/off-screen logic continues to use it.

**Severity:** Medium: visible and logical hitboxes/bounds can differ substantially.

**Status:** Confirmed geometric mismatch. **Owner decision (2026-12-26):** default to the most optimized approach, **circle checks**; a possible legacy demo toggle keeps the original **per-pixel behavior, quirks included**. **Resolved for headless runtime paths in Stage 2 (2026-12-29):** `CollisionGeometry`/`CollisionSettings` provide inscribed-circle checks from scaled render bounds by default and a `LegacyPerPixel` mode preserving the original unscaled/unflipped per-pixel quirks; `BulletEmisor` stores its `0.15` scale and player/emitter drawing override the virtual `character.Draw`; `GameState.RefreshViewport` propagates viewport changes through `GameStateManager` into Menu layout, `Player.UpdateViewport` and battle off-screen checks. Four geometry tests plus updated collision-policy tests pass (99 total); Linux/Mono Debug/Release builds pass. Windowed fullscreen/aspect-ratio visual smoke remains unverified. See [geometry.md](geometry.md) and [testing.md](testing.md).

**Suggested investigation or fix**

Define a single world/render transform per entity and derive collision geometry from it, including scale and flip. Make rendering polymorphic with a deliberate virtual/override contract (or composition) so static reference type cannot change behavior. Decide whether collision should be per-pixel, shape-based, or use intentionally smaller hitboxes. Update viewport/world bounds through a single resize event/policy.

**How to validate**

- Compare drawn bounds and collision bounds at scales `0.15`, `1`, and non-unit scales.
- Draw player and emitter through both derived and base-typed references and verify identical output.
- Test collisions on transparent edges and on both player orientations.
- Toggle fullscreen and test every supported resolution/aspect ratio; verify movement, spawning, drawing, and off-screen removal use the same bounds.

---

## KI-11 — Player constructors/input/update logic contain correctness traps

**Affected files/modules**

- `4thof4th/2_CharacterStructure/Player.cs:19-30,31-88`
- `4thof4th/1_Class/4_sceneLoader.cs:86-126`
- `4thof4th/1_Class/1_Startup.cs:53-64`
- `4thof4th/1_Class/2_Menu.cs:122-187`

**Evidence**

- The custom-position `Player` constructor does not initialize `bullets`; the primary constructor does (`Player.cs:19-30`). Any future use of the former can fail during bullet update/fire.
- `locks` is never set to `true`; it is only checked and set to `false` (`:73-87`). The adjacent comment says jumping should require a new press, so held-key edge locking is not implemented.
- Firing adds a bullet every update while `X` is held and count is below four (`:83-84`).
- Movement, jump, gravity, and firing use per-update increments, not elapsed time. Menu star rotation and global/menu fullscreen toggles also depend on repeated key-down updates; Alt+Enter/Z can toggle repeatedly while held.
- Life starts at 4 but Game Over requires `life < 0` (`sceneLoader.cs:125`), allowing a state with zero life. Whether five hits are intended is a design question, not asserted as a definite off-by-one bug.

**Severity:** Medium.

**Status:** Constructor and input/update behavior confirmed by source. Desired firing cadence and life threshold require design confirmation. **Resolved for headless runtime paths in Stage 2 (2026-12-29):** both `Player` constructors share `InitializePlayer` (bullets/state always initialized); horizontal movement, jump (`JumpSpeed=900`, `Gravity=2000`, exact constant-acceleration integration) and bullet cooldown are elapsed-time based; jump/fire use press edges, fire has `0.2s` cooldown and 4-bullet cap; Game Over triggers at `life <= 0` and restart resets to 4; viewport changes update player bounds/floor; menu star rotation is time-based and fullscreen chord/menu selection are edge-locked. Seven player/projectile tests cover constructors, edge/cooldown/cap, frame-rate equivalence, life threshold/restart and fullscreen edges (106 total tests pass); Linux/Mono Debug/Release builds pass. Windowed input/fullscreen smoke remains unverified. See [player-projectiles.md](player-projectiles.md) and [testing.md](testing.md).

**Suggested investigation or fix**

Initialize common state in one constructor path. Introduce previous/current input snapshots and explicit pressed/released actions. Define firing cooldown, jump rules, and life semantics, then use elapsed seconds for movement/timers where frame-rate independence is intended.

**How to validate**

- Construct players through both constructors and run update/fire tests.
- Hold and release each action across multiple updates; verify exactly the specified number of jumps, shots, and fullscreen toggles.
- Simulate equivalent real time at different update rates and compare positions/cooldowns within tolerance.
- Test life at 1, 0, and -1 against documented Game Over rules.

---

## KI-12 — Generic projectile initialization and angular movement are inconsistent

**Affected files/modules**

- `4thof4th/3_BulletStructure/BulletGeneric.cs:17-50`
- `4thof4th/3_BulletStructure/BulletEmisor.cs:22-27`
- `4thof4th/3_BulletStructure/PlayerBullet.cs`

**Evidence**

- `BulletGeneric(Texture2D e, Vector2 f)` never assigns `f` to `pos`; a generic bullet starts at `(0,0)` until its orbit update runs. `PlayerBullet` has to assign the position itself.
- `angle` advances by 2 and resets at 360, suggesting degrees (`BulletGeneric.cs:48-49`), but `Math.Cos(angle)`/`Math.Sin(angle)` expect radians (`:44-45`).
- Angle changes every update while position only changes when `timeoutmov > 0.067f`, further coupling trajectory to update rate.
- Movement after firing uses per-update distance/speed steps rather than elapsed time (`:23-41`).

**Severity:** Medium: enemy projectile spawn and trajectories do not match the apparent orbit design.

**Status:** Confirmed source-level mismatch. Visual severity needs a runtime capture after the build baseline exists. **Resolved for headless runtime paths in Stage 2 (2026-12-29):** `BulletGeneric` assigns its constructor position; enemy bullets orbit for 4 s at radius 30 around emitter offset 14 at 120 deg/s using degrees converted with `MathHelper.ToRadians`, wrap continuously across 360°, then capture direction toward the player and move at 480 px/s; all position updates use elapsed time and preserve leftover time across large deltas. `PlayerBullet` moves upward at 540 px/s from elapsed time. Seven player/projectile tests cover constructor positions, orbit/wrap/fired frame-rate equivalence and player-bullet motion (106 total tests pass); Linux/Mono Debug/Release builds pass. Windowed visual trajectory verification remains pending. See [player-projectiles.md](player-projectiles.md) and [testing.md](testing.md).

**Suggested investigation or fix**

Initialize generic position from the constructor argument. Specify the trajectory mathematically, convert degrees with `MathHelper.ToRadians` (or store radians consistently), and advance angle/position using elapsed seconds. Keep player and enemy motion policies separate if they no longer share behavior.

**How to validate**

- Assert the initial generic bullet position equals the supplied emitter position.
- Sample one complete orbit and verify radius, direction, continuity at the wrap point, and expected angular speed.
- Compare trajectories under different update-step sequences totaling the same elapsed time.
- Add regression tests for the transition from orbiting to fired movement.

---

## KI-13 — OS-information, file, keyboard, and beep integrations lack compatibility boundaries

**Affected files/modules**

- `4thof4th/5_OtherEngines/NEIO.cs:17-84`
- `4thof4th/5_OtherEngines/NeoRetroAudioEngine.cs:11-33`
- `4thof4th/1_Class/3_Intro.cs:148-156`
- `4thof4th/1_Class/5_Dialog.cs:61-85`

**Evidence**

- WMI properties are dereferenced with `queryObj[...].ToString()` without null/missing-value handling; formatted values are then truncated/parsed with assumptions about length and format (`NEIO.cs:30-65`). Searchers/objects are not disposed.
- `getRandomNameFiles` handles only OS major versions 5 and 6. On other versions its fallback is one empty string, followed by substring operations. The `LastIndexOf("\\") + 2` calculation also skips the first filename character when a separator exists (`:70-84`).
- `_us_get_files` therefore has fragile behavior even on current Windows, although the primary map does not invoke it.
- `_us_beep` requests frequency 32 Hz (`Dialog.cs:84`); Windows `Console.Beep` documents a minimum of 37 Hz. Audio runs on an unobserved thread with no exception handling (`NeoRetroAudioEngine.cs:29-32`).
- Keyboard lock changes have no platform guard and no explicit restoration policy. This appears intentional to the game concept, so it should be made safe/explicit rather than deleted merely for being unusual.

**Severity:** Medium; potentially High for New Game on systems where required WMI data is unavailable.

**Status:** Partially confirmed: fragile operations are present, but provider values and exact OS exceptions are environment-dependent. **Stage 2 implementation (2026-12-28):** WMI is contained in Windows `LegacyWmiSystemInfoProvider` behind `ISystemInfoProvider`, with deterministic multi-device selection, defensive property parsing, validated `SystemInfoSnapshot` DTO and presentation formatting; `SystemInfoLoader` bounds discovery with a timeout and returns fallback diagnostics. User/file access is behind `IUserInfoProvider`/`IDesktopFileService` (portable desktop path, base filenames, Unicode, empty/missing folder handling); keyboard LEDs are behind `IKeyboardLedService` with a non-Windows no-op and Windows restoration on dialogue disable/completion/scene clear; audio is behind the single `IRetroAudioService`, validates sheets, contains worker failures and is silent on non-Windows. 14 platform tests (72 total) and Linux/Mono Debug/Release builds pass. **P4.3 update (2026-12-29):** `LegacyWmiSystemInfoProvider` and direct `System.Management` query code were removed; shared `UsagiEngine.Platform` Hardware.Info 110.0.0.1 now provides BIOS/CPU/computer-system/memory records on both hosts, and Core `SystemInfoHardwareMapper` selects multi-device records deterministically and normalizes missing/null/short/nonnumeric values. Tests now cover multi-device and malformed fixtures plus a source guard, and Linux `net10.0` + `net48`/Mono adapter smoke passes. **P4.4 update (2026-12-29):** `Console.Beep`/per-request threads were replaced by the shared PC Speaker mixer + MonoGame streaming output on both hosts (138 tests total); WAV/PCM determinism, rests, invalid/overflow inputs, bounded retrigger/queue, volume/mute, device-failure silence, lifecycle stop/shutdown and no-`Console.Beep` source guard are covered. Live audio listening/latency and actual Windows WMI/user32 execution and macOS smoke tests remain unverified.

**Suggested investigation or fix**

Return a validated system-info DTO with defaults instead of positional formatted strings. P4.3 replaced direct `System.Management` queries with `Hardware.Info` behind `ISystemInfoProvider` using selective refreshes and the existing timeout/fallback policy. Use OS-appropriate known-folder/path APIs or disable file introspection. P4.4 replaced `Console.Beep` and per-request threads with the software PC Speaker/shared mixer, validates note parameters and surfaces playback failures as diagnosed silence. Require an explicit policy for host keyboard side effects and their restoration.

**How to validate**

- Mock missing, null, short, nonnumeric, and multi-device provider values (implemented in P4.3 Core mapper fixtures); live Windows/macOS provider behavior remains to verify.
- Test Windows 10/11 and unsupported-OS fallbacks for every script command.
- Test empty desktops, Unicode filenames, paths without separators, and fewer files than requested.
- Test the software beeper's minimum/maximum/invalid values and deterministic PCM, and ensure device/playback failures cannot terminate the process silently.
- Verify keyboard lock state behavior on entry, exit, Alt+Tab, and scene transition according to the chosen policy.

---

## KI-14 — Several exposed feature flags/options have no implementation

**Affected files/modules**

- `4thof4th/1_Class/2_Menu.cs:21-22,144-170`
- `4thof4th/1_Class/4_sceneLoader.cs:66-71,120-125,165-170`
- `4thof4th/2_CharacterStructure/Enemy.cs`
- `ClassLibrary1/scene.cs`
- `4thof4th/5_OtherEngines/NeoRetroAudioEngine.cs`

**Evidence**

- Resolution selection has no action (`Menu.cs:161`); “Load Map” loads a fixed map rather than offering selection.
- `Scene.Enemy` has an empty branch, `Enemy.Update` is empty, and scene enemy-list data is unused.
- Scene FX, beep/synth/PCM settings, and several audio methods/fields are placeholders.
- `inputmodes.Menu` is not handled; Game Over draws an empty string on a black screen.
- The secondary map declares `Enemy=true`, but the loader would not create an enemy from that flag.

**Severity:** Low as prototype scope; Medium if these options are presented as supported in a release.

**Status:** Confirmed unfinished functionality, not automatically a defect in an alpha. **Resolved for Stage 2 feature honesty (2026-12-29):** [feature-support.md](feature-support.md) records explicit decisions for every menu option, scene flag and engine placeholder. `FeatureSupport` emits diagnostics for unimplemented `FX`, `enemy`, `enemylist`, `beep_bgm`, `synth_bgm` and `pcm_bgm` flags; `sceneLoader.FeatureDiagnostics` exposes them and battle draw shows the warning. Menu removes the no-op Resolution option and labels fixed-map loading “Cargar Escena Demo”; Game Over draws instructions with Z restart and X menu recovery. The legacy `notesbeeper` and PCM/Synth placeholders remain excluded/scheduled for roadmap 4.4/4.5 rather than presented as working. Three feature-support tests bring the suite to 113 passing tests; Linux/Mono Debug/Release builds pass. Windowed UI/menu smoke remains unverified. **Audio contract added (2026-12-29, roadmap 3.3):** `RetroAudioContract` validates legacy note sheets (1–32767 Hz, 1–60000 ms, bounds/row/total limits, no rests in legacy sheets, 32 Hz preserved) and deterministic `USAGIFM 1` FM clips (sample-timed patch/note/register events, loops, limits, malformed rejection); channel/command/queue contract and reference fixtures are documented in [audio-contract.md](audio-contract.md). Four contract tests bring suite to 119 passing tests; playback engines remain 4.4/4.5. **PC Speaker playback added (2026-12-29, roadmap 4.4):** shared Core PC Speaker/mixer/MonoGame streaming output replaced `Console.Beep` and per-request threads; intro/dialogue beep sequences render software PCM with bounded retrigger, volume/mute, failure containment and lifecycle stop/shutdown; 8 tests bring the suite to 138. Scene `beep_bgm` still has no runtime sheet loader. **FM playback added (2026-12-29, roadmap 4.5):** Core `IFmSynth`/`FmPatch`/`StubFmSynth`, `FmPatchTranslator`, sample-timed `FmClipScheduler` and `FmClipAssetLoader`; modern `UsagiEngine.Fm.Nuked` over unmodified separate `NukedOPL3Sharp 1.3.1` (OPL3 mode/panning/2-op+4-op/frequency/velocity/loop/voice reuse), legacy silent stub with host-aware `FeatureSupport` diagnostic; runtime `Content/audio/synth_clip.fmclip` (`runtime-audio`); modern-only Nuked allowlist/LGPL text/source/build/relink packaging, legacy archives exclude Nuked. 8 Core tests (146 total) + 5 modern `FmAdapterTests` pass; live listening remains unverified. **Editor document workflow added (2026-12-29, roadmap 3.4):** `SceneEnemyEntry`, `SceneDocument` and `SceneEditorSession` provide typed enemy entries, every safe-schema field, open/new/edit/undo/redo/dirty state, schema+content-root validation, atomic `.ubm` save with `.bak` backup, protected-fixture refusal, read-only/write-failed statuses, preview snapshots and reload; 5 headless tests bring suite to 124 passing tests. **ImGui editor overlay added (2026-12-29, roadmap 4.6):** `UsagiEngine.Tools` (`netstandard2.0`, `ImGui.NET 1.91.6.1`) shares ImGui panels over Core `SceneEditorController`/`SceneEditorSession`, with separate per-MonoGame-version renderer/input adapters (`UsagiEngine.MonoGame36`/`UsagiEngine.MonoGame38`) compiled only in explicit `UsagiTools=true` builds with separate `bin-tools/` outputs. F10 toggles the overlay; while open simulation/input is paused, edit/preview modes are explicit, all safe-schema fields/assets/dialogue preview work, invalid saves are blocked, `.ubm` saves stay atomic with `.bak`, dirty close prompts, reload is transactional, and renderer/context/input/font/preview resources dispose on shutdown. The 2026-12-30 update adds the ImGui Runtime Debug panel (replacing legacy sceneLoader SpriteBatch debug fields in tools builds), debug/player/game-status overrides and validated map loading that replaces the current game screen only after validation. Normal builds/archives exclude editor/ImGui/cimgui via per-host allowlists; tools archives include ImGui.NET/Dear ImGui/cimgui MIT licenses. 4 editor/runtime tests (150 total), `EditorToolsSmoke` on `net10.0` + `net48`/Mono, tools builds/allowlists and local archives verified; interactive GPU/input/DPI and Windows/macOS tools runtime remain unverified. See [editor-scope.md](editor-scope.md) and [editor-tools.md](editor-tools.md).

**Suggested investigation or fix**

Create a feature-support inventory. For each option/field, choose implement, explicitly disable with a clear label, or remove from the public data contract during a versioned migration. Avoid silently accepting flags that have no effect. Implement the retained beeper and synth flags through roadmap 3.3, 4.4, and 4.5: a defined clip contract, software PC Speaker playback, and `NukedOPL3Sharp`-backed OPL3-like FM synthesis for PC-9801-inspired audio. Add safe typed editing of retained scene fields through the development-only ImGui Structures editor in roadmap 3.4 and 4.6, with an in-game host and an optional standalone host sharing the same document layer.

**How to validate**

- Every enabled menu option has a testable behavior.
- Every supported scene property has a deserialization plus runtime behavior test.
- Unsupported map flags produce a clear diagnostic instead of a misleading scene.
- Game Over has a specified, tested restart/return flow.

---

## KI-15 — Content and map packaging have drifted from the source inventory

**Affected files/modules**

- `4thof4th/4thof4th.csproj:102-163`
- `4thof4th/Content/Content.mgcb`
- `4thof4th/maps/scenetest2.wiml`
- `4thof4th/Content/FX/VHS.fx`
- `4thof4th/Content/Sprites/misc/scircle_orig.png`

**Evidence**

- `scenetest.wiml` has `CopyToOutputDirectory=PreserveNewest`; `scenetest2.wiml` has no project item.
- `VHS.fx` is a project `Content` item but is absent from `Content.mgcb`, and no C# code loads it.
- `scircle_orig.png` is tracked but not built or referenced.
- These may be intentional source-only assets, but there is no manifest distinguishing source-only from runtime-required files.

**Severity:** Low for the current fixed-map flow; Medium for future map/shader distribution.

**Status:** Confirmed configuration drift; runtime impact is conditional on intended use. **Resolved for Stage 2 packaging (2026-12-29):** `4thof4th/content-manifest.txt` is authoritative for all tracked asset files (9 runtime-content, 1 runtime-map, 19 source-only; the dormant GPL VHS shader was later removed from the repository on 2026-12-29 by KI-17 decision); `Content.mgcb` builds only the 9 runtime content assets; only `maps/scenetest.ubm` is copied as a runtime map; source fixtures, `scenetest2.ubm`, `scircle_orig.png`, `ori_background_battle.png` and VHS are not packaged/built. `tools/verify-output.sh` enforces the release output allowlist, and 2 manifest/content smoke tests ensure classification/build consistency and logical-name loading (115 total tests pass); Linux/Mono Debug/Release builds pass. Actual packaged OS archives and smoke remain for roadmap 3.5. See [content-manifest.md](content-manifest.md) and [testing.md](testing.md).

**Suggested investigation or fix**

Define the intended runtime asset manifest and distinguish source material, experimental assets, and required output. Add dormant assets to the content/output pipeline only when their feature is implemented; otherwise document their source-only status rather than copying everything indiscriminately.

**How to validate**

- Compare the release output against an explicit allowlist of required content.
- Load every runtime asset by its logical name in a content smoke test.
- Verify both maps if both are meant to ship, and verify the shader compiles/loads before advertising the VHS effect.
- Perform a case-sensitive-filesystem content build/run to catch path casing differences.

---

## KI-16 — There is no automated regression or CI safety net

**Affected files/modules**

- Entire solution, especially scene loading, dialogue, state transitions, collisions, and projectile logic
- Build/release configuration

**Evidence**

- No test project, test framework configuration, CI workflow, or test documentation exists.
- Game logic is coupled to graphics, static input, global state, WMI, and threads, making isolated tests difficult.
- `GameStateManager` contains repeated `catch (Exception) { throw; }` blocks that add no diagnostics; `sceneLoader` converts all map errors to a Boolean.
- The audit could compile only `Structures`; the main source was not compiler/analyzer-validated on the original framework.

**Severity:** High for safe maintenance and any attempted upgrade.

**Status:** Resolved for the Linux CI safety net (2026-12-29): the dependency-free characterization suite (`./tests/run-tests.sh`, currently 150 tests after P4.6 editor/runtime tests), Hardware.Info adapter smoke (`net10.0` + `net48`/Mono on Linux), modern Nuked FM adapter tests (`tests/FmAdapterTests`, 5 tests), 9-asset content + runtime-audio smoke, output allowlist (`tools/verify-output.sh`), release archive script and `.github/workflows/ci.yml` (GitHub Actions `ubuntu-24.04`) are implemented. The workflow provisions Mono 6.8/xbuild, Arial via `ttf-mscorefonts-installer`, and the pinned MonoGame 3.6 SDK installer (SHA-256), then runs tests, smokes, Debug/Release builds for both hosts, output allowlists and archive packaging (strict on `v*` tags, `--allow-untagged` on other refs), uploading archives as an artifact. Windows archives are produced from the Linux build; live audio listening and Windows/macOS runtime smoke are not automated.

**Suggested investigation or fix**

First add characterization tests around current map DTOs and deterministic logic, using the legacy toolchain where necessary. Introduce narrow seams for time, input, content, OS services, and audio rather than rewriting everything at once. Add CI only after the build prerequisites can be provisioned legally and reproducibly. Preserve useful exception context when touching error handling.

**How to validate**

- A single documented command builds and runs tests from a clean environment.
- Tests reproduce KI-05 through KI-12 before fixes and pass afterward.
- CI builds both configurations, builds content, runs tests, and archives logs/artifacts.
- A deliberate failing test causes the workflow to fail, proving the tests actually execute.

---

## KI-17 — Third-party licensing/provenance is not release-ready

**Affected files/modules**

- `4thof4th/Content/FX/VHS.fx`
- `4thof4th/Content/Fonts/*`
- `4thof4th/doc (obsoleto e inutil)/LICENSE.txt`
- `4thof4th/doc (obsoleto e inutil)/fonts/dos437.txt`
- Repository root/distribution package

**Evidence**

- The shader contains GPL notices and multiple attributions.
- Historical notes list font authors/URLs, but there is no consolidated third-party notice tied to the actual shipped files.
- No root project license was found.
- Some similarly named font files appear in both content and historical document directories; exact provenance/version matching needs review.

**Severity:** Medium and a potential release blocker; no runtime impact.

**Status:** Confirmed documentation/inventory gap. This audit does not conclude that any license has been violated. **Rechecked after content-manifest work (2026-12-29):** `THIRD_PARTY_NOTICES.md` records known runtime provenance/notices (KTEGAKI/Spicy-Sweet, PERFECT DOS VGA 437/Zeh Fernando, Arial build requirement, project art, MonoGame/SDL/OpenAL), excludes the GPL VHS shader from runtime output, and lists source-only material.

**Resolved for P1–P3 release preparation by owner decisions (2026-12-29):**
- Root **Apache-2.0** `LICENSE` and `NOTICE` (`Copyright 2017-2026 Gabriel Bustillo del Cuvillo`) added; project code and commissioned artwork are covered, while third-party components remain under their own licenses.
- `LICENSES/` added with **MonoGame 3.6 MS-PL/MIT**, **SDL2 zlib** and **OpenAL Soft 1.17.1/1.17.2 LGPL-2.0-or-later** texts. `THIRD_PARTY_NOTICES.md` records the binaries' notice, dynamic-library nature, upstream source locations/tags (`openal-soft-1.17.1`, `openal-soft-1.17.2`) and replacement/relink note.
- **GPL `Content/FX/VHS.fx` removed from the repository** (historical Git commits retain it; nothing compiled/loaded/packaged it).
- **Project artwork:** owner confirms Carlos Ruiz Santiago's credited artwork was commissioned and paid for, with rights to use and distribute as part of the project.
- **KTEGAKI:** retained unchanged for P1–P3 historical fidelity per owner decision (no standalone font mirror); official terms at <https://font.spicy-sweet.com/> allow free personal/commercial use but ask not to modify/distribute/sell the font file itself. This is a documented owner-accepted P1–P3 limitation to revisit in P4 or replace/obtain permission if required. It is not legal advice and not a full legal clearance opinion.
- **PERFECT DOS VGA 437 Win:** owner accepts relying on the DaFont `100% Free` listing plus attribution in `THIRD_PARTY_NOTICES.md`.
- **Arial:** retained as an explicit build requirement; Arial TTF is not redistributed, while `debug.xnb` is built from installed Arial on the build machine.

**Suggested investigation or fix**

**Owner decision (2026-12-26):** prototype binaries may be distributed, with the required third-party notices. Inventory each redistributed asset, original source, author, license version, modifications, and redistribution obligations. Decide and add the project’s own license with the owner’s approval, generate third-party notices for the actual package, and obtain legal advice for GPL/asset compatibility if distributing the shader or derivatives.

**Owner decision (2026-12-29 — P4 licensing posture, IMPLEMENTED: Hardware.Info P4.3; Nuked P4.5; ImGui tools P4.6):** Usagi's own code and commissioned artwork are released under **Apache-2.0** (`LICENSE`/`NOTICE`). Modern `net10.0` archives that enable `NukedOPL3Sharp` treat it as **`LGPL-2.1-only`**: unmodified separate dynamically linked `NukedOPL3Sharp.dll` (no source copying into Core, no ILMerge/static merge), `LICENSES/LGPL-2.1.txt`, explicit `THIRD_PARTY_NOTICES.md` entry, exact corresponding source zip + build instructions and `RELINKING.md`. Legacy `net48` uses a silent FM stub and ships no Nuked DLL. P4.3 added MIT notices/license texts for `Hardware.Info` and its resolved transitive packages; P4.6 added ImGui.NET 1.91.6.1, Dear ImGui and cimgui MIT notices/license texts and tools-only archive packaging (`UsagiEngine.Tools.dll`, `ImGui.NET.dll`, target-OS `cimgui` native, `docs/editor-tools.md`). Normal player builds/archives exclude all editor/ImGui/cimgui files via allowlists. Rules recorded in [p4-migration-plan.md](p4-migration-plan.md) section 6, [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md) and [editor-tools.md](editor-tools.md).

**How to validate**

- Every file in a release archive maps to either project ownership or a documented third-party license.
- Required license/notice texts and source offers, where applicable, accompany the package.
- Font and shader files can be traced to their exact upstream versions.
- A release checklist includes this review.

---

## KI-18 — Multi-color UI gradients use inconsistent axes

**Affected files/modules**

- `4thof4th/6_Utils/utils.cs:46-87`
- Current callers in `2_Menu.cs` and `5_Dialog.cs`

**Evidence**

- In the four-color case, `leftColor0` interpolates using `y / (width - 1)` while `rightColor0` uses `y / (height - 1)` (`utils.cs:64-67`).
- The three-color case repeats the same width/height inconsistency (`:69-72`).
- Current menu/dialog calls provide one background color, so they do not exercise these branches.

**Severity:** Low; latent visual defect for future non-square, multi-color textures.

**Status:** Confirmed dormant implementation inconsistency. **Resolved in Stage 2 (2026-12-29):** `CreateRoundedRectangleTexture` now validates positive dimensions and color-list limits and uses normalized X over `width-1` and Y over `height-1` for 3/4-color gradients, with documented corner mappings (4-color: 0 TL, 1 BL, 2 TR, 3 BR; 3-color: 0 TL, 1 TR/BL, 2 BR). One-color and two-color (horizontal) outputs remain compatible. Four pixel-value tests cover validation, one-color stability, horizontal two-color and normalized 3/4-color axes (110 total tests pass); Linux/Mono Debug/Release builds pass. Windowed UI visual smoke remains unverified. See [testing.md](testing.md).

**Suggested investigation or fix**

Document the intended corner-to-corner gradient mapping, then use consistent normalized axes. Add dimension/argument validation and golden-image or pixel-value tests before using the dormant branches.

**How to validate**

- Generate a non-square texture with three/four distinct colors.
- Assert exact corner colors and monotonic interpolation along horizontal and vertical center lines.
- Verify existing one-color menu/dialog textures remain unchanged.

---

## Investigation limits

The following were **not** established by this audit:

- That the original Visual Studio/MonoGame environment fails to compile the main source.
- The exact first runtime crash or visual behavior on any OS.
- Actual memory growth, frame-rate behavior, audio behavior, or native-library loading.
- A demonstrated security exploit or malicious map.
- A licensing violation.

Those require the baseline environment and validation steps described above and in [roadmap.md](roadmap.md).
