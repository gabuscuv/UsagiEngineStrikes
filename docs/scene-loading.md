# Safe Scene Loading (Roadmap 1.1 / KI-05)

**Status:** implemented (Stage 2, 2026-12-23, branch `stage2-ki05-safe-scene-loading`)  
**Scope:** KI-05 only — explicit scene-loading result, safe initialization/update states, and error-dialogue return-to-menu recovery. KI-03's `.ubm` format is unchanged.

## 1. Loading result contract

`sceneLoader.load(string map)` no longer returns `bool`. It returns `Structures.SceneMapLoadResult` from `SceneMapLoader.LoadFile`:

| Property | Behaviour |
|---|---|
| `Status` | `Success`, `MissingMap`, `UnreadableMap`, `InvalidMap`, `UnsupportedMapVersion`, or `InvalidPath` |
| `Succeeded` | `true` only when `Status == Success` and `Document != null` |
| `Document` | Valid `SceneMapDocument` on success; always `null` on failure |
| `ErrorMessage` | Non-empty diagnostic message on failure; `null` on success |
| `FormatErrorCode` | Underlying `SceneMapErrorCode` for format failures; `null` for filesystem/path failures |

`sceneLoader.load` stores the document only on success and clears `Scene` on failure. The latest result is also kept on `sceneLoader.LastLoadResult` (internal) so the presentation layer can inspect the status/diagnostic; the error dialogue displays a short category-specific message and keeps the promised `pulsa Z para volver` text.

### Failure categories and handling

| Result status | Triggers | Runtime handling |
|---|---|---|
| `MissingMap` | `FileNotFoundException`, `DirectoryNotFoundException` | Error state dialogue |
| `UnreadableMap` | `UnauthorizedAccessException`, `SecurityException`, `IOException` (including opening a directory as a file) | Error state dialogue |
| `InvalidMap` | Any `SceneMapFormatException` except unsupported version (bad magic, truncation, trailing data, invalid boolean/path/text/audio/collection, oversize) | Error state dialogue; `FormatErrorCode` preserved |
| `UnsupportedMapVersion` | `SceneMapFormatException` with `UnsupportedVersion` | Error state dialogue; `FormatErrorCode` preserved |
| `InvalidPath` | null/empty/whitespace path, `PathTooLongException`, `NotSupportedException`, `ArgumentException` | Error state dialogue |

`SceneMapLoader` catches only expected filesystem/format exceptions. Unexpected exceptions (for example programming errors such as `InvalidOperationException` from content loading) are not swallowed and propagate to the caller.

Map streams are disposed by `SceneMapReader.ReadFile` via `using`; tests verify failed files can be deleted/reopened immediately.

## 2. Scene initialization and states

`sceneLoader` uses explicit states: `Loading`, `Talking`, `Battle`, `GameOver`, `Error`.

1. **`Initialize`** sets `Loading`, creates the bullet list, and clears all active scene references.
2. **`LoadContent`** clears previous active scene state, loads the two fonts, then calls `load(map)`.
   - Map failure: enters `Error` state with an error `Dialog`; no scene, player, background, or bullets remain active.
   - Success but `Player=false`: enters `Error` state with an error dialogue. `Player=false` is valid `.ubm` data, but a playable scene requires a player; partial/no-player gameplay is not activated.
   - `Player=true`: creates the player, optional dialogue when `Text != null`, two emitters, and optional background when `Bgpath != ""`. A `ContentLoadException` (for example missing background content) clears partial state and enters `Error`.
   - Successful initialization enters `Talking` when a dialogue exists, otherwise `Battle`.
3. **`Update`** returns immediately while `Loading`; it never advances gameplay before initialization succeeds.
4. In `Battle`, `Talking`, and `GameOver`, player-dependent accesses are guarded by explicit state/invariant checks:
   - null dialogue in `Talking` transitions safely to `Battle` rather than dereferencing it;
   - null player in `Battle`/`GameOver` enters `Error` rather than dereferencing it;
   - the final life check only runs when a player exists.
5. `Draw` handles `Loading` and `Error` explicitly; `Error` draws the dialogue only when the dialogue/font is available. Existing valid-map drawing paths remain intact.

