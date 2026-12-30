# Architecture and Current-State Audit

**Audit date:** 2026-12-21  
**Audited revision:** `5b08a95010d2987a887b70c9cd0ba0854ba19525` (`main`, tag `0.1.0-alpha`)  
**Latest repository commit:** 2017-06-09  
**Scope:** Static source/configuration review, asset and map inspection, and build attempts. No game runtime test was possible because the legacy MonoGame build prerequisites are absent on the audit host.  
**Stage 2 update (2026-12-23):** KI-03 runtime map loading now uses the versioned data-only `.ubm` binary format via `Structures.SceneMapReader`/`SceneMapLoader`; no supported runtime path uses `BinaryFormatter`. KI-05 replaced `sceneLoader.load`'s boolean contract with `SceneMapLoadResult`, added explicit `Loading`/`Talking`/`Battle`/`GameOver`/`Error` states, and implemented error-dialogue return-to-menu recovery. See [map-format.md](map-format.md), [scene-loading.md](scene-loading.md) and [testing.md](testing.md). Original `.wiml` files and Stage 1 JSON exports remain fixtures. **Stage 2 update (2026-12-28/29):** an owner decision selected cross-platform DesktopGL on Windows, Linux and macOS; runtime map paths now use `GamePaths.MapPath`, OS/audio integrations sit behind `PlatformHostServices` interfaces with Windows/fallback implementations, ClickOnce metadata was removed, battle updates use deterministic phased removals (KI-06), dialogue uses a bounds-safe parser (KI-07), screen transitions have transactional disposal (KI-08), the intro uses deterministic timed phases/credits (KI-09), render/collision/viewport geometry uses scaled circle hitboxes with a legacy per-pixel toggle (KI-10), player/projectile input and motion are time/edge based (KI-11/KI-12), dormant 3/4-color gradient axes are normalized (KI-18), feature-support diagnostics/UI honesty are recorded (KI-14), content/output packaging is governed by the authoritative manifest and output allowlist (KI-15/KI-17), the retro-audio contract/validators with reference fixtures are defined (P3.3), and the host-independent Structures editor document/session API is implemented (P3.4); the test suite has 150 passing tests on Linux after the P4.6 editor/runtime tests plus 5 modern-only `FmAdapterTests` (Nuked golden PCM/panning/4-op/scheduler) and `EditorToolsSmoke` on `net10.0` + `net48`/Mono. P4.3 added the shared `UsagiEngine.Platform` Hardware.Info adapter on both hosts; P4.4 replaced `Console.Beep`/per-beep threads with the shared PC Speaker mixer and MonoGame streaming output; P4.5 added Core `IFmSynth`/`FmPatch`/USAGIFM scheduler + modern-only Nuked adapter and legacy silent stub; P4.6 added the opt-in `UsagiTools=true` shared ImGui Structures editor overlay with per-host MonoGame adapters and tools-only packaging/allowlists, plus a Runtime Debug panel replacing legacy sceneLoader SpriteBatch debug fields with player/status overrides and validated map loading into the active game screen. See KI-02, KI-04, KI-06-KI-18, [feature-support.md](feature-support.md), [content-manifest.md](content-manifest.md), [audio-contract.md](audio-contract.md), [editor-scope.md](editor-scope.md), [dialogue.md](dialogue.md), [intro.md](intro.md), [geometry.md](geometry.md), [player-projectiles.md](player-projectiles.md) and [testing.md](testing.md).

## 1. Purpose and current state

`4thof4th` is a small, single-player 2D game prototype written in C# with MonoGame/XNA APIs. The implemented experience consists of:

1. A main menu and partial settings/about screens.
2. A stylised boot/BIOS intro driven by system information and retro sound effects.
3. Binary map loading.
4. Typewriter dialogue with embedded `_us_..._` commands.
5. A minimal battle scene with a controllable player, two bullet emitters, projectiles, and per-pixel collision checks.

The menu credits and source refer to an in-house “Usagi Engine”; there is no separate engine package in this repository. The engine-like code is the game-state, utility, NEIO, and audio code inside the main project.

This is an **early prototype/pre-alpha codebase**, not a feature-complete game. The tag is `0.1.0-alpha`; empty implementations and placeholders are consistent with that stage and are not automatically defects. Confirmed defects and unfinished features are tracked separately in [known-issues.md](known-issues.md).

