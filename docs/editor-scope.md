# Structures Editor Scope and Document Workflow (P3.4 / KI-03, KI-14, KI-16)

**Status:** Host-independent editor document/session API implemented in `ClassLibrary1/SceneEditorDocument.cs` on 2026-12-29; P4.6 shared ImGui panels and per-host tools overlay implemented 2026-12-29 (see [editor-tools.md](editor-tools.md)).

## 1. Editor scope

The first editor edits the safe `Structures` document model only, never live `Player`, `Enemy`, or projectile objects.

| Safe-schema property | Editor representation | Notes |
|---|---|---|
| `player` | `bool Player` | Playable runtime requires true; schema accepts bool. |
| `bgpath` | `string BackgroundPath` | Content-root-relative logical asset path; empty allowed. |
| `FX` | `bool Fx` | Editable field; runtime diagnostic until implemented. |
| `enemy` | `bool EnemyFlag` | Editable field; runtime diagnostic until implemented. |
| `enemylist` | `List<SceneEnemyEntry> Enemies` (nullable; null vs empty preserved) | Typed validated entries replace untyped `ArrayList` in the editor model; converted at safe-schema boundary. |
| `beep_bgm`, `beep_path` | `BeepBgm`, `BeepPath` | Audio contract path; PC Speaker engine exists (P4.4), but scene `beep_bgm` has no runtime loader yet. |
| `synth_bgm`, `synth_path` | `SynthBgm`, `SynthClipPath` | Explicit synth clip reference; P4.5 modern host loads/plays `.fmclip` (legacy host diagnoses silent stub). |
| `pcm_bgm` | `PcmBgm` | Flag only; no runtime implementation yet. |
| `text` | `string Text` | Multiline dialogue/script text; command side effects are not executed in preview. |

`note`/FM clip *content* editors are not in the first editor until the 3.3 contract types are wired into asset editing; `notesbeeper` remains excluded because it is unused and has no public document contract. The dormant `Content/FX/VHS.fx` shader was removed from the repository on 2026-12-29 (KI-17), so no VHS asset remains for the picker.

## 2. Host-independent document/session API

Namespace `Structures` (no MonoGame/ImGui dependency):

- `SceneEnemyEntry(string name)` validates the v1 collection item rules (UTF-8/length/NUL) and exposes `Name`.
- `SceneDocument` exposes every field above, `FromSceneMapDocument`, `ToSceneMapDocument`, deep `Clone`, `ContentEquals`, `AddEnemy`, `RemoveEnemyAt`.
- `SceneEditorSession.New([contentRoot])`, `Open(path[, contentRoot])` returning `SceneEditorOpenResult` (`Succeeded`, `Status`, `ErrorMessage`, `Session`).
- `Edit(Action<SceneDocument>)` snapshots before/after, supports `Undo()`/`Redo()` (`CanUndo`/`CanRedo`), and tracks `IsDirty` against the last saved/opened snapshot.
- `Validate()` returns schema errors from `SceneMapWriter` plus content-root asset errors for missing background/beep/synth assets.
- `Save()`/`SaveAs(path)` return `SceneEditorSaveResult` with explicit statuses: `Success`, `ValidationFailed`, `NoPath`, `ProtectedFixture`, `ReadOnly`, `WriteFailed`.
- `CreatePreviewSnapshot()` returns a cloned document for safe previewing; `Reload(out error)` reopens from disk and resets history; failed reload leaves the current document intact.
- Saves are **atomic**: validated bytes are written to a temporary file in the destination directory, existing targets are replaced atomically with the previous file preserved as `<target>.bak`, and temporary files are cleaned up. Only safe `.ubm` output through `SceneMapWriter` is allowed; `BinaryFormatter` is never used.
- Original repository fixture names (`scenetest*.ubm/.wiml/.json`) are protected from overwrite; read-only targets return `ReadOnly`; I/O/path failures return `WriteFailed` without claiming success.

## 3. In-game host and preview design (implemented in P4.6)