A v1 `.ubm` always carries a text field; empty `bgpath`, empty audio paths when disabled, null/empty `enemylist`, and empty text are valid and covered by tests. `Text=null` and null dialogue state are protected in `Update` even though the v1 reader does not construct null text.

## 3. Error dialogue recovery

- Loading failures enter `Error` with a dialogue containing the reason category and the existing `Ha ocurrido un error ... pulsa Z para volver` wording.
- While in `Error`, `Update` returns to the menu when the dialogue completes (`Dialog.Update` existing Z/Enter behaviour). Before the menu transition, active scene references are cleared.
- Recovery calls `GameStateManager.Instance.ChangeScreen(new Menu(graphicsDevice, graphics))`; `GameStateManager` initializes and loads the menu.
- Repeated failures construct fresh error states and return to a valid menu each time; a subsequent valid map initializes normally with no stale state. Both behaviours are tested.

## 4. Tests added

17 new tests (total 58; the original 41 remain green):

- **`SceneMapLoadingTests` (7):** both repository maps; missing file/directory; unreadable directory path; malformed magic, truncated file, semantic invalid path/text/audio/boolean (`InvalidPath`, `InvalidText`, `InvalidAudioReference`, `InvalidBoolean`); unsupported version; null/empty/whitespace path; valid map with empty optional values. Temp fixtures use isolated temp directories and verify failed files can be deleted.
- **`SceneLoaderTests` (10):** valid repository maps initialize with player/dialogue/background/emitters; explicit load results do not expose failed scenes; empty optional values initialize and transition safely; `Loading` update is safe; missing map error state and return to menu; repeated failures then valid map; missing background content error state/recovery; unexpected `InvalidOperationException` propagates; `Player=false` rejected safely with recovery; null dialogue state during `Update` does not crash.

Headless tests link the actual `sceneLoader`, `GameState`, `GameStateManager`, `Dialog`, `Player`, `Character`, `BulletEmisor` and projectile sources with the existing test-only MonoGame shim and deterministic OS/audio doubles. A test-only `_4thof4th.Class.Menu` stub records that the recovery transition constructs/initializes/loads a menu screen; the production `Menu` content/rendering is unchanged and not exercised by headless tests.

## 5. Validation and limitations

- **Tests:** 58 passed at the KI-05 gate (now 146 including later platform-boundary/P4.3 Hardware.Info mapping/P4.4 PC Speaker/P4.5 FM scheduler/loader tests, KI-06 battle-update, KI-07 dialogue-parser, KI-08 lifecycle + code-review cleanup regression, KI-09 intro, KI-10 geometry, KI-11/KI-12 player/projectile, KI-18 gradient, KI-14 feature-support/audio-contract, KI-15 content-manifest and P3.4 editor-session tests), 0 failed on Linux Mono 6.8; plus 5 modern Nuked adapter tests.
- **Builds:** `Debug|Any CPU` and `Release|Any CPU` succeed with 0 errors and existing warnings only; content pipeline produces 10/10 `.xnb` assets; output includes `maps/scenetest.ubm`.
- **Not verified:** the executable has not been launched; actual error-dialogue rendering/keyboard recovery with the production Menu, Windows/macOS runtime compatibility, and real MonoGame content-failure paths remain human/runtime validation items.
- **Platform path policy (updated 2026-12-28):** the 2026-12-26 owner decision selected cross-platform DesktopGL; runtime map entry points now use `GamePaths.MapPath`/`Path.Combine` and OS/audio boundaries were added (KI-04/KI-13). Battle updates (KI-06), dialogue parsing (KI-07) and screen lifecycle cleanup (KI-08) have since been addressed; see [testing.md](testing.md) and [dialogue.md](dialogue.md). The error-dialogue loading/result logic remains unchanged; KI-15 and modernization remain out of scope.
- **KI-07 boundary:** `Dialog` was subsequently rebuilt around the bounds-safe `DialogueParser` (KI-07, 2026-12-28); error dialogue completion still uses the same dialogue completion contract (Z advances completed segments, Enter skips immediately), now with explicit segment/position state and supplied-keyboard input.