There are two projects and approximately 1,591 lines of C# including assembly metadata. There is no README, automated test project, CI configuration, package lock file, or documented support matrix.

## 2. Solution layout

| Path | Role | Current state |
|---|---|---|
| `4thof4th.sln` | Visual Studio solution with Debug/Release, Any CPU configurations | Visual Studio 2017-era solution; two projects |
| `4thof4th/4thof4th.csproj` | Windows executable (`WinExe`) and MonoGame content build | Legacy, non-SDK project; .NET Framework 4.5; DesktopGL |
| `ClassLibrary1/Structures.csproj` | `Structures.dll` class library | Legacy .NET Framework 4.5 library |
| `ClassLibrary1/scene.cs` | Legacy map data contract | Global-namespace `scene` class with ten private fields; unchanged for legacy fixture compatibility |
| `ClassLibrary1/SceneMapFormat.cs`, `SceneMapReader.cs`, `SceneMapWriter.cs`, `SceneMapLoader.cs` | Versioned safe binary map format and loading result | `.ubm` (`USAGIMAP`) v1 schema, validation, safe reader/writer, and explicit `SceneMapLoadResult` status/diagnostic mapping |
| `ClassLibrary1/SceneEditorDocument.cs` | Host-independent editor document/session API | Typed enemy entries, all safe-schema fields, undo/redo/dirty/validation and atomic save/backup without MonoGame/ImGui |
| `ClassLibrary1/notesbeeper.cs` | Placeholder note data | Unused; one unused field |
| `4thof4th/Program.cs` | Process entry point | Constructs and runs `Startup` |
| `4thof4th/1_Class/` | Menu, intro, scene loading, dialogue | Main gameplay flow |
| `4thof4th/2_CharacterStructure/` | Character base, player, enemy | Player is partly implemented; enemy update is empty |
| `4thof4th/3_BulletStructure/` | Player/enemy projectiles and emitters | Minimal prototype logic |
| `4thof4th/4_GameStates/` | Screen abstraction and singleton stack manager | Only the top screen updates/draws |
| `4thof4th/5_OtherEngines/` | OS integration and retro audio | `PlatformHostServices` interfaces; shared Hardware.Info provider (`UsagiEngine.Platform`); shared PC Speaker mixer + MonoGame `DynamicSoundEffectInstance` output; Windows `user32` keyboard-LED adapter with Linux/macOS no-op |
| `4thof4th/6_Utils/` | Pixel collisions and procedural UI textures | Synchronous CPU implementations |
| `4thof4th/Content/` | Fonts, sprites, backgrounds, MonoGame content project | Ten assets are listed in `Content.mgcb` |
| `4thof4th/maps/` | Two `.ubm` runtime maps plus preserved `.wiml` originals and `.json` Stage 1 exports | `.ubm` is the versioned safe binary format (v1); `.wiml` uses legacy `BinaryFormatter` and is fixture-only |
| `4thof4th/doc (obsoleto e inutil)/` | Historical design notes, diagrams, font notes | Explicitly marked obsolete/useless; not authoritative for current code |

## 3. Runtime architecture

```text
Program.Main
    |
    v
Startup : Microsoft.Xna.Framework.Game
    |-- GraphicsDeviceManager (1280 x 720 initially)
    |-- SpriteBatch
    |-- ContentManager (RootDirectory = "Content")
    |
    v
GameStateManager (singleton, Stack<IGameState>)
    |
    +-- Menu
    |     |-- New Game -> Intro -> sceneLoader(GamePaths.MapPath("scenetest.ubm"))
    |     |-- Load Map -> sceneLoader(GamePaths.MapPath("scenetest.ubm"))
    |     |-- Settings / About / Exit
    |
    +-- sceneLoader
          |-- SceneMapLoader -> SceneMapLoadResult -> SceneMapDocument -> scene (validated v1 .ubm)
          |-- Loading / Talking / Battle / GameOver / Error states
          |-- Error dialogue -> return to Menu
          |-- ContentManager -> fonts/background/sprites
          |-- Dialog -> NEIO + NeoRetroAudioEngine
          |-- Player -> PlayerBullet
          |-- BulletEmisor -> BulletGeneric
          |-- utils -> collision/off-screen/texture helpers
```

