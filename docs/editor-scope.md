# Structures Editor Scope and Document Workflow (P3.4 / KI-03, KI-14, KI-16)

**Status:** Host-independent editor document/session API implemented in `ClassLibrary1/SceneEditorDocument.cs` on 2026-12-29. The ImGui in-game overlay remains roadmap 4.6.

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

## 3. In-game host and preview design (for roadmap 4.6)

**Owner decision (2026-12-29 — PLANNED, NOT IMPLEMENTED):** the ImGui editor overlay is wanted on **both** hosts during the legacy time-box: modern `net10.0` + MonoGame 3.8.6.1 and legacy `net48` + MonoGame 3.6. Use one `ImGui.NET` version that supplies a `netstandard2.0` target (candidate `1.91.6.1`, pending native `cimgui` verification on Mono/`net48` and .NET 10) and a **single shared editor UI/panel codebase** over `SceneEditorSession`, with **separate MonoGame renderers/input adapters compiled per host** (no prebuilt renderer tied to only one MonoGame version). Normal player builds exclude the editor on both hosts; only dev/tools configurations ship `ImGui.NET`/`cimgui` files, governed by per-host output allowlists. Details in [p4-migration-plan.md](p4-migration-plan.md) (section 4.6).

- **First host:** an in-game development overlay. A standalone desktop host is optional and only considered after the shared document/session API and ImGui panels work in-game; it must reuse the same API, not reimplement persistence.
- **Mode/model:** explicit edit/preview mode toggle; editing cannot mutate a collection while gameplay updates it (pause or edit a cloned snapshot).
- **Asset picking:** content-root-relative browsing only, restricted to approved content roots and supported asset types; no arbitrary filesystem paths.
- **Preview:** background preview renders the selected content-root image; dialogue preview parses/types text read-only without executing `_us_*` command side effects; validation/error panel displays `Validate()` results and blocks save until resolved.
- **Reload:** transactional from disk via `Reload`; on failure the current document/preview remains and the error is shown.
- **Input isolation:** while ImGui owns keyboard/mouse, gameplay/global shortcuts do not receive input; normal release builds exclude file-writing editor controls.
- **Live gameplay inspection:** if added later, it is a separate read-only debug view, not part of `Structures` persistence.

## 4. Validation

`EditorSessionTests` adds 5 headless tests (124 total) with no MonoGame/ImGui linkage:

1. Typed enemy entries and all safe-schema fields round-trip through `SceneMapWriter`/`SceneMapReader`; null vs empty enemy list preserved; invalid entries rejected.
2. New/edit/undo/redo/dirty/redo-branch behavior and no-path save status.
3. Open repository map copy, edit, atomic save/backup (backup bytes equal original), reopen round-trip, preview snapshot and reload.
4. Invalid schema/asset validation blocks writing; wrong extension rejected; protected fixture destinations refused.
5. Read-only target refused without changing existing bytes; directory-as-file write failure returns explicit `WriteFailed`.
