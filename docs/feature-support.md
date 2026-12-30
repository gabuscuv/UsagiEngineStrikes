# Feature-Support Inventory (P3.1 / KI-14)

**Status:** Implemented on 2026-12-29 for the headless validation gate. This inventory is authoritative for what the prototype exposes versus what is disabled, removed or scheduled.

## 1. Menu options

| Menu / option | Decision | Behaviour / evidence |
|---|---|---|
| Main → Nueva Partida | Implemented | Starts deterministic Intro, then scene loader; covered by intro/scene tests. |
| Main → Cargar Escena Demo | Implemented (renamed from “Cargar Mapa”) | Loads the fixed repository demo map `maps/scenetest.ubm`; it is explicitly a demo, not a map picker. |
| Main → Ajustes | Implemented | Opens settings submenu. |
| Main → Acerca de | Implemented | Displays static credits/about text. |
| Main → Salir | Implemented | Sets `Startup.exit` and exits game loop. |
| Settings → Debug Mode | Implemented | Toggles debug HUD/overlays and is passed to scene loading; tools builds show the debug fields in the ImGui Runtime Debug panel instead of the old SpriteBatch `sceneLoader` HUD, while normal builds retain the legacy HUD. |
| Settings → Pantalla Completa | Implemented | Toggles fullscreen with input lock (single action per press). |
| Settings → vSync | Implemented | Toggles `SynchronizeWithVerticalRetrace` and applies graphics changes. |
| Settings → Resolución | **Removed** | Had no action; removed from the settings menu/UI rather than pretending to work. Fixed 1280×720 initial buffer remains. |

## 2. Scene flags and fields

| Scene field | Decision | Runtime behaviour / diagnostic |
|---|---|---|
| `player` | Implemented / required | Creates Player; `false` enters explicit Error state (KI-05). |
| `bgpath` | Implemented | Loads content texture when non-empty; empty means no background. |
| `text` | Implemented | Semicolon dialogue segments and `_us_*` commands via `DialogueParser` (KI-07). |
| `FX` / `FX1` | Disabled / diagnostic | Accepted in safe format for compatibility, but VHS/FX is not implemented (the dormant GPL `VHS.fx` source was removed from the repository on 2026-12-29); `FeatureSupport` reports a diagnostic and the warning is shown in battle debug/UI. |
| `enemy` | Disabled / diagnostic | Accepted for compatibility; enemies are not implemented; diagnostic emitted. |
| `enemylist` | Disabled / diagnostic | Legacy `ArrayList` data is preserved for fixture compatibility but not executed; non-empty list emits diagnostic. |
| `beep_bgm`, `beep_path` | Disabled / no runtime loader | Flag emits diagnostic; path retained in safe schema. The shared PC Speaker engine is implemented (P4.4), and dialogue `_us_beep*`/intro sequences render through `IRetroAudioService`, but scene `beep_bgm` has no runtime sheet asset/loader. |
| `synth_bgm`, `synth_path` | Modern host: Implemented (P4.5); Legacy host: Disabled/stubbed | Modern host loads `Content/<synth_path>[.fmclip]` through `FmClipAssetLoader`, schedules/plays via Core + Nuked adapter, and appends a diagnostic for missing/invalid clips. Legacy `net48` reports the `StubFmSynth` silent/unavailable diagnostic and never claims playback. |
| `pcm_bgm` | Disabled / no runtime | Flag emits diagnostic; module sample playback is not implemented. |
| `notesbeeper` | Excluded placeholder | Unused class with no public contract; excluded from the editor/document model until audio data types exist. |

Supported scenes (`scenetest.ubm`) produce no diagnostics. The secondary fixture (`scenetest2.ubm`) is valid map data but declares `Enemy=true`, so loading it exposes an explicit unsupported-enemy diagnostic instead of silently pretending enemies exist.

**P4.5 implementation status (2026-12-29):** host-aware `FeatureSupport` now takes `HostFeatureCapabilities` from `NeoRetroAudioEngine.GetHostCapabilities()`/`IRetroAudioService`. On modern `net10.0`, `synth_bgm` is supported only when the separate Nuked adapter loaded successfully (`UsagiEngine.Fm.Nuked` + `NukedOPL3Sharp.dll`); missing/invalid clips append a visible runtime diagnostic and skip playback safely. On legacy `net48`, FM uses the silent `StubFmSynth` and `synth_bgm` emits the legacy-stub diagnostic. See [p4-migration-plan.md](p4-migration-plan.md) and [audio-contract.md](audio-contract.md).

## 3. Gameplay and engine placeholders

| Area | Decision | Notes |
|---|---|---|
| Game Over | Implemented | Draws `GAME OVER` plus `Z: Reintentar  X: Menu`; Z resets life to 4 and returns to Battle, X returns to Menu. |
| `Enemy.Update` | Disabled | Empty placeholder; enemy flag diagnostics cover it. |
| `NeoRetroAudioEngine.PCMengine` / `SynthEngine` | SynthEngine implemented modern (P4.5); PCM placeholder | `SynthEngine` now schedules `USAGIFM` clips through the Nuked-backed modern host and remains silent/diagnosed on legacy; PCM sample playback remains unimplemented and emits diagnostics. The `beeperengine` path uses the shared PC Speaker/MonoGame streaming pipeline (P4.4). |
| `Content/FX/VHS.fx` | Removed from repository (KI-17, 2026-12-29) | Dormant GPL shader deleted from the working tree; historical Git commits retain it. Never compiled/loaded/packaged. |
| `Sprites/misc/scircle_orig.png` | Source-only | Not referenced or built; retained as source history. |
| Dialogue script commands | Implemented | `_us_kbr_en`, `_us_kbr_dis`, `_us_get_user`, `_us_get_files`, `_us_beep`, `_us_beep2` covered by dialogue tests; beep sequences render via the shared PC Speaker mixer. Scene `synth_bgm` clips are loaded/scheduled separately on the modern FM path. |

## 4. Validation

- `FeatureSupportTests` adds 3 tests (113 total): diagnostics for all unsupported flags vs supported scenes, scene-loader repository diagnostics, and Game Over draw/Z restart/X menu recovery.
- `sceneLoader.FeatureDiagnostics` exposes the active diagnostics; invalid/unimplemented flags are never silently treated as functioning features.