### Game loop

`Startup.Update` delegates to the current state, then handles global exit and fullscreen input. `Startup.Draw` clears the device and delegates drawing to the current state. Each state receives the same `GraphicsDevice`, `GraphicsDeviceManager`, and game `ContentManager`.

`GameStateManager.ChangeScreen` clears the complete stack and pushes the new state. There is no scene composition or overlay stack in practice. Screen initialization is synchronous:

```text
Push -> Initialize -> LoadContent
```

The menu’s “Loading” display is therefore not an asynchronous loading system; construction and state transitions occur on the game thread.

### State-specific flow

- **Menu:** keyboard-driven (`Z` accept, `X` back, arrows navigate). New Game and Load Map both ultimately load the same map; New Game first runs the intro.
- **Intro:** an explicit time-based phase machine drives the simulated firmware/boot sequence from `phase0` title warm-up through clock sweep, glitch beat, BIOS POST (`SysInfo`), loader (`tmp`) and a credits reel. During initialization it requests system information through `NEIO`/`ISystemInfoProvider` with a bounded timeout and formats the validated DTO; phase 3 starts the beep through `IRetroAudioService`. Enter skips one phase per update and the final scene factory is invoked exactly once. Non-Windows hosts use deterministic fallback values. See [intro.md](intro.md).
- **Scene loader:** initializes in `Loading`, then on successful map/content initialization enters `Talking` (when a dialogue exists) or `Battle`; dialogue completion changes to `Battle`. Missing/unreadable/invalid maps, content-load failures, or `Player=false` enter `Error`; the error dialogue updates independently and its completion returns to a fresh `Menu`. `GameOver` displays a blank black screen and resets player life when `Z` is pressed. Loading/error states do not advance gameplay; `Update` guards null player/dialogue cases. See [scene-loading.md](scene-loading.md).
- **Dialogue:** semicolon-delimited segments type one Unicode text unit at a time through `DialogueParser`/`Dialog` state. Inline `_us_..._` commands can toggle keyboard LEDs, obtain user/file information and beep; they execute when reached without mutating segment state. `Z` advances completed segments; `Enter` skips the dialogue immediately using the supplied keyboard state. See [dialogue.md](dialogue.md).
- **Battle:** all entity updates and collision handling are synchronous. `sceneLoader.UpdateBattle` separates updates, collision/expiry detection and reverse collection removal; bullets and emitters remain mutable lists but are not mutated during indexing; drawing uses one `SpriteBatch` per state.

## 4. Module responsibilities and coupling

### Game-state infrastructure

- `4thof4th/4_GameStates/IGameState.cs` defines the screen lifecycle.
- `GameStates.cs` supplies shared graphics references and maintains `mainFrame` from the current viewport via `RefreshViewport`/`OnViewportChanged`.
- `GameStateManager.cs` owns states and content initialization.

The singleton and direct `GameStateManager.Instance` calls make transitions easy to locate but tightly couple states to global process state. `IGameState` now extends `IDisposable`; `GameStateManager` initializes/loads a screen before committing it, keeps the current screen active if a replacement fails, and calls `UnloadContent` then `Dispose` exactly once during remove/clear/change/exit (KI-08). `Startup.UnloadContent` delegates manager cleanup.

### Characters and projectiles

`character` owns sprite data, position, scale, effects, cached pixel data and shared render/hitbox geometry getters. `Player`, `Enemy`, and `BulletEmisor` inherit from it. `BulletGeneric` separately duplicates sprite/pixel-data ownership, while `PlayerBullet` derives from it. `BulletEmisor` stores its `0.15` render/collision scale; default hit testing uses inscribed circles from scaled bounds, with `CollisionSettings.Mode` providing the legacy per-pixel demo toggle. `character.Draw` is virtual and `Player`/`BulletEmisor` override it so drawing through base references preserves derived behavior. `GameState.RefreshViewport` updates `mainFrame` and propagates viewport changes to states/player bounds. See [geometry.md](geometry.md).

Input, movement, firing, collision response, and rendering remain directly coupled in the prototype, but player horizontal/jump/fire handling, player bullets and enemy orbit/fired movement now use elapsed-time calculations; jump/fire use press edges with a fire cooldown, and fullscreen chord/menu selection are edge-locked. See [player-projectiles.md](player-projectiles.md).

