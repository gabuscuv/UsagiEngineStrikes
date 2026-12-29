# Map Format, Versioning and Migration (v1)

**Status:** implemented for KI-03 (Stage 2, 2026-12-23)  
**Scope:** definitive runtime map format and deliberate migration of the two repository fixtures. This document was defined before enabling any external map picker; no picker exists in this stage.

## 1. Format decision

The runtime map format is a **custom, versioned, data-only binary layout** (`.ubm`, magic `USAGIMAP`), read by `Structures.SceneMapReader` and written by `Structures.SceneMapWriter`.

Protocol Buffers was considered but not selected for v1: it would add a package/tool dependency to the legacy .NET Framework 4.5 / MonoGame 3.6 build for a small fixed schema, while the project already has a tight dependency-free build and no package management. The custom layout provides explicit field ordering, hard size/count limits, strict validation and no runtime type activation without adding libraries. JSON remains **fixture and migration data only**, never the runtime map format.

`BinaryFormatter` is not used on any supported runtime map-loading path. The both original `.wiml` files and Stage 1 JSON exports are retained as immutable migration/compatibility fixtures.

**Historical note:** the legacy `.wiml` extension was an acronym for **"Where Is My Life"**. It is kept on the preserved fixture files only; the runtime `.ubm` extension is unrelated to that legacy naming.

## 2. Binary layout (version 1)

All multi-byte integers are unsigned little-endian. Header size is 14 bytes.

| Offset | Size | Field |
|---:|---:|---|
| 0 | 8 | ASCII magic `USAGIMAP` |
| 8 | 2 | Format version (`1`) |
| 10 | 4 | Payload length in bytes |
| 14 | payload length | Body fields below, in order |

Body fields (fixed order, no unknown-field skipping in v1):

1. `player` — boolean byte (`0` or `1`)
2. `bgpath` — UTF8 string
3. `FX` — boolean byte (`0` or `1`)
4. `enemy` — boolean byte (`0` or `1`)
5. `enemylist.present` — boolean byte (`0` or `1`); if `1`, followed by:
   - `enemylist.count` — uint32
   - `enemylist.item` — UTF8 string repeated `count` times
6. `beep_bgm` — boolean byte
7. `beep_path` — UTF8 string
8. `synth_bgm` — boolean byte
9. `synth_path` — UTF8 string (explicit synth-clip reference; never overloads `beep_path`)
10. `pcm_bgm` — boolean byte
11. `text` — UTF8 string

**UTF8 string encoding:** uint32 byte length followed by exactly that many bytes of strict UTF-8 (no BOM required, no replacement fallback). **Boolean encoding:** only `0` and `1` are valid.

### Limits and validation

| Constant | Value |
|---|---:|
| `MaxFileBytes` | 1,048,576 (1 MiB, including header) |
| `MaxPayloadBytes` | `MaxFileBytes - 14` |
| `MaxPathUtf8Bytes` | 260 |
| `MaxTextUtf8Bytes` | 65,536 |
| `MaxCollectionItems` | 256 |
| `MaxCollectionItemUtf8Bytes` | 256 |

Reader rules (`SceneMapReader`):

