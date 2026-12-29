# Content and Output Manifest (P3.2 / KI-15)

**Status:** Implemented on 2026-12-29; updated in P4.5 with the `runtime-audio` synth clip. Authoritative machine-readable list: [`4thof4th/content-manifest.txt`](../4thof4th/content-manifest.txt).

## Classification

The manifest classifies every tracked file under `4thof4th/Content`, `4thof4th/maps` and `4thof4th/doc (obsoleto e inutil)` (`Content.mgcb` is build configuration, not a packaged asset):

| Category | Count | Examples | Pipeline/output |
|---|---:|---|---|
| `runtime-content` | 9 | fonts (`FontDOS`, `KTEGAKI`, `KTEGAKI_SMALL`, `debug`), battle background, player/emitter/projectile/star sprites | Must appear as `/build:` in `Content.mgcb`; built as `Content/<logical>.xnb` and packaged. |
| `runtime-audio` | 1 | `Content/audio/synth_clip.fmclip` | Copied as a text asset to `Content/audio/synth_clip.fmclip` and packaged; loaded by the P4.5 `synth_bgm` clip loader (modern host plays it, legacy diagnoses stub). |
| `runtime-map` | 1 | `maps/scenetest.ubm` | Copied to output and packaged as the fixed demo map. |
| `source-only` | 19 | `scenetest2.ubm`/legacy `.wiml`/`.json` fixtures, `scircle_orig.png`, `ori_background_battle.png`, font source/duplicate files, historical `doc` material | Retained in repository for provenance/tests; not built, copied or packaged. |

`ori_background_battle.png` was removed from `Content.mgcb`; historical doc entries were removed from project `Content` items, and the GPL `VHS.fx` shader was removed from the repository on 2026-12-29 by KI-17 owner decision (historical Git commits retain it). The runtime content build has **9** XNB assets instead of the earlier 10, plus the P4.5 `runtime-audio` clip. P4.2c adds a modern-host mirror under `4thof4th.Modern/Content` (same 9 runtime sources + `Content.mgcb`) rebuilt with MonoGame 3.8.6.1 into its own output; both mirrors include `audio/synth_clip.fmclip`, and both hosts output the same 9 logical `.xnb` names plus the clip.

## Authoritative checks

- `ContentManifestTests` parses the manifest and verifies:
  - every tracked asset file is classified exactly once and exists;
  - `Content.mgcb` contains exactly the 9 runtime `/build:` entries;
  - `runtime-audio` loads the validated `audio/synth_clip` USAGIFM clip;
  - only `maps/scenetest.ubm` is copied as a runtime map in `4thof4th.csproj`;
  - source-only assets are neither built nor packaged, and `Content/FX/VHS.fx` is absent;
  - every runtime content logical name loads through the headless content smoke path.
- `tools/verify-output.sh <output-dir>` is the release output allowlist: it requires core assemblies, all 9 built `.xnb` files, the runtime `Content/audio/synth_clip.fmclip` and demo map, allows only runtime assemblies/native libraries/content/audio/map (plus modern-only Nuked adapter/assembly), and rejects unexpected files (including secondary maps, fixtures, removed shader, ClickOnce artifacts). Legacy allowlist rejects Nuked outputs.

## Third-party provenance (KI-17)

Owner licensing decisions were recorded and applied on 2026-12-29: root [LICENSE](../LICENSE)/[NOTICE](../NOTICE) (Apache-2.0 for project code and commissioned project artwork), [`THIRD_PARTY_NOTICES.md`](../THIRD_PARTY_NOTICES.md), and [`LICENSES/`](../LICENSES) texts for MonoGame, SDL2 and OpenAL Soft. The GPL VHS shader was removed from the repository. KTEGAKI retention, Perfect DOS attribution, Arial as a build requirement and the OpenAL notice/source/relink handling are recorded in `THIRD_PARTY_NOTICES.md`; the KTEGAKI font-file redistribution limitation is an owner-accepted P1–P3 risk to revisit in P4. The allowlist does not claim legal clearance by itself.