### Scene model and persistence

`ClassLibrary1/scene.cs` is the legacy map DTO containing flags and fields for player, background, enemies, sound, and text. The game project references `Structures.csproj` directly. Stage 2 KI-03 added `SceneMapFormat`, `SceneMapReader`, `SceneMapWriter` and `SceneMapDocument`; the runtime now loads validated v1 `.ubm` files through `SceneMapLoader`/`SceneMapReader`, with the explicit `SynthClipPath` reference held on `SceneMapDocument` rather than overloading `beep_path`. KI-05 added `SceneMapLoadResult` (status, document only on success, diagnostic message, optional format code) and `sceneLoader` initialization/error/recovery states. `Player=false` is accepted by the data reader as valid `.ubm` data but rejected at playable scene activation with an error state; empty background/audio paths, null/empty enemy lists, and empty text are accepted.

Important compatibility properties:

- Runtime `.ubm` files use the versioned data-only binary layout documented in [map-format.md](map-format.md); the reader has no runtime type activation and does not use `BinaryFormatter`.
- Original `.wiml` files remain preserved fixtures using legacy `BinaryFormatter` serialization; they name `Structures, Version=1.0.0.0` and global type `scene`, and are not loaded by the game runtime.
- Both legacy fixtures deserialize with the audited `Structures.dll` under Mono: `scenetest.wiml` has `Player=true`, `Enemy=false`, nine dialogue segments; `scenetest2.wiml` has `Player=true`, `Enemy=true`, a null enemy list, and one dialogue segment. Their `.ubm` migrations preserve the same scene values and empty synth path.
- `Structures` assembly/type/private-field layout remains coupled to legacy fixture compatibility; the new format decouples runtime maps from that layout and rejects unsupported versions and malformed data.

Only player, background, and text are materially consumed. `Scene.Enemy` has an empty branch, and the audio/FX/enemy-list values do not drive current gameplay; the explicit synth clip reference is preserved in the document for future audio work.

### OS and audio integration

`NEIO` is intentionally unusual (“No-Ethical Input and Output”) and is now a facade over `PlatformHostServices.Current`. The platform boundary uses interfaces so the OS-specific details are contained:

- `ISystemInfoProvider`: shared `UsagiEngine.Platform.HardwareInfoSystemInfoProvider` (`Hardware.Info` 110.0.0.1, both hosts/OSes) performs selective BIOS/CPU/computer-system/memory refreshes and maps records through Core `SystemInfoHardwareMapper`, which selects multi-device records deterministically and normalizes invalid/missing values. `Hardware.Info` still uses WMI internally on Windows and native OS sources elsewhere; application-owned WMI/`System.Management` query code was removed in P4.3. `SystemInfoLoader` bounds discovery with a timeout and returns a validated `SystemInfoSnapshot` plus fallback diagnostics; `IntroSystemInfoFormatter` keeps the legacy intro truncation/parsing in the presentation layer. `FallbackSystemInfoProvider` remains available for explicit fallback tests/hosts.
- `IKeyboardLedService`: Windows `WindowsKeyboardLedService` uses `user32.dll!keybd_event` and records/restores Num Lock/Caps Lock/Scroll Lock state when dialogue control ends, disables or is disposed; non-Windows uses `UnsupportedKeyboardLedService`.
- `IUserInfoProvider` / `IDesktopFileService`: user name and base desktop filenames are read through portable boundaries; `DesktopFileService` handles missing/inaccessible folders, Unicode names and fewer-files-than-requested without full paths.
- `IRetroAudioService`: `SharedRetroAudioService` (`UsagiEngine.Core`) validates/prepares note sequences through `RetroAudioContract` (legacy 32 Hz preserved), owns the three-channel `SharedAudioMixer`/`PcSpeakerSynth`/`FmClipScheduler` and pushes fixed 512-frame blocks into `IAudioOutput`. The host `MonoGameRetroAudioService`/`MonoGameAudioOutput` adapter uses a preallocated PCM16 buffer and `DynamicSoundEffectInstance.BufferNeeded` on both MonoGame hosts; volume/mute (master + FM channel), bounded one-slot pending replacement, stop/retrigger and screen-change/exit cancellation are owned there. Device-open/submit failures are contained as `IsSupported=false` + `LastError` silence instead of crashing. No `Console.Beep` or per-request threads remain. On modern `net10.0`, `UsagiEngine.Fm.Nuked` adapts the unmodified separate `NukedOPL3Sharp.dll` behind Core's `IFmSynth`/`FmPatch`; legacy `net48` uses the silent `StubFmSynth`, and host-aware `FeatureSupport` reports `synth_bgm` accordingly. The deterministic `USAGIFM 1` clip format, channels, bounded script commands and reference fixtures are specified in [audio-contract.md](audio-contract.md).

