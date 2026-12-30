# Structures Editor Tools Overlay (P4.6)

**Status (2026-12-29):** Implemented on both hosts as an explicit opt-in tools build.
Normal player builds and normal release archives exclude the tools assembly, `ImGui.NET.dll` and native `cimgui` through `tools/verify-output.sh` allowlists.

## Enabling and building

The overlay is compiled only when `UsagiTools=true` is supplied to the host build. Tools builds use separate `bin-tools/` output directories so they cannot be accidentally mixed into normal player publish/release outputs.

Modern host (`net10.0` + MonoGame 3.8.6.1, `UsagiEngine.MonoGame38` adapter):

```sh
dotnet build 4thof4th.Modern/4thof4th.Modern.csproj -c Debug -p:UsagiTools=true
bash tools/verify-output.sh 4thof4th.Modern/bin-tools/Debug/net10.0 modern-tools
```

Legacy host (`net48` + MonoGame 3.6, `UsagiEngine.MonoGame36` adapter):

```sh
dotnet build UsagiEngine.Tools/UsagiEngine.Tools.csproj -c Debug
dotnet build UsagiEngine.Platform/UsagiEngine.Platform.csproj -c Debug
xbuild 4thof4th.sln /nologo /verbosity:minimal /p:Configuration=Debug "/p:Platform=Any CPU" /p:UsagiTools=true
bash tools/verify-output.sh 4thof4th/bin-tools/DesktopGL/AnyCPU/Debug legacy-tools
```

The shared importer/panels live in `UsagiEngine.Tools` (`netstandard2.0`, `ImGui.NET 1.91.6.1`) over Core `SceneEditorSession`/`SceneDocument`. The host-specific renderers and input adapters are compiled separately against each MonoGame version from `UsagiEngine.MonoGame38/ImGuiHostAdapter.cs` and `UsagiEngine.MonoGame36/ImGuiHostAdapter.cs`; no prebuilt third-party MonoGame renderer package is used.

Release packaging produces tools archives in addition to normal archives:

- `4thof4th-<version>-tools-<os>.zip|tar.gz` (modern host tools)
- `4thof4th-<version>-legacy-tools-<os>.zip|tar.gz` (legacy host tools)

Tools archives include the pinned ImGui.NET/Dear ImGui/cimgui MIT license texts and this document. Normal archives do not contain any ImGui, cimgui or `UsagiEngine.Tools` files.

## Using the in-game overlay

Press **F10** to open or close the overlay. While the overlay is open, gameplay simulation updates are paused and gameplay/global shortcuts (including Escape/exit and fullscreen chords) are blocked; a dirty close requires confirmation in the ImGui modal. Closing the modal or the overlay resumes normal gameplay.

The overlay provides:

- Edit/Preview mode switch. Preview creates a cloned snapshot through `SceneEditorController`; editing is disabled while preview is active and the live document is never mutated by preview.
- New, Open, Save, Save As, Reload, Undo and Redo guarded by the existing `SceneEditorSession` validation, dirty-state, atomic `.ubm` save + `.bak`, protected-fixture refusal, read-only and write-failed handling.
- Explicit fields for every safe-schema property: `player`, background path, `FX`, `enemy`, nullable `enemylist` typed entries (add/remove/null), `beep_bgm`/`beep_path`, `synth_bgm`/`synth_path`, `pcm_bgm` and multiline `text`.
- Content-root-relative asset picker for background/beep/synth paths (`.xnb`, `.png`, `.spritefont` and `.fmclip` logical names under the runtime Content root; traversal paths are rejected).
- Validation error panel that blocks Save/Save As while errors exist, plus status/backup feedback.
- Read-only preview of the cloned document, a content-root background texture preview when the host can load the compiled asset, and a side-effect-free dialogue preview that displays `_us_*` commands as `[command (not executed)]`.
- Transactional Reload: a failed reload keeps the current in-memory document and shows the error.
- **Runtime Debug (Tools)** panel showing the current screen, active map path, `sceneLoader` debug state, player life/X/Y, viewport size, game status, emitter/enemy-bullet/player-bullet counts, per-emitter bullet counts and feature diagnostics. In tools builds this replaces the old SpriteBatch `sceneLoader` debug fields (Life, X, Y, Width, Height, Gamestate and emitter counts); normal builds retain the legacy SpriteBatch HUD.
- Runtime overrides while paused: toggle `sceneLoader` debug mode (persisted for subsequent map loads), override player life/X/Y (Y clamps to the floor; airborne values resume gravity on update), and override the active status among **Battle**, **Talking** (requires an existing dialogue) and **GameOver**. Unsupported statuses or missing scenes report an error without mutating state.
- **Load map into game**: map path field, selectable list of available `maps/*.ubm` files plus the editor document path, and a `Load map in game` action. The host validates the `.ubm` with `SceneMapLoader.LoadFile` before `GameStateManager.ChangeScreen`; a failed load keeps the current screen intact, while success replaces the game screen with a fresh `sceneLoader` carrying the current debug flag.

## Resource and input ownership

- The host adapter owns the ImGui context, font atlas texture, preview textures (loaded through a separate `ContentManager`), effect/rasterizer resources and input event subscription.
- `imgui.ini` and ImGui log file output are disabled (`IniFilename`/`LogFilename` set to null) so the overlay does not write configuration files beside the executable or in the working directory.
- While the overlay is open, the host sets `Game.IsMouseVisible = true` so MonoGame's normally hidden OS cursor is visible over ImGui; closing or disposing the overlay restores the previous mouse-visibility value.
- Every frame saves and restores viewport, scissor rectangle, rasterizer state, blend state, depth-stencil state and sampler slot 0 after drawing the overlay over the scene.
- `GraphicsDevice.DeviceReset` disposes and rebuilds renderer resources, reloads the font texture and invalidates preview texture caches.
- Disposal is idempotent and unsubscribes input events, unregisters preview textures, disposes the preview content manager, font/effect/state resources and destroys the ImGui context during shutdown.

## Known limits

- Headless Linux CI verifies build/allowlist/package wiring, controller/runtime-override/map-replacement behavior and ImGui native context/frame construction (including a fake runtime host panel) on both target frameworks. Interactive window/GPU rendering, mouse/keyboard capture, runtime map hot-swapping during live gameplay, resize/fullscreen/high-DPI behavior and cleanup smoke on Windows/macOS/Linux still require a human interactive run; they are not claimed as verified here.
- The default ImGui font atlas is used for panel glyphs. Document text is stored as UTF-8 and preserves Unicode/multiline data through the validated schema, but glyphs outside the default atlas range may not render in the overlay without adding a project font.
- Background preview requires the selected logical path to resolve as a compiled texture in the runtime Content root; source-only PNGs are not loaded at runtime.
- A standalone desktop tools host remains optional/post-MVP; the in-game overlay shares the same controller, document model and UI panels that a later host would reuse.
- Legacy tools builds copy a tools-only `4thof4th.exe.config` with `System.Runtime.CompilerServices.Unsafe 6.0.0` and `System.Numerics.Vectors 4.1.4.0` binding redirects for Windows .NET Framework/`ImGui.NET` compatibility with the `Hardware.Info` dependency graph. Mono/Linux smoke and modern .NET 10 smoke pass, but Windows interactive tools runtime remains unverified.
