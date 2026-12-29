# Third-Party Notices and Provenance (Prototype)

This file records the known provenance of assets in the prototype. It is an inventory, not legal advice. The project's own root license file and final legal clearance of historical font terms remain release-review items (KI-17). Per the 2026-12-29 owner decision recorded in [docs/p4-migration-plan.md](docs/p4-migration-plan.md), Usagi's own code is intended to be licensed under **Apache-2.0** (third-party components remain under their own licenses); adding the root `LICENSE` file and completing font/asset clearance are still pending work.

## Planned P4 dependencies (NOT currently shipped in P3 outputs)

The packages below are **not** in current build outputs and must only appear in `THIRD_PARTY_NOTICES.md` shipping bundles once actually packaged in a P4 archive:

- **`NukedOPL3Sharp` 1.3.1** (planned modern `net10.0` FM host only; copyright Stefan Hueg & nukeykt) — **`LGPL-2.1-only`**. Must ship as an unmodified, separately replaceable `NukedOPL3Sharp.dll` (never merged/embedded into Core or the executable and never source-compiled into `UsagiEngine.Core`). Any archive containing it must include full `LICENSES/LGPL-2.1.txt`, a prominent notice that it is used via dynamic linking and is not covered by Apache-2.0, exact corresponding source (`third_party/NukedOPL3Sharp-<commit>-source.zip` plus build instructions) and `RELINKING.md` instructions. No archive ships Nuked on the legacy `net48` host (which uses a silent stub).
- **`Hardware.Info` 110.0.0.1** (planned both hosts, `MIT`) and its transitive packages (`Hardware.Info.Core`, `System.Management` 8.0.0, `System.CodeDom`, `Microsoft.Win32.Registry`, `System.Diagnostics.PerformanceCounter`, `Microsoft.Extensions.Logging.Abstractions`, as resolved) — include MIT/upstream license texts for the exact versions distributed.
- **`ImGui.NET` 1.91.6.1** (candidate version to verify in P4.1 for both hosts, tools/dev configurations only), its native **`cimgui`** binaries and **Dear ImGui** — include the ImGui.NET and Dear ImGui/cimgui license notices in tools builds that package them.

## Runtime content

- **KAWAIITEGAKIMOJI / KTEGAKI font** (`4thof4th/Content/Fonts/KTEGAKI.ttf`, built as `Fonts/KTEGAKI` and `Fonts/KTEGAKI_SMALL`): attributed by historical notes to **Spicy-Sweet**, <http://font.spicy-sweet.com/>. Historical repository note marks it “Free”; the exact license text is not archived in this repository and must be confirmed before redistribution outside the prototype.
- **PERFECT DOS VGA 437 Win** (`4thof4th/Content/Fonts/DOS_font_win.ttf`, built as `Fonts/FontDOS`): by **Zeh Fernando**, <http://zehfernando.com/2015/revisiting-vga-fonts/>. Historical notes mark it “Free”; detailed provenance is in `4thof4th/doc (obsoleto e inutil)/fonts/dos437.txt` and `LICENSE.txt`.
- **Debug font** (`Fonts/debug`): built from the system **Arial** font. Arial itself is not redistributed in the output; building the content requires Arial to be installed.
- **Project art** (`Background/background_battle`, `Sprites/characters/player`, `Sprites/misc/dcircule`, `Sprites/misc/scircle`, `Sprites/misc/star`): part of the original `4thof4th` project/prototype assets.
- **MonoGame Framework and DesktopGL native libraries** (`MonoGame.Framework.dll`, `MonoGame.Framework.dll.config`, `SDL2`/`soft_oal`/`libSDL2`/`libopenal`): copied from the machine-wide MonoGame DesktopGL installation; confirm and include upstream license/notice files for the exact distributed versions before publishing a package.

## Source-only / excluded material

- `4thof4th/Content/FX/VHS.fx`: contains GPL notices and attributions; it is **not** compiled, loaded or packaged by default.
- `4thof4th/Content/Background/ori_background_battle.png`, `Sprites/misc/scircle_orig.png`, legacy `.wiml`/`.json` fixtures, `scenetest2.ubm`, duplicated font files, and `4thof4th/doc (obsoleto e inutil)/` are source-only repository material and are not part of the runtime output allowlist.
- `notesbeeper` and PCM/Synth placeholders are not shipped audio data and are scheduled/excluded as documented in `docs/feature-support.md`.
- `docs/audio/reference-notes.txt` and `docs/audio/reference.fmclip` are original project-authored contract fixtures (including original register/note data) cleared for inclusion with the prototype; no third-party audio samples are included.