There are no HTTP clients, cloud services, databases, telemetry SDKs, or other network integrations in the repository. Application-owned WMI was replaced by Hardware.Info in roadmap 4.3; `Console.Beep` was replaced by the shared PC Speaker/MonoGame streaming pipeline in roadmap 4.4.

### Content and rendering

`Content.mgcb` builds four sprite fonts, three runtime sprites, and one battle background (9 runtime content assets) for DesktopGL/Reach, matching `4thof4th/content-manifest.txt`. `sceneLoader` loads content by asset names without extensions. Source-only assets are excluded from output and governed by `tools/verify-output.sh`.

The dormant GPL-licensed `Content/FX/VHS.fx` CRT shader was removed from the repository on 2026-12-29 by KI-17 owner decision; it was never a project content item, listed in `Content.mgcb`, or loaded by C# (historical Git commits retain it).

Procedural menu/dialog textures are created directly on the graphics device and are explicitly owned: `Menu` disposes its rectangle textures in `UnloadContent`/`Dispose`, and `Dialog` idempotently disposes its texture in `Dispose`; `sceneLoader` clears/disposes its active dialogue on cleanup. Assets loaded through `ContentManager` remain owned by that content manager rather than individual states.

## 5. Threading, lifetime, and state ownership

- Game update, drawing, map deserialization, and content loading execute synchronously on the game thread. System-information discovery runs on a background task with a bounded wait, returning fallback values on timeout/failure.
- Audio is pull-driven: the host's `BufferNeeded` callback pumps one fixed 512-frame block through the shared mixer into `DynamicSoundEffectInstance`; no background audio thread is created, rendering allocates nothing per block, at most one pending replacement request is retained, and `GameStateManager`/`Startup.UnloadContent` stop/shut down the service on screen changes and exit.
- `GameStateManager` and `Startup.exit` are static mutable state.
- The state manager holds screen instances until replacement; replacement pops them without calling `UnloadContent`.
- `SceneMapReader.ReadFile` owns its file stream with `using` and caps input size; failed map parses do not retain the stream or construct partial scene objects. `SceneMapLoader` maps expected filesystem/format exceptions to `SceneMapLoadResult` without swallowing unexpected exceptions. `sceneLoader` clears active scene references on failure/error and returns to `Menu` from the error dialogue (KI-05); screen lifecycle cleanup now runs transactionally through `GameStateManager` and disposable states (KI-08).
- No explicit asynchronous, networking, or parallel game simulation exists.

## 6. Build and execution summary

The intended build is a legacy Visual Studio/MSBuild + MonoGame 3.x DesktopGL workflow targeting .NET Framework 4.5 (exact original MonoGame version not recorded; the Stage 1 Windows VM uses 3.6.0.1625 — see [dependencies.md](dependencies.md)). Detailed prerequisites, commands attempted, and results are in [dependencies.md](dependencies.md).

On the Linux audit host:

- `dotnet build 4thof4th.sln --no-restore --nologo` **failed** because MonoGame content targets and .NET Framework 4.5 reference assemblies are absent.
- `xbuild 4thof4th.sln /nologo /verbosity:minimal` **compiled `Structures`** with an unused-field warning, then **failed** on the missing MonoGame content targets.
- No executable was produced for the main game, so gameplay/runtime findings are static unless explicitly described as map-deserialization checks.

On the Stage 1 Windows VM (2026-12-22):

