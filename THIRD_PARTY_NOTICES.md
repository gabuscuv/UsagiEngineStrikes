# Third-Party Notices and Provenance (Prototype)

This file records the known provenance of assets in the prototype. It is an inventory, not legal advice. The project's own root license and final legal clearance of historical font terms remain release-review items (KI-17).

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
