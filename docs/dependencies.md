# Dependencies, Integrations, and Workflows

**Audit revision:** `5b08a95` (`0.1.0-alpha`)  
**Audit date:** 2026-12-21
**Stage 2 update (2026-12-28/29):** owner decisions from 2026-12-26 set cross-platform DesktopGL (Windows/Linux/macOS) with safe OS/audio fallbacks, dropped legacy ClickOnce/signing, and allowed prototype binary distribution with required third-party notices. The platform boundary, portable map paths, notices/version policy, scripted unsigned archives and Linux GitHub Actions CI (KI-16) are implemented; Windows/macOS runtime smoke is not automated and macOS stays explicitly unverified.

This document records what the repository declares and what was actually verified. It does not recommend an automatic upgrade; a working legacy baseline should be captured before selecting replacement versions.

## 1. Platform and build dependencies

| Dependency | Declared version/configuration | Evidence | Purpose and compatibility notes |
|---|---|---|---|
| .NET Framework | **4.5** | `4thof4th/4thof4th.csproj:16`; `ClassLibrary1/Structures.csproj:12` | Both projects use .NET Framework 4.5 reference assemblies. This is an out-of-support target on modern systems and cannot be built by the installed .NET 8 SDK without separate reference assemblies. |
| MonoGame | **3.x**, **DesktopGL**; exact original version not recorded (Stage 1 baseline uses **3.6.0.1625**) | `4thof4th.csproj:3,15,94-96,178`; `Content/Content.mgcb:6` | Framework assembly, common props, and content-builder targets are loaded from a machine-wide MonoGame installation, not NuGet. The `v3.0` path is installer layout, not version evidence. The content targets import is mandatory. |
| Visual Studio/MSBuild | Solution saved by **Visual Studio 15** (2017); main project `ToolsVersion=4.0`, library `15.0` | `4thof4th.sln:2-5`; both `.csproj` files | The safest historical baseline is Visual Studio 2017 with the required targeting pack and MonoGame 3.x integration (Stage 1 VM: MonoGame SDK 3.6.0.1625). The solution's minimum VS version is not sufficient evidence that VS2010 can compile this source; the library uses C# 6 expression-bodied properties. |
| C# compiler | C# 6-compatible compiler required | `ClassLibrary1/scene.cs:29-38` | Expression-bodied property accessors require a newer compiler than the original .NET 4.5 era might suggest. |
| `Structures` project | `AssemblyVersion` pinned `1.0.0.0`; FileVersion/InformationalVersion from `Version.props` | `ClassLibrary1/Structures.csproj`; `Version.props`; [releasing.md](releasing.md) | Project reference for map DTOs. AssemblyVersion remains pinned for preserved legacy `.wiml` `BinaryFormatter` fixtures; runtime `.ubm` maps are data-only and do not depend on it. |
| MonoGame Content Pipeline | DesktopGL, Reach, uncompressed | `4thof4th/Content/Content.mgcb:4-9` | Builds source images/fonts into runtime content. Its output/intermediate paths use `$(Platform)`. |
| Native SDL2 and OpenAL | Copied from the machine-wide MonoGame 3.x installation; x86/x64 Windows and Linux plus macOS dylibs | `4thof4th.csproj:107-149` | Runtime native dependencies. AnyCPU managed output still needs the correct native library architecture and loader configuration. |
| ClickOnce/signing and release packaging | ClickOnce/signing removed 2026-12-28; version/archive policy implemented 2026-12-29 | Owner decision 2026-12-26; [releasing.md](releasing.md); `Version.props`; `tools/package-release.sh` | The 2017 ClickOnce/manifest-signing setup was a packaging mistake; archives are unsigned per-OS packages with required notices. Version identity (`Version.props` SemVer + `v<version>` tags), archive script and Linux GitHub Actions CI workflow are defined. |
| System font | Arial | `4thof4th/Content/Fonts/debug.spritefont:14` | The content builder must be able to resolve Arial. This can vary by OS/font installation. |

### MonoGame version evidence