- With VS Build Tools 2017, MonoGame SDK 3.6.0.1625, and the VC++ 2013/2012/2010 runtimes imported by the installed MonoGame 3.6 content-tool DLLs, all 10 content assets build into `4thof4th\Content\bin\DesktopGL\` (4 fonts, 4 sprites, 2 backgrounds).
- With manifest signing disabled (`SignManifests=false`, human-approved for the Stage 1 baseline; KI-02), both `Debug|Any CPU` and `Release|Any CPU` solution builds succeed with 0 errors and only `CS0169` warnings.
- Stage 1 outputs under `4thof4th\bin\DesktopGL\AnyCPU\<Configuration>\` included `4thof4th.exe`, `Structures.dll`, `MonoGame.Framework.dll`, all 10 `Content\*.xnb` assets, `maps\scenetest.wiml`, and x86/x64 native libraries (plus unsigned legacy ClickOnce artifacts because `GenerateManifests` remained true at that time). See [dependencies.md](dependencies.md) and KI-01/KI-02.
- Stage 2 KI-03/KI-05 (Linux/Mono `xbuild`, 2026-12-23), platform boundary, KI-06 battle removal, KI-07 dialogue parser, KI-08 lifecycle, KI-09 intro phase machine, KI-10 geometry, KI-11/KI-12 player/projectile behavior, KI-18 utility gradients, KI-14 feature-support/audio contract, KI-15 content manifest, KI-03/KI-14 editor workflow and P3.5 release-candidate check (2026-12-28/29): clean Debug and Release builds succeed with 0 errors; runtime map output is `maps/scenetest.ubm` (the legacy `.wiml` is fixture-only and no longer copied from a clean build), content output is 9/9 runtime assets after excluding unused `ori_background_battle`, output allowlist verifies the expected legacy file set (now including `UsagiEngine.Platform.dll` and the Hardware.Info `net48` dependency graph); 150 automated tests pass on Linux after the P4.6 editor/runtime tests plus 5 modern `FmAdapterTests` and `EditorToolsSmoke` on both target frameworks, and no ClickOnce artifacts are produced after removal of the legacy metadata. KI-17 license/notice decisions, KI-02 version/archive policy and KI-16 GitHub Actions Linux CI are implemented (`Version.props`, `tools/package-release.sh`, `.github/workflows/ci.yml`) with unsigned Windows/Linux archives verified locally and in CI; P4-scoped interactive audio listening/playback and interactive ImGui/GPU/input native/OS runtime validation remain open (see [release-candidate.md](release-candidate.md) and [releasing.md](releasing.md)). Unsupported scene flags are documented in [feature-support.md](feature-support.md); packaging rules are in [content-manifest.md](content-manifest.md); audio rules are in [audio-contract.md](audio-contract.md); editor rules are in [editor-scope.md](editor-scope.md) and [editor-tools.md](editor-tools.md).
- The game has not yet been launched or played; the human gameplay smoke test remains pending.

## 7. Architectural risks and investigation priorities

1. Establish a reproducible legacy baseline before changing frameworks (**KI-01**, **KI-02**, **KI-15**).
2. ~~Protect or replace binary map deserialization before accepting external maps~~ — **KI-03** replaced runtime deserialization with the validated v1 `.ubm` reader (2026-12-23); do not expose an external map picker until 1.1/1.5 are addressed.
3. Safety/correctness foundations now include safe scene loading (**KI-05**), deterministic battle removal (**KI-06**), a bounds-safe dialogue parser (**KI-07**), transactional screen lifecycle cleanup (**KI-08**), a deterministic intro phase machine (**KI-09**), unified render/collision/viewport geometry (**KI-10**), time/edge-based player/projectile behavior (**KI-11**, **KI-12**), normalized utility gradients (**KI-18**), explicit feature-support diagnostics/inventory (**KI-14**), authoritative content/output rules (**KI-15**) and a host-independent editor workflow (**P3.4**); remaining P3 release-candidate and P4 work remains before extending gameplay.
4. DesktopGL cross-platform support (Windows/Linux/macOS) is the owner decision; portable paths and OS/audio fallbacks are implemented (**KI-04**, **KI-13**), with runtime smoke validation still pending. Application-owned WMI was replaced by Hardware.Info in P4.3; `Console.Beep` was replaced by the shared PC Speaker/MonoGame streaming pipeline in P4.4.
5. Add characterization tests around the existing behavior, then separate pure game logic from MonoGame/OS services (**KI-16**).
6. Keep explicit input/simulation-time ownership as new states/content are added; player/projectile timing is now time-based (KI-11/KI-12).

The prioritized sequence and validation gates are in [roadmap.md](roadmap.md).

## 8. P4 dual-runtime architecture (owner decisions 2026-12-29 — in progress)

Decided target architecture and constraints are recorded in full in [p4-migration-plan.md](p4-migration-plan.md). P4.2a/b/c, P4.3, P4.4 and P4.5 are implemented: `UsagiEngine.Core` (including PC Speaker mixer/audio service and IFmSynth/FmPatch/USAGIFM scheduler), `UsagiEngine.Platform` (Hardware.Info on `netstandard2.0;net48`), `UsagiEngine.Fm.Nuked` (`net10.0` adapter over separate `NukedOPL3Sharp.dll` modern only), and both `4thof4th` (`net48` + MonoGame 3.6, silent `StubFmSynth`) and `4thof4th.Modern` (`net10.0` + MonoGame 3.8.6.1) build with per-host output allowlists. Remaining P4 items (ImGui editor, coupling cleanup) are described below.

- **Shared Core:** `UsagiEngine.Core` (`netstandard2.0`, SDK-style) contains zero `MonoGame.Framework` references, zero Nuked/LGPL code and zero direct WMI/ImGui dependencies. It holds the map schema/IO and editor session, dialogue parser, collision geometry, intro/player/projectile/battle simulation, scene state rules, `FeatureSupport` rules (host-capability-aware), `USAGIFM 1` scheduling, system-info record mapping and host ports (`IAudioOutput`, `ISystemInfoProvider`, rendering/input ports). `FmPatch` is an engine-owned 4-operator patch DTO; `IFmSynth.Render` uses plain `float[]` buffers (no `Span<T>` dependency on `netstandard2.0`) and `WriteRegister` uses `int address` for future OPNA bank offsets (`>= 0x100`).
- **Shared platform adapter:** `UsagiEngine.Platform` (`netstandard2.0;net48`) pins `Hardware.Info` 110.0.0.1 and implements `ISystemInfoProvider` with selective refreshes and the existing timeout/fallback wrapper. Both host outputs package the matching per-target transitive graph (`net48` uses framework `System.Management`; modern `net10.0` carries `System.Management` 8.0.0 and supporting packages).
- **Two separate host executables:** modern `4thof4th.Modern` (`net10.0` + `MonoGame.Framework.DesktopGL` **3.8.6.1**) and time-boxed legacy parity/rollback `4thof4th` (`net48` + MonoGame **3.6.0.1625**, fallback `net472` if needed, never `4.5`). Each MonoGame version runs in its own process, with its own renderer, content pipeline output and explicit output-allowlist profile in `tools/verify-output.sh`. ImGui editor UI is planned to share `SceneEditorSession`, with separate ImGui MonoGame renderers compiled per host and shipped only in dev/tools builds.
- **Feature targets on hosts:** `Hardware.Info` 110.0.0.1 (MIT, `netstandard2.0`) replaces app-owned WMI behind `ISystemInfoProvider` on **both** hosts (implemented in P4.3); ImGui editor (4.6) targets **both** hosts in dev/tools builds; FM audio (4.5) uses `NukedOPL3Sharp` 1.3.1 only on modern `net10.0` and a **silent stub** (`StubFmSynth`) on legacy `net48` where `synth_bgm` stays explicitly diagnosed as unavailable. `IFmSynth` is kept OPNA-forward compatible for a future backend on both runtimes.
- **Licensing boundary:** Usagi's own code and commissioned project artwork are Apache-2.0 (`LICENSE`/`NOTICE` added 2026-12-29); third-party license texts are in `LICENSES/` and recorded in `THIRD_PARTY_NOTICES.md`. Historical font/asset decisions were recorded by the owner (KI-17), including retained KTEGAKI limitation for P1–P3 and removal of the GPL VHS shader. `NukedOPL3Sharp` (`LGPL-2.1-only`) is never source-compiled or statically merged into Usagi assemblies and never linked into Core; modern archives that include it ship it as an unmodified separate DLL with LGPL-2.1 text, notices, exact corresponding source and relink instructions.
- **Legacy retirement:** legacy `net48` + MonoGame 3.6 is retired once modern parity/smoke gates pass and the owner signs off (criteria in [p4-migration-plan.md](p4-migration-plan.md), section 8).