**Owner decision (2026-12-29 — IMPLEMENTED IN P4.6):** the ImGui editor overlay runs on **both** hosts during the legacy time-box only in explicit tools builds (`UsagiTools=true`): modern `net10.0` + MonoGame 3.8.6.1 and legacy `net48` + MonoGame 3.6. `UsagiEngine.Tools` pins `ImGui.NET 1.91.6.1` (`netstandard2.0`) and provides **one shared editor UI/panel codebase** over Core `SceneEditorController`/`SceneEditorSession`, with **separate MonoGame renderers/input adapters compiled per host** (`UsagiEngine.MonoGame38` and `UsagiEngine.MonoGame36`, no prebuilt renderer tied to one MonoGame version). `SceneEditorController` adds preview-mode read-only guarding, content-root asset listing, dialogue-preview formatting and transactional reload wrappers over `SceneEditorSession` without MonoGame/ImGui. Normal player builds exclude the editor on both hosts and normal archives ship no `ImGui.NET`/`cimgui`/`UsagiEngine.Tools`; only `bin-tools`/`*-tools-*` outputs ship them, governed by per-host output allowlists. Details in [editor-tools.md](editor-tools.md), [p4-migration-plan.md](p4-migration-plan.md) section 4.6 and the implementation notes below.

- **First host:** an in-game development overlay. A standalone desktop host is optional and only considered after the shared document/session API and ImGui panels work in-game; it must reuse the same API, not reimplement persistence.
- **Mode/model:** explicit edit/preview mode toggle; editing cannot mutate a collection while gameplay updates it (pause or edit a cloned snapshot).
- **Asset picking:** content-root-relative browsing only, restricted to approved content roots and supported asset types; no arbitrary filesystem paths.
- **Preview:** background preview renders the selected content-root image; dialogue preview parses/types text read-only without executing `_us_*` command side effects; validation/error panel displays `Validate()` results and blocks save until resolved.
- **Reload:** transactional from disk via `Reload`; on failure the current document/preview remains and the error is shown.
- **Input isolation:** while ImGui owns keyboard/mouse, gameplay/global shortcuts do not receive input; normal release builds exclude file-writing editor controls.
- **Runtime debug panel:** implemented as the separate ImGui `Runtime Debug (Tools)` panel over `ISceneRuntimeHost`/`sceneLoader` hooks (read-only diagnostics plus explicit debug/player/status overrides and validated map loading in tools builds only); it is not part of `Structures` persistence. Normal builds retain the legacy SpriteBatch debug HUD.

## 4. Validation

`EditorSessionTests` retains 5 host-independent document/session tests and adds 1 controller/preview/reload test; `EditorToolingTests` adds 1 project/allowlist/notice wiring test; `EditorRuntimeDebugTests` adds 2 sceneLoader runtime-debug/map-replacement tests (150 headless tests total). These run without MonoGame/ImGui linkage:

1. Typed enemy entries and all safe-schema fields round-trip through `SceneMapWriter`/`SceneMapReader`; null vs empty enemy list preserved; invalid entries rejected.
2. New/edit/undo/redo/dirty/redo-branch behavior and no-path save status.
3. Open repository map copy, edit, atomic save/backup (backup bytes equal original), reopen round-trip, preview snapshot and reload.
4. Invalid schema/asset validation blocks writing; wrong extension rejected; protected fixture destinations refused.
5. Read-only target refused without changing existing bytes; directory-as-file write failure returns explicit `WriteFailed`.
6. `SceneEditorController` preview mode is read-only over a cloned snapshot, lists only safe content-root assets, formats dialogue commands as side-effect-free `(not executed)` text, blocks validated saves, and preserves the current document on failed transactional reload.

`tests/EditorToolsSmoke` additionally exercises the real shared `EditorOverlayUi` with a fake runtime debug host against `ImGui.NET 1.91.6.1` native contexts on both `net10.0` and `net48`/Mono (font atlas, draw data, dirty-close modal, dialogue preview) and verifies `imgui.ini` is not written. Per-host renderer/input/package wiring is verified by tools builds, allowlist checks and `tools/package-release.sh`; interactive GPU/input/window behavior remains an unverified manual gate.