- **What the repository proves:** the project uses the machine-wide MonoGame 3.x install layout `...\MonoGame\v3.0\...` (`4thof4th.csproj:3,95,107-149,178`). It contains no MonoGame binaries, packages, or version records. The `v3.0` folder segment is installer layout, not proof of the MonoGame 3.0 release: the installed MonoGame SDK 3.6.0.1625 uses these same `v3.0` paths (`C:\Program Files (x86)\MonoGame\v3.0\` and `C:\Program Files (x86)\MSBuild\MonoGame\v3.0\`).
- **What the dates suggest:** the source is from 2017 (`AssemblyInfo.cs` copyright 2017; [architecture.md](architecture.md) records the original repository's last commit as 2017-06-09). The installed 3.6.0.1625 binaries are dated 2017-03-01. MonoGame's published history lists 3.5.1 (2016-03-16) and 3.6 (2017-03-16) as releases (https://monogame.net/about/). This makes MonoGame 3.6.0.1625 a plausible 2017-era install, but the exact version originally installed on the developer machine is **not confirmed**.
- **Not supported by evidence:** no repository file mentions MonoGame 3.5.1 or a 3.5.1 development build. Treat that as an unverified possibility, not a recorded dependency.
- **Verified compatibility fact:** the main C# source compiles with 0 errors (6 `CS0169` warnings) against the installed MonoGame 3.6.0.1625 `MonoGame.Framework.dll`; full content/runtime compatibility remains unverified.
- **Working conclusion:** describe the project as **MonoGame 3.x DesktopGL** and baseline on the installed 3.6.0.1625 unless historical evidence for another version is found. Earlier statements that called the project "MonoGame 3.0" were an inference from the `v3.0` install path.

### Visual C++ Redistributable requirements

- **Game runtime: not required by the project's managed code or shipped DesktopGL native libraries (static evidence).** PE import inspection of the shipped `x86`/`x64` `SDL2.dll` and `soft_oal.dll` under `C:\Program Files (x86)\MonoGame\v3.0\Assemblies\DesktopGL\` shows imports only from system libraries (`msvcrt.dll`, `KERNEL32.dll`, `USER32.dll`, etc.); none import versioned VC++ redistributable DLLs (`MSVCR100/110/120`, `VCOMP120`, etc.). The runtime prerequisite for the game is .NET Framework 4.5 plus those native libraries. Actual runtime execution has not yet been tested.
- **Build tooling: the installed MonoGame 3.6.0.1625 content tools require older VC++ runtimes.** This is a dependency of the machine-wide MonoGame tool binaries, not of the `4thof4th` project itself:
  - `MSBuild\MonoGame\v3.0\Tools\freetype6.dll` (x64) imports `MSVCR110.dll` (VC++ 2012 x64 runtime). It is used by `FontDescriptionProcessor`. Before VC++ 2012 was installed, font items failed with `DllNotFoundException` for `freetype6.dll`; after installing VC++ 2010 and 2012 (with VC++ 2013 already present), all four font assets built.
  - `MSBuild\MonoGame\v3.0\Tools\FreeImage.dll` (x64) imports `VCOMP120.DLL` (VC++ 2013 OpenMP x64 runtime). Installing the VC++ 2013 Redistributable (x64/x86 `12.0.30501`) provided `vcomp120.dll` and removed the texture-import failures; this was confirmed independently before VC++ 2012/2010 were installed.
  - `Tools\nvtt.dll` imports `MSVCP100.dll` and `MSVCR100.dll` (VC++ 2010 x64). VC++ 2010 x64 is now installed and the content build succeeds, but because VC++ 2010 and 2012 were installed together, whether this project's build specifically invokes `nvtt.dll` was not isolated; it is not claimed as a confirmed project requirement.
  - `Tools\Assimp64.dll` imports `MSVCP110.dll` and `MSVCR110.dll` (VC++ 2012 x64). It is present in the toolset; current `Content.mgcb` builds no models, so it is not known to be exercised.
- **Conclusion:** VC++ 2013 (confirmed via `FreeImage.dll`) and VC++ 2012 x64 (confirmed via `freetype6.dll`) satisfy real build-time dependencies of the installed MonoGame 3.6 content tools; neither is a dependency of the game project or its runtime. VC++ 2010 x64 is imported by other tool DLLs (`nvtt.dll`, `Assimp64.dll`) and is installed on the VM, but its necessity for this project's content set is not separately confirmed. These findings apply to the installed MonoGame 3.6.0.1625 SDK; a different MonoGame 3.x installation was not tested.

There is **no** `packages.config`, SDK-style `PackageReference`, `global.json`, lock file, `Directory.Build.*`, or documented tool bootstrap. Consequently, a clean checkout alone does not describe or acquire the full toolchain.

## 2. Managed library/API dependencies

### Main executable

| API/dependency | Usage | Evidence | Notes |
|---|---|---|---|
| `Microsoft.Xna.Framework` | Game loop, timing, vectors, rectangles, gamepad/keyboard | Throughout the main project | MonoGame implementation of XNA-style APIs. |
| `Microsoft.Xna.Framework.Graphics` | Device, sprite batch, textures, fonts | `Startup`, states, characters, utilities | Requires a graphics device and suitable OpenGL/native runtime. |
| `Microsoft.Xna.Framework.Content` | Asset loading | State classes and map loader | Runtime working directory must contain built `Content`. |
| `Microsoft.Xna.Framework.Audio` | `AudioEngine`, `SoundBank`, `WaveBank` fields | `5_OtherEngines/NeoRetroAudioEngine.cs` | Fields remain unused; PCM/synth methods are placeholders. Beeper requests delegate to the single `IRetroAudioService` boundary. |
| `Hardware.Info` 110.0.0.1 | Cross-platform system-information provider | `UsagiEngine.Platform/UsagiEngine.Platform.csproj`; `UsagiEngine.Platform/HardwareInfoSystemInfoProvider.cs`; `UsagiEngine.Core/SystemInfoHardwareMapper.cs` | P4.3 replaced application-owned WMI/`ManagementObjectSearcher` code with Hardware.Info behind `ISystemInfoProvider` on both hosts. Only BIOS/CPU/computer-system/memory refreshes run (never a full refresh), multi-device/raw-value mapping is deterministic in Core, and `SystemInfoLoader` bounds discovery with its timeout/fallback policy. Hardware.Info still uses WMI internally on Windows and native OS sources on Linux/macOS. The legacy `net48` host resolves framework `System.Management` and copies no `System.Management.dll`; the modern `net10.0` host carries `System.Management` 8.0.0 transitively. |
| `System.Runtime.Serialization.Formatters.Binary` | Legacy `.wiml` fixture/migration only; removed from runtime loading in Stage 2 KI-03 | `1_Class/4_sceneLoader.cs` no longer imports it; legacy tests/tool retain fixture compatibility | Unsafe for untrusted data; runtime now uses the validated v1 `.ubm` `SceneMapReader`. See [map-format.md](map-format.md) and KI-03. |
| Win32 `user32.dll` | Keyboard lock-key events | `5_OtherEngines/WindowsKeyboardLedService.cs` | Contained Windows-only P/Invoke behind `IKeyboardLedService`; non-Windows gets a no-op service, and Windows restores original LED states on dialogue disable/completion/scene clear (KI-13). |
| `SharedRetroAudioService`, `PcSpeakerSynth`, `SharedAudioMixer` and MonoGame `DynamicSoundEffectInstance` | Software PC Speaker PCM/mixer + streaming host output | `UsagiEngine.Core/SharedAudioMixer.cs`; `4thof4th/5_OtherEngines/MonoGameAudioOutput.cs`, `MonoGameRetroAudioService.cs`, `NeoRetroAudioEngine.cs` | P4.4 replaced `Console.Beep` and per-request threads. Deterministic 44.1 kHz square-wave sequences (32 Hz preserved), rest support in the Core event API, bounded latest-wins retrigger, channel/master volume/mute, headroom/clamped stereo mixing, pull-driven 512-frame blocks with no per-block allocation/background thread, device-failure silence diagnostics, screen-change stop and exit shutdown. |
| `System.IO` | Map and desktop-file access | `6_Utils/GamePaths.cs`; `5_OtherEngines/HostServices.cs` (`DesktopFileService`); `sceneLoader.cs` | Runtime map paths use `Path.Combine("maps", fileName)` via `GamePaths.MapPath`; desktop discovery uses portable special-folder APIs and returns base file names with safe empty-folder fallbacks. |

### `Structures` library

The project references `System`, `System.Core`, `System.Xml.Linq`, `System.Data.DataSetExtensions`, `Microsoft.CSharp`, `System.Data`, `System.Net.Http`, and `System.Xml` (`Structures.csproj:33-42`). Most appear to be template defaults: current source only needs core system/collection types. No network call is made despite the `System.Net.Http` reference.

`scene` uses `[Serializable]`, `ArrayList`, strings, and Booleans. `notesbeeper` is an unused placeholder.

## 3. Content and third-party assets

| Asset/dependency | Source/use | Status |
|---|---|---|
| KTEGAKI font files | Menu fonts; files under `Content/Fonts` | Included in repository; copyright spicy-sweet, <https://font.spicy-sweet.com/>. Official terms allow free personal/commercial use but ask not to modify/distribute/sell the font file itself. Owner decision (2026-12-29): retain unchanged for P1–P3 historical fidelity (no standalone mirror); documented limitation to revisit in P4 or before external redistribution if required. |
| DOS/Perfect DOS VGA fonts | BIOS/dialog font content | Included in content/historical font folders; by Zeh Fernando, listed `100% Free` on DaFont with historical repository attribution notes. Owner decision (2026-12-29): rely on free listing + attribution in `THIRD_PARTY_NOTICES.md`. |
| Arial | Debug sprite font | Explicit build requirement: `Content/Fonts/debug.spritefont` loads installed Arial to build `debug.xnb`; Arial TTF is not in the repository/output. Owner decision (2026-12-29): keep as build requirement. |
| Player, circle, star, and background PNGs | Gameplay/menu rendering | Project artwork credited to Carlos Ruiz Santiago; owner confirms commissioned/paid rights to use and distribute under the project's Apache-2.0 license. `scircle_orig.png` is source-only/not built. |
| CRT/VHS shader | `Content/FX/VHS.fx` | **Removed from repository on 2026-12-29** by owner decision (KI-17); historical Git commits retain the GPL file. No shader is built, loaded or packaged. |
| `.ubm` maps | Runtime binary scene maps (v1) | Migrated `scenetest.ubm` is copied to output; `scenetest2.ubm` is a migrated repository fixture. Original `.wiml` and Stage 1 `.json` exports are preserved as fixtures/migration inputs. See [map-format.md](map-format.md). |

**KI-17 decisions/status (2026-12-29):** the root [LICENSE](../LICENSE) (Apache-2.0) and [NOTICE](../NOTICE) were added, along with [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md) and [LICENSES/](../LICENSES) texts for MonoGame 3.6 (MS-PL/MIT), SDL2 (zlib) and OpenAL Soft 1.17.1/1.17.2 (LGPL-2.0-or-later, with source/relink note). The GPL VHS shader was removed. The KTEGAKI retention decision is an accepted prototype limitation, not a claim of full legal clearance; no legal advice is provided here.

## 4. External integrations and trust boundaries

| Integration | Direction | Trigger | Data/effect | Principal risk |
|---|---|---|---|---|
| Local `.ubm` file | Local disk -> process | `sceneLoader.load` | Validated data-only v1 binary fields -> `SceneMapDocument` | Input size/version/path/text/audio/collection validation; no runtime type activation or `BinaryFormatter`. External picker still absent. |
| Hardware.Info (WMI on Windows; `/proc`, `/sys`, `/dev`, `sysctl`/`system_profiler` elsewhere) | OS -> process | New Game intro initialization | BIOS, CPU, core/clock, memory, manufacturer/model | Shared `UsagiEngine.Platform` adapter runs selective refreshes behind `ISystemInfoProvider`; Core mapper normalizes missing/invalid/multi-device data to the validated DTO; `SystemInfoLoader` applies a 1.5 s timeout plus deterministic fallback diagnostics. Linux `net10.0` and `net48`/Mono live discovery is smoke-tested; Windows WMI binding/macOS runtime remain unverified. |
| Win32 keyboard events | Process -> OS/user session (Windows only) | `_us_kbr_en_` dialogue command and timed updates | Toggles keyboard lock keys | Intentional game effect isolated behind `IKeyboardLedService`; non-Windows no-op; Windows records original states and restores on disable/completion/scene clear. |
| Environment/desktop files | OS/local disk -> process | `_us_get_user`, `_us_get_files` script commands | Username or base filenames inserted into dialogue | Explicit script-triggered capability behind `IUserInfoProvider`/`IDesktopFileService`; returns base names only, handles Unicode/empty/inaccessible folders without full paths. |
| Shared PC Speaker + system audio output | Process -> OS/audio device (all platforms) | Intro, `_us_beep*` commands | Deterministic PCM square-wave blocks through MonoGame streaming output | One `IRetroAudioService` boundary validates/prepares bounded note sequences, shares one three-channel mixer with future FM/PCM, uses fixed preallocated buffers and treats device failure as diagnosed silence. No `Console.Beep`, `Thread.Sleep` or per-request threads. |
| SDL2/OpenAL/OpenGL | Process <-> native OS drivers | Game startup/rendering/audio | Window, graphics, input, native audio support | Architecture and native loader compatibility; not runtime-tested in this audit. |

No remote service integration was found. “External” here primarily means the local OS, filesystem, native libraries, and graphics/audio devices.

## 5. Intended build and execution workflow

### Historical/intended workflow (not fully reproduced)

1. Install a C# 6-capable Visual Studio/MSBuild environment, historically Visual Studio 2017.
2. Install .NET Framework 4.5 targeting/reference assemblies.
3. Install MonoGame 3.x with DesktopGL assemblies and content-builder targets in the location expected by `MonoGameInstallDirectory`/`MSBuildExtensionsPath` (Stage 1 VM: MonoGame SDK 3.6.0.1625; see "MonoGame version evidence"). Ensure any VC++ runtimes imported by the installed MonoGame content-tool native DLLs are present (see "Visual C++ Redistributable requirements").
4. Ensure required fonts and native content-build dependencies are available.
5. Signing/packaging: ClickOnce and manifest signing have been removed per the 2026-12-26 owner decision; do not assume the original 2017 signing identity can be reproduced. Version identity, tag mapping and unsigned per-OS archive packaging are defined in [releasing.md](releasing.md) and implemented by `tools/package-release.sh` (KI-02 resolved).
6. Open `4thof4th.sln`, select `Debug` or `Release`, `Any CPU`, and build both projects.
7. Run the generated `4thof4th` executable from its output directory so relative `Content` and `maps` paths resolve. The configured output pattern is `4thof4th/bin/DesktopGL/AnyCPU/<Configuration>/` for the executable project.

The project defines `LINUX` in both main configurations and copies Linux/macOS native libraries. Stage 2 now selects DesktopGL on Windows, Linux and macOS by owner decision (2026-12-26), with portable map paths and OS/audio fallbacks implemented. That is a build-level support target; the executable smoke suite has not yet been run on all three OSes. P4.3 replaced application-owned WMI with Hardware.Info on all hosts, and P4.4 replaced `Console.Beep` with the shared PC Speaker/MonoGame streaming pipeline; only the Windows keyboard-LED adapter remains Windows-specific.

### Commands actually run on the audit host

Host toolchain:

- Gentoo Linux, x64.
- .NET SDK `8.0.108`; only .NET 8 runtimes installed.
- Mono `6.14.1`; `xbuild` available.
- No `msbuild` or `mgcb` command found.

#### .NET SDK attempt

```sh
dotnet build 4thof4th.sln --no-restore --nologo
```

**Result: failed before main-source compilation.**

- `MSB4019`: missing `MonoGame/v3.0/MonoGame.Content.Builder.targets` in `4thof4th.csproj`.
- `MSB3644`: missing `.NETFramework,Version=v4.5` reference assemblies for `Structures.csproj`.

#### Mono/xbuild attempt

```sh
xbuild 4thof4th.sln /nologo /verbosity:minimal
```

**Result: partial library build, solution failure.**

- `Structures` compiled, with `CS0169` for unused `notesbeeper.notes`.
- Main project failed to import `$(MSBuildExtensionsPath)\MonoGame\v3.0\MonoGame.Content.Builder.targets`.

These failures confirm missing prerequisites on this host. They do **not** establish that the original Visual Studio 2017 + MonoGame 3.x environment fails.

#### Windows Stage 1 VM attempt (2026-12-22)

Host toolchain:

- Windows 10 Enterprise LTSC 19044, x64.
- Visual Studio Build Tools 2017 15.9.87; MSBuild 15.9.30.58560; Roslyn `csc.exe` 2.10.0.0.
- .NET Framework 4.8.09037 runtime; .NET Framework 4.5 reference assemblies present.
- Installed MonoGame SDK **3.6.0.1625** (not 3.0), using the `v3.0` install paths.
- No `dotnet` SDK; Git 2.56.1.

Command:

```powershell
& "C:\Program Files (x86)\Microsoft Visual Studio\2017\BuildTools\MSBuild\15.0\Bin\MSBuild.exe" `
  "4thof4th.sln" /nologo /t:Build /p:Configuration=Debug /p:Platform="Any CPU" /verbosity:normal /m:1
```

**Result: failed in the MonoGame content build, then at manifest signing; after fixing both prerequisites, Debug and Release builds succeed.**

- `Structures` built (`ClassLibrary1\bin\Debug\Structures.dll`) with warning `CS0169` for `notesbeeper.notes`.
- `4thof4th` failed in `RunContentBuilder`: MGCB could not load `freetype6.dll` or `FreeImage.dll` (`DllNotFoundException`), ending in `MSB3073` (exit code `-532462766`). PE imports showed missing VC++ 2010/2012/2013 runtime DLLs; see "Visual C++ Redistributable requirements".
- After installing the Visual C++ 2013 Redistributable, texture imports no longer failed, but font items still failed because `freetype6.dll` could not load (`MSVCR110.dll`, VC++ 2012 x64, absent).
- After installing VC++ 2012 and 2010 as well, **all content built successfully**: MGCB produced all 10 assets under `4thof4th\Content\bin\DesktopGL\` (4 fonts, 4 sprites, 2 backgrounds).
- The build then reached `ResolveKeySource` and failed with warning `MSB3327` and error `MSB3323` ("Unable to find manifest signing certificate in the certificate store"). `4thof4th\4thof4th_TemporaryKey.pfx` is absent and no certificate matching the configured thumbprint is in `CurrentUser\My` or `LocalMachine\My`; this confirmed KI-02 blocked a normal build.
- With human approval, `<SignManifests>false</SignManifests>` was set in `4thof4th.csproj` (the only project change). **Debug and Release `Any CPU` solution builds now succeed**: Debug with 6 `CS0169` warnings and Release with 7 `CS0169` warnings (6 main project fields plus `notesbeeper.notes`), 0 errors.
- Outputs exist under `4thof4th\bin\DesktopGL\AnyCPU\Debug\` and `...\Release\`: `4thof4th.exe`, `4thof4th.pdb`, `Structures.dll/.pdb`, `MonoGame.Framework.dll(.config)`, all 10 `Content\**\*.xnb`, `maps\scenetest.wiml`, x86/x64 native libraries, and legacy ClickOnce artifacts (`4thof4th.application`, `4thof4th.exe.manifest`, `app.publish\`) because `GenerateManifests` remains true. `maps\scenetest2.wiml` is not copied (KI-15).
- The game has not yet been launched or played; runtime and gameplay validation await the human smoke test.

### Run verification

The game was not run during the Linux audit because no main executable/content output could be built there, and no graphical runtime test environment was configured. On the Stage 1 Windows VM, Debug and Release executables now exist, but they have not yet been launched or played; gameplay and runtime claims remain unverified until the human smoke test.

The two original map files were independently deserialized with the just-built `Structures.dll` under Mono during Stage 1. Stage 2 KI-03 now loads the migrated `.ubm` files through the validated data-only reader and keeps the `.wiml` originals as fixture inputs; this still does not validate a launched game run.

## 6. Testing and release workflows

### Current state

- No unit/integration test projects were found.
- No test framework packages or test commands are documented.
- No CI workflows, build scripts, release scripts, or reproducible environment definitions were found.
- No code coverage, static analysis, or formatting configuration was found.
- The only executable workflow is the interactive game itself.
- The historical audit tag was `0.1.0-alpha`; assembly versions were originally fixed at `1.0.0.0` and ClickOnce configuration was present. Stage 2 removed ClickOnce, defined the version/tag/archive policy in [releasing.md](releasing.md) (`Version.props`, `v<version>` tags, `tools/package-release.sh`), added a standalone test runner (see [testing.md](testing.md)) and added the Linux GitHub Actions CI workflow (`.github/workflows/ci.yml`). Windows/macOS runtime smoke is not automated (KI-16).

### Minimum validation workflow to establish

1. Clean-checkout legacy build on a pinned Windows environment.
2. Content build with all expected `.xnb` outputs and copied map/native files.
3. Smoke test: menu -> intro -> dialogue -> battle -> game over/restart -> exit.
4. Direct map-load smoke test and missing/corrupt-map tests.
5. Characterization tests for dialogue/script parsing, state transitions, collision bounds, projectile updates, and list removal.
6. Only after this baseline, evaluate framework/MonoGame upgrades on a branch with pinned versions and repeatable validation.

## 7. P4 integration direction and status

**P4.1 spike verification (2026-12-29, branch `Stage2-P4`; production status below):** see [p4-spikes.md](p4-spikes.md). Verified with .NET SDK 10.0.405/Mono 6.8 on Linux: MonoGame 3.8.6.1 `net10.0` build/reflection and 9-asset `.mgcb` rebuild; MonoGame 3.6.0.1625 `net48` SDK-style compile/reflection (NuGet lacks native SDL2/OpenAL; retain pinned SDK natives); Hardware.Info 110.0.0.1 live CPU/memory refresh on `net10.0` and `net48`/Mono (Windows WMI unverified); ImGui.NET 1.91.6.1 native context creation on both; NukedOPL3Sharp 1.3.1 PCM smoke on `net10.0` only. **P4.2 production status:** `UsagiEngine.Core` (`netstandard2.0`), legacy `net48` + MonoGame 3.6 host and modern `net10.0` + MonoGame 3.8.6.1 host all build in CI. **P4.3 production status:** `UsagiEngine.Platform` pins Hardware.Info 110.0.0.1 on both hosts, replaces application-owned WMI, and `tests/PlatformAdapterSmoke` passes live Linux discovery on both `net10.0` and `net48`/Mono. **P4.4/P4.5 production status:** shared PC Speaker/mixer and modern-only Nuked FM (legacy silent stub) are implemented and tested. **P4.6 production status:** `ImGui.NET` 1.91.6.1 is pinned in `UsagiEngine.Tools` (`netstandard2.0`) and compiled only into opt-in `UsagiTools=true` builds on both hosts via separate per-MonoGame-version adapters; `EditorToolsSmoke` passes on `net10.0` and `net48`/Mono, tools archives include ImGui.NET/Dear ImGui/cimgui MIT notices, and normal builds/archives reject ImGui/cimgui via allowlists. Real window/GPU/input/audio-device runtime and Windows/macOS OS smoke remain to be tested interactively.

**Framework selections (owner decision 2026-12-29; implemented in P4.2):** modern host targets **`net10.0`** with **`MonoGame.Framework.DesktopGL` 3.8.6.1** (package target `net8.0`, `MS-PL`, depends on `MonoGame.Library.OpenAL` 1.24.3.4, `MonoGame.Library.SDL` 2.32.10.2, `NVorbis` 0.10.4). Time-boxed legacy host targets **`net48`** (fallback `net472` only if P4.1 finds a 4.8-specific MonoGame 3.6 failure) with **`MonoGame.Framework.DesktopGL` 3.6.0.1625** (package target `net40`). Both share `UsagiEngine.Core` (`netstandard2.0`, no MonoGame reference). Full plan and verified package metadata in [p4-migration-plan.md](p4-migration-plan.md).

The following table records the P4 implementation tracks; Hardware.Info, NukedOPL3Sharp (modern only) and ImGui.NET (tools builds only) are installed, while Spice86 components were evaluated and not adopted and `ymfm` remains an optional future candidate. Versions remain pinned with spike evidence; even where a wrapper exposes a legacy target, native runtime and support-matrix validation still apply.

| Candidate | Planned role | Integration constraints to validate |
|---|---|---|
| [`Hardware.Info`](https://github.com/Jinjinov/Hardware.Info) | Replace application-owned `System.Management` queries behind `ISystemInfoProvider` | **Installed on both hosts in P4.3 (owner decision 2026-12-29): `110.0.0.1`, MIT, `netstandard2.0` package, multi-targeted via `UsagiEngine.Platform` `netstandard2.0;net48`**. Depends on `Hardware.Info.Core` 110.0.0.1 and `System.Management` 8.0.0 (framework assembly on `net48`, package DLL on modern `net10.0`) plus logging/registry/performance-counter packages. Selective BIOS/CPU/computer-system/memory refreshes only (never a full refresh; CPU sampling/perf-counter measurement disabled). It still uses WMI on Windows, with `/dev`, `/proc`, `/sys` on Linux and `sysctl`/`system_profiler` on macOS. License texts and resolved-graph notices are in `LICENSES/Hardware.Info-MIT.txt`, `LICENSES/Microsoft-MIT.txt` and `THIRD_PARTY_NOTICES.md`. |
| [`NukedOPL3Sharp`](https://github.com/codengine/NukedOPL3Sharp) | OPL3-like FM chip core behind Core `IFmSynth` on **modern `net10.0` host only** | **Installed in P4.5: `1.3.1`, `LGPL-2.1-only`, commit `c6171530c68403fa05ec659e155b8f382bb979d0`**, via Apache-2.0 `UsagiEngine.Fm.Nuked` (`net10.0`) composition adapter. `NukedOPL3Sharp.dll` ships unmodified as a separate dynamically loaded file in modern archives only, with `LICENSES/LGPL-2.1.txt`, exact corresponding source archive in `third_party/`, build instructions and `RELINKING.md`. Legacy `net48` does not reference/copy it and uses Core `StubFmSynth` (silent). `IFmSynth`/`FmPatch` stay OPNA-forward compatible in Core (`netstandard2.0`, no Nuked types). |
| [`Spice86`](https://github.com/OpenRakis/Spice86) PC Speaker/PIT components | Emulated PC Speaker square-wave synthesis for existing beep sheets | Evaluated as a candidate; P4.4 selected a dependency-free managed phase-accumulator square-wave renderer in Core instead of adopting Spice86 or a full DOS machine. |
| [`Spice86.Audio`](https://github.com/OpenRakis/Spice86.Audio) or MonoGame streaming audio | PCM queue/output, mixing, resampling, and silent fallback | Evaluated as a candidate; P4.4 selected a fixed preallocated shared mixer in Core and MonoGame `DynamicSoundEffectInstance` streaming output on both hosts (no `Spice86.Audio` dependency). |
| [`NukedOPL3Sharp`](https://github.com/codengine/NukedOPL3Sharp) | Selected FM chip core on **modern `net10.0` host only** (owner decision 2026-12-29; **installed P4.5**) | **Verified/installed `1.3.1`: `net10.0`, `net8.0`, `netstandard2.1`; `LGPL-2.1-only`** (copyright Stefan Hueg & nukeykt). Cannot run on `net48` (which uses a simple silent `StubFmSynth` fallback instead) and cannot be referenced by `netstandard2.0` `UsagiEngine.Core`. Exposes a register-driven chip, not a sequencer/mixer; Core `FmClipScheduler` supplies scheduling and `UsagiEngine.Fm.Nuked` adapts register writes/rendering behind `IFmSynth`. Shipped as an **unmodified, separate dynamically linked DLL** in modern archives with LGPL-2.1 text, notices, exact corresponding source, build instructions and relink instructions; legacy archives exclude it. |
| [`ImGui.NET`](https://github.com/ImGuiNET/ImGui.NET) plus per-host MonoGame renderers | Development-only in-game Structures editor on **both hosts** (owner decision 2026-12-29; **implemented P4.6**) and optional standalone tools host | **Installed in P4.6: `ImGui.NET` 1.91.6.1 (`netstandard2.0`, MIT) in `UsagiEngine.Tools`** for shared panels/controller over `SceneEditorSession`; **separate renderer/input adapters compiled per MonoGame version** (`UsagiEngine.MonoGame36` for 3.6 on `net48`, `UsagiEngine.MonoGame38` for 3.8.6.1 on `net10.0`). `UsagiTools=true` opt-in builds produce separate `bin-tools/` outputs; normal builds/archives exclude `UsagiEngine.Tools.dll`/`ImGui.NET.dll`/native `cimgui` via allowlists. Native `cimgui` and transitive `System.Buffers`/`System.Numerics.Vectors`/`System.Runtime.CompilerServices.Unsafe` are packaged only in tools outputs; MIT license texts are in `LICENSES/ImGui.NET-MIT.txt`, `LICENSES/Dear-ImGui-MIT.txt`, `LICENSES/cimgui-MIT.txt`. |
| [`ymfm`](https://github.com/aaronsgiles/ymfm) or a maintained C# YM2608 core | Optional future accurate OPNA track, not required for the initial OPL3-like feature | Common PC-9801 audio uses YM2608/OPNA rather than OPL3/YMF262. `ymfm` is C++ and would require a maintained binding/native packaging; do not add it to the initial managed-OPL3 scope. |

License review is a merge gate for the actual pinned package graph, including transitive and ported-source notices—not just each repository's top-level badge. In particular, review `Hardware.Info`'s MIT terms, `NukedOPL3Sharp`'s LGPL-2.1 core terms, the mixed upstream notices in Spice86/Spice86.Audio, and the Dear ImGui/cimgui/ImGui.NET plus any copied renderer/font notices before redistribution.

See [roadmap.md](roadmap.md) for ordering and exit criteria.