- Input is capped while reading (stream or byte array) at `MaxFileBytes`; the declared payload length is capped at `MaxPayloadBytes`.
- Header magic, supported version, declared length and actual length must match exactly; trailing bytes and truncation are rejected.
- Every field is parsed and validated into locals **before** constructing `scene`/`SceneMapDocument`; no runtime type activation, reflection or `BinaryFormatter` is used.
- **Paths:** relative content paths only; no leading `/` or `\`, no control characters, no `:`, no empty segments, no `.` or `..` traversal segments. Both `/` and `\` are recognized as segment separators for validation (the original string is preserved). `bgpath` may be empty (no background). Non-empty audio paths are validated even when their flag is disabled.
- **Audio references:** `beep_bgm`, `synth_bgm`, and `pcm_bgm` flags are preserved. `beep_bgm=true` requires non-empty valid `beep_path`; `synth_bgm=true` requires non-empty valid `synth_path`; otherwise empty paths are valid. v1 has no separate PCM clip path (matching the legacy scene); the explicit synth reference is `synth_path`, migrated as empty for legacy maps that had no synth clip.
- **Text:** required field (may be empty), strict UTF-8, at most 64 KiB, no NUL characters; Unicode, newlines, `;` and `_` are preserved for the existing dialogue parser.
- **Collections:** `enemylist` preserves null versus empty; at most 256 entries; v1 entries are strings only, each at most 256 UTF-8 bytes with no NUL. Arbitrary legacy object graphs are rejected rather than activated.

The writer applies the same validation before encoding, writes deterministic bytes and rejects non-representable data. Errors are reported as `SceneMapFormatException` with `SceneMapErrorCode` (`InvalidMagic`, `UnsupportedVersion`, `Truncated`, `TrailingData`, `OversizedInput`, `InvalidBoolean`, `InvalidPath`, `InvalidText`, `InvalidCollection`, `InvalidAudioReference`).

### Legacy scene DTO compatibility

`ClassLibrary1/scene.cs` keeps its existing ten private fields, constructor and properties unchanged so the original characterization tests and legacy fixture comparisons remain valid. The new runtime document `SceneMapDocument` wraps that `scene` plus the explicit `SynthClipPath` property. New runtime loading uses `SceneMapReader`; `scene`/`.wiml` compatibility remains fixture/tool-only.

## 3. Versioning and compatibility policy

- **Current format version:** `1`. Only version `1` is accepted by `SceneMapReader`.
- **Unsupported versions:** any other version is rejected with `SceneMapErrorCode.UnsupportedVersion`; there is no silent fallback or downgrade.
- **Future fields:** introduce a new format version (and update this document, reader, writer, migration tool and tests together). V1 has no unknown-field skipping; a future reader must explicitly switch on supported versions. Do not overload existing fields (for example never use `beep_path` for synth clips).
- **Existing maps:** the two repository maps remain available as `.wiml` originals and `.json` Stage 1 exports; their v1 `.ubm` migrations are verified against the originals. Future format changes should keep explicit versioned migration paths rather than rewriting originals.
- **External picker gate:** do not add an arbitrary map picker until validation/error-state work (roadmap 1.1/1.5) and this versioning policy are accepted together.

## 4. Migration instructions (deliberate, trusted fixtures only)

The migration tool is `tools/MigrateMaps/MigrateMaps.csproj`. It reads the Stage 1 JSON exports (`4thof4th/maps/scenetest.json`, `scenetest2.json`) through a strict local JSON parser and writes `scenetest.ubm` / `scenetest2.ubm` through `SceneMapWriter`. It does **not** use `BinaryFormatter` and never overwrites the original `.wiml` or `.json` files. The legacy Stage 1 `tools/WimlToJson` exporter remains only as a historical fixture/migration helper, not a runtime path.

From the repository root with Mono:

```sh
xbuild tools/MigrateMaps/MigrateMaps.csproj /nologo /verbosity:minimal
mono tools/MigrateMaps/bin/Debug/MigrateMaps.exe
```

Expected outputs:

```text
4thof4th/maps/scenetest.json -> 4thof4th/maps/scenetest.ubm
4thof4th/maps/scenetest2.json -> 4thof4th/maps/scenetest2.ubm
```

Runtime map entry points now use `GamePaths.MapPath("scenetest.ubm")`, which resolves via `Path.Combine("maps", "scenetest.ubm")`; `scenetest.ubm` is the copied runtime map. `scenetest2.ubm` is kept as a migrated repository fixture (the legacy packaging drift for the second map remains KI-15).

## 5. Dependency status and limitations

- **Roadmap 0.2 (tests):** the existing 29 characterization tests remain green; 12 binary-format tests cover valid loading, round-trip consistency, header/version handling, malformed/truncated/trailing/oversized input, invalid paths/text/audio references, collections and migration equivalence. KI-05 adds 17 scene-loading/recovery tests (58 total).
- **Roadmap 1.1 (safe scene loading/error states):** implemented after the initial KI-03 milestone in KI-05 (`SceneMapLoadResult`, explicit `Loading`/`Error` states, error-dialogue return-to-menu recovery). The v1 `.ubm` format itself is unchanged; see [scene-loading.md](scene-loading.md).
- **Roadmap 1.5 (path/OS policy):** implemented on 2026-12-28 after the 2026-12-26 cross-platform decision: map entry points use portable `GamePaths.MapPath`/`Path.Combine` and OS/audio boundaries have safe fallbacks (KI-04/KI-13). This format's local lexical path validation is unchanged; the OS runtime smoke matrix remains unverified.
- **Runtime verification limitation:** 148 tests (+5 modern FM adapter tests + `EditorToolsSmoke` on both target frameworks) and Linux/Mono normal/tools Debug/Release builds pass (Windows 124-test baseline previously passed; macOS unverified), with Linux/Windows interactive smoke recorded in [release-candidate.md](release-candidate.md). Editor document/session round-trips and the opt-in P4.6 ImGui overlay are covered headlessly/build-wise; interactive GPU/input validation remains manual.
