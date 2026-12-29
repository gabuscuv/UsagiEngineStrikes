# Relinking / Replacing NukedOPL3Sharp.dll (LGPL-2.1-only)

Modern `4thof4th` archives (`4thof4th-<version>-windows.zip`,
`4thof4th-<version>-linux.tar.gz`, and optional unverified macOS archive) ship
`NukedOPL3Sharp.dll` 1.3.1 as an **unmodified, separately replaceable assembly**
loaded dynamically by the Apache-2.0 `UsagiEngine.Fm.Nuked.dll` adapter.
`NukedOPL3Sharp` is Copyright Stefan Hueg & nukeykt and is licensed
**LGPL-2.1-only**; it is not covered by the project's Apache-2.0 license.

## Replacing or rebuilding the library

You may modify the library and replace `NukedOPL3Sharp.dll` with an
interface-compatible build, subject to LGPL-2.1 terms:

1. Extract the corresponding source archive:
   `third_party/NukedOPL3Sharp-c6171530c68403fa05ec659e155b8f382bb979d0-source.zip`.
2. Build the modified `NukedOPL3Sharp/NukedOPL3Sharp.csproj` for `net10.0`
   with .NET SDK 10 (see `third_party/NukedOPL3Sharp-1.3.1-BUILDING.md`).
3. Replace the `NukedOPL3Sharp.dll` file next to `UsagiEngine.Fm.Nuked.dll` and
   `4thof4th.dll` in the modern host output/archive with your build.
4. Keep `UsagiEngine.Fm.Nuked.dll` (the adapter) and the game's public assembly
   boundary intact; the adapter calls only the public `Opl3Chip` API
   (`Reset`, `WriteRegister`, `GenerateStream`) and does not embed or statically
   link NukedOPL3Sharp source.

On the time-boxed legacy `net48` host, FM synthesis uses the Apache-2.0 silent
`StubFmSynth`; legacy archives do **not** include `NukedOPL3Sharp.dll`, the
LGPL text/source package, or this relinking instruction file.
