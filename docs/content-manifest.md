# Content and Output Manifest (P3.2 / KI-15)

**Status:** Implemented on 2026-12-29. Authoritative machine-readable list: [`4thof4th/content-manifest.txt`](../4thof4th/content-manifest.txt).

## Classification

The manifest classifies every tracked file under `4thof4th/Content`, `4thof4th/maps` and `4thof4th/doc (obsoleto e inutil)` (`Content.mgcb` is build configuration, not a packaged asset):

| Category | Count | Examples | Pipeline/output |
|---|---:|---|---|
| `runtime-content` | 9 | fonts (`FontDOS`, `KTEGAKI`, `KTEGAKI_SMALL`, `debug`), battle background, player/emitter/projectile/star sprites | Must appear as `/build:` in `Content.mgcb`; built as `Content/<logical>.xnb` and packaged. |
| `runtime-map` | 1 | `maps/scenetest.ubm` | Copied to output and packaged as the fixed demo map. |
| `source-only` | 19 | `scenetest2.ubm`/legacy `.wiml`/`.json` fixtures, `scircle_orig.png`, `ori_background_battle.png`, font source/duplicate files, historical `doc` material | Retained in repository for provenance/tests; not built, copied or packaged. |
| `experimental` | 1 | `Content/FX/VHS.fx` | GPL shader; not compiled/loaded and not a project content item until implemented and license-cleared. |

`ori_background_battle.png` was removed from `Content.mgcb`; `VHS.fx` and historical doc entries were removed from project `Content` items. The runtime content build has **9** assets instead of the earlier 10.

## Authoritative checks

- `ContentManifestTests` parses the manifest and verifies:
  - every tracked asset file is classified exactly once and exists;
  - `Content.mgcb` contains exactly the 9 runtime `/build:` entries;
  - only `maps/scenetest.ubm` is copied as a runtime map in `4thof4th.csproj`;
  - source-only/experimental assets are neither built nor packaged;
  - every runtime content logical name loads through the headless content smoke path.
- `tools/verify-output.sh <output-dir>` is the release output allowlist: it requires core assemblies, all 9 built `.xnb` files and the demo map, allows only runtime assemblies/native libraries/content/map, and rejects unexpected files (including secondary maps, fixtures, VHS, ClickOnce artifacts).

## Third-party provenance recheck (KI-17)

Known provenance/notices are recorded in [`THIRD_PARTY_NOTICES.md`](../THIRD_PARTY_NOTICES.md). The VHS shader is excluded; runtime fonts/backgrounds remain under historical attribution notes whose full legal clearance and the project's own root license are still release-review items (KI-17). The allowlist does not claim legal clearance by itself.
