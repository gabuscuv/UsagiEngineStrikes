# Dependencies, Integrations, and Workflows

**Audit revision:** `5b08a95` (`0.1.0-alpha`)  
**Audit date:** 2026-12-21

This document records what the repository declares and what was actually verified. It does not recommend an automatic upgrade; a working legacy baseline should be captured before selecting replacement versions.

## 1. Platform and build dependencies

| Dependency | Declared version/configuration | Evidence | Purpose and compatibility notes |
|---|---|---|---|
| .NET Framework | **4.5** | `4thof4th/4thof4th.csproj:16`; `ClassLibrary1/Structures.csproj:12` | Both projects use .NET Framework 4.5 reference assemblies. This is an out-of-support target on modern systems and cannot be built by the installed .NET 8 SDK without separate reference assemblies. |
| MonoGame | **3.0**, **DesktopGL** | `4thof4th.csproj:3,15,94-96,178`; `Content/Content.mgcb:6` | Framework assembly, common props, and content-builder targets are loaded from a machine-wide MonoGame installation, not NuGet. The content targets import is mandatory. |
| Visual Studio/MSBuild | Solution saved by **Visual Studio 15** (2017); main project `ToolsVersion=4.0`, library `15.0` | `4thof4th.sln:2-5`; both `.csproj` files | The safest historical baseline is Visual Studio 2017 with the required targeting pack and MonoGame 3.0 integration. The solution’s minimum VS version is not sufficient evidence that VS2010 can compile this source; the library uses C# 6 expression-bodied properties. |
| C# compiler | C# 6-compatible compiler required | `ClassLibrary1/scene.cs:29-38` | Expression-bodied property accessors require a newer compiler than the original .NET 4.5 era might suggest. |
| `Structures` project | Assembly version `1.0.0.0` | `4thof4th.csproj:164-168`; `ClassLibrary1/Properties/AssemblyInfo.cs:35-36` | Project reference for map DTOs. Existing binary maps name this assembly and version. |
| MonoGame Content Pipeline | DesktopGL, Reach, uncompressed | `4thof4th/Content/Content.mgcb:4-9` | Builds source images/fonts into runtime content. Its output/intermediate paths use `$(Platform)`. |
| Native SDL2 and OpenAL | Copied from MonoGame 3.0 installation; x86/x64 Windows and Linux plus macOS dylibs | `4thof4th.csproj:107-149` | Runtime native dependencies. AnyCPU managed output still needs the correct native library architecture and loader configuration. |
| ClickOnce/signing tools | Manifest generation and signing enabled | `4thof4th.csproj:18-32,58-70` | Legacy deployment/signing configuration. The named temporary PFX is absent; see KI-02. |
| System font | Arial | `4thof4th/Content/Fonts/debug.spritefont:14` | The content builder must be able to resolve Arial. This can vary by OS/font installation. |

There is **no** `packages.config`, SDK-style `PackageReference`, `global.json`, lock file, `Directory.Build.*`, or documented tool bootstrap. Consequently, a clean checkout alone does not describe or acquire the full toolchain.

## 2. Managed library/API dependencies

### Main executable

| API/dependency | Usage | Evidence | Notes |
|---|---|---|---|
| `Microsoft.Xna.Framework` | Game loop, timing, vectors, rectangles, gamepad/keyboard | Throughout the main project | MonoGame implementation of XNA-style APIs. |
| `Microsoft.Xna.Framework.Graphics` | Device, sprite batch, textures, fonts | `Startup`, states, characters, utilities | Requires a graphics device and suitable OpenGL/native runtime. |
| `Microsoft.Xna.Framework.Content` | Asset loading | State classes and map loader | Runtime working directory must contain built `Content`. |
| `Microsoft.Xna.Framework.Audio` | `AudioEngine`, `SoundBank`, `WaveBank` fields | `5_OtherEngines/NeoRetroAudioEngine.cs:1,8-10` | Fields are currently unused; PCM/synth methods are empty. Actual audio calls use `Console.Beep`. |
| `System.Management` | WMI queries | `4thof4th.csproj:98`; `NEIO.cs:41-65` | Windows Management Instrumentation is Windows-specific even though the game selects DesktopGL and defines `LINUX`. |
| `System.Runtime.Serialization.Formatters.Binary` | `.wiml` map deserialization | `1_Class/4_sceneLoader.cs:6,40-42` | Unsafe for untrusted data and a major modern-.NET migration blocker. See KI-03. |
| Win32 `user32.dll` | Keyboard lock-key events | `NEIO.cs:12-27` | Native Windows-only P/Invoke. |
| `System.Threading.Thread` and `Console.Beep` | Retro beep playback | `NeoRetroAudioEngine.cs:11-15,24-33` | Platform/device behavior differs; invalid frequencies and worker-thread exceptions are not handled. |
| `System.IO` | Map and desktop-file access | `sceneLoader.cs`; `NEIO.cs` | Map paths use Windows separators; desktop discovery uses legacy Windows version/environment assumptions. |

### `Structures` library

The project references `System`, `System.Core`, `System.Xml.Linq`, `System.Data.DataSetExtensions`, `Microsoft.CSharp`, `System.Data`, `System.Net.Http`, and `System.Xml` (`Structures.csproj:33-42`). Most appear to be template defaults: current source only needs core system/collection types. No network call is made despite the `System.Net.Http` reference.

`scene` uses `[Serializable]`, `ArrayList`, strings, and Booleans. `notesbeeper` is an unused placeholder.

## 3. Content and third-party assets

| Asset/dependency | Source/use | Status |
|---|---|---|
| KTEGAKI font files | Menu fonts; files under `Content/Fonts` | Included in repository; license URL noted in historical `doc (obsoleto e inutil)/LICENSE.txt`. |
| DOS/Perfect DOS VGA fonts | BIOS/dialog font content | Included in content/historical font folders; historical notes identify Zeh Fernando. Exact redistribution terms need review. |
| Arial | Debug sprite font | Referenced by installed font name, not included as a redistributable font file. |
| Player, circle, star, and background PNGs | Gameplay/menu rendering | Included and mostly listed in `Content.mgcb`. `scircle_orig.png` is present but not built/referenced. |
| CRT/VHS shader | `Content/FX/VHS.fx` | Dormant: not in `Content.mgcb` and not loaded by C#. Headers contain GPL notices and attribution; distribution obligations need review. |
| `.wiml` maps | Binary scene fixtures | Both deserialize with the audited library under Mono. Only `scenetest.wiml` has an explicit copy-to-output item. |

There is no root license or consolidated third-party notices file. This is a release-review item (**KI-17**), not a conclusion that the project necessarily violates a license.

## 4. External integrations and trust boundaries

| Integration | Direction | Trigger | Data/effect | Principal risk |
|---|---|---|---|---|
| Local `.wiml` file | Local disk -> process | `sceneLoader.load` | Deserializes a complete .NET object graph | `BinaryFormatter` can be dangerous if a map is replaced or supplied by an untrusted party. |
| WMI `root\CIMV2` | OS -> process | New Game intro initialization | BIOS, CPU, core/clock, memory, manufacturer/model | Missing/null properties, permissions, provider behavior, and non-Windows support can prevent startup. |
| Win32 keyboard events | Process -> OS/user session | `_us_kbr_en_` dialogue command and timed updates | Toggles keyboard lock keys | Intentional game effect, but host-side effect and Windows-only; no restoration on exit is implemented. |
| Environment/desktop files | OS/local disk -> process | `_us_get_user`, `_us_get_files` script commands | Username or filenames inserted into dialogue | Privacy-sensitive output, fragile path assumptions, no consent/error boundary. |
| Console/system beep | Process -> OS/audio device | Intro and `_us_beep*` commands | Synchronous beeps on created threads | Platform variability and unhandled worker failures. |
| SDL2/OpenAL/OpenGL | Process <-> native OS drivers | Game startup/rendering/audio | Window, graphics, input, native audio support | Architecture and native loader compatibility; not runtime-tested in this audit. |

No remote service integration was found. “External” here primarily means the local OS, filesystem, native libraries, and graphics/audio devices.

## 5. Intended build and execution workflow

### Historical/intended workflow (not fully reproduced)

1. Install a C# 6-capable Visual Studio/MSBuild environment, historically Visual Studio 2017.
2. Install .NET Framework 4.5 targeting/reference assemblies.
3. Install MonoGame 3.0 with DesktopGL assemblies and content-builder targets in the location expected by `MonoGameInstallDirectory`/`MSBuildExtensionsPath`.
4. Ensure required fonts and native content-build dependencies are available.
5. Resolve the missing ClickOnce temporary key or explicitly choose a development signing configuration; do not assume the original signing identity can be reproduced.
6. Open `4thof4th.sln`, select `Debug` or `Release`, `Any CPU`, and build both projects.
7. Run the generated `4thof4th` executable from its output directory so relative `Content` and `maps` paths resolve. The configured output pattern is `4thof4th/bin/DesktopGL/AnyCPU/<Configuration>/` for the executable project.

The project defines `LINUX` in both main configurations and copies Linux native libraries, but source-level Windows dependencies mean **DesktopGL must not be interpreted as proof of Linux support**.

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

These failures confirm missing prerequisites on this host. They do **not** establish that the original Visual Studio 2017 + MonoGame 3.0 environment fails.

### Run verification

The game was not run: no main executable/content output could be built and no graphical runtime test environment was configured. Claims about crashes or behavior below are therefore classified as static defects or hypotheses in [known-issues.md](known-issues.md).

The two map files were independently deserialized with the just-built `Structures.dll` under Mono. This validates their basic compatibility with the current DTO on that runtime; it does not validate full game loading.

## 6. Testing and release workflows

### Current state

- No unit/integration test projects were found.
- No test framework packages or test commands are documented.
- No CI workflows, build scripts, release scripts, or reproducible environment definitions were found.
- No code coverage, static analysis, or formatting configuration was found.
- The only executable workflow is the interactive game itself.
- Git tags identify `0.1.0-alpha`; assembly versions remain `1.0.0.0` and ClickOnce uses `1.0.0.*`. No policy maps these identities to one another (KI-02).

### Minimum validation workflow to establish

1. Clean-checkout legacy build on a pinned Windows environment.
2. Content build with all expected `.xnb` outputs and copied map/native files.
3. Smoke test: menu -> intro -> dialogue -> battle -> game over/restart -> exit.
4. Direct map-load smoke test and missing/corrupt-map tests.
5. Characterization tests for dialogue/script parsing, state transitions, collision bounds, projectile updates, and list removal.
6. Only after this baseline, evaluate framework/MonoGame upgrades on a branch with pinned versions and repeatable validation.

## 7. Planned integration direction (not yet installed)

The following are selected candidates for the implementation tracks in roadmap 4.1–4.6, **not current project dependencies**. Versions must be pinned together only after the target-framework/MonoGame spike. The combined set cannot be adopted as a simple package addition to the current .NET Framework 4.5 projects; even where an individual wrapper exposes a legacy target, the safe schema, renderer, native runtime, and support matrix still require validation.

| Candidate | Planned role | Integration constraints to validate |
|---|---|---|
| [`Hardware.Info`](https://github.com/Jinjinov/Hardware.Info) | Replace application-owned `System.Management` queries behind `ISystemInfoProvider` | Currently a .NET Standard 2.0 library. Use selective BIOS/CPU/system/memory refreshes, not `RefreshAll()`. It still uses WMI on Windows, with `/dev`, `/proc`, `/sys` on Linux and `sysctl`/`system_profiler` on macOS; the goal is to remove direct WMI coupling, not to deny that internal Windows dependency. |
| [`Spice86`](https://github.com/OpenRakis/Spice86) PC Speaker/PIT components | Emulated PC Speaker square-wave synthesis for existing beep sheets | Reuse only if the speaker/PIT components can be hosted without a full DOS machine. Otherwise use an equivalent managed PIT/square-wave renderer behind the same audio interface. Current Spice86 releases target modern .NET, so version alignment is part of the spike. |
| [`Spice86.Audio`](https://github.com/OpenRakis/Spice86.Audio) or MonoGame streaming audio | PCM queue/output, mixing, resampling, and silent fallback | `Spice86.Audio` is an output/mixing library, not by itself the PC Speaker device core. Its current release targets .NET 10; compare it with the selected MonoGame streaming API for latency, allocation, platform support, and lifecycle behavior. |
| [`NukedOPL3Sharp`](https://github.com/codengine/NukedOPL3Sharp) | Preferred managed C# port of Nuked-OPL3 for `SynthEngine` | The current package targets .NET 8/.NET Standard 2.1 and exposes a register-driven chip, not a complete sequencer, voice allocator, instrument bank, or mixer. Those layers and original/licensed audio assets remain project work. Spice86's OPL implementation is the fallback candidate. |
| [`ImGui.NET`](https://github.com/ImGuiNET/ImGui.NET) plus its [XNA/MonoGame sample renderer](https://github.com/ImGuiNET/ImGui.NET/tree/master/src/ImGui.NET.SampleProgram.XNA) or a maintained MonoGame adapter | Development-only in-game Structures editor and optional standalone tools host | `ImGui.NET` supplies Dear ImGui bindings, not MonoGame rendering/input or document editing. Validate the adapter against the pinned MonoGame version, native `cimgui` packaging per runtime identifier, unsafe rendering code, fonts/UTF-8, DPI, graphics-state restoration, and keyboard/mouse capture. Keep editor dependencies out of `Structures` and normal player configurations. |
| [`ymfm`](https://github.com/aaronsgiles/ymfm) or a maintained C# YM2608 core | Optional future accurate OPNA track, not required for the initial OPL3-like feature | Common PC-9801 audio uses YM2608/OPNA rather than OPL3/YMF262. `ymfm` is C++ and would require a maintained binding/native packaging; do not add it to the initial managed-OPL3 scope. |

License review is a merge gate for the actual pinned package graph, including transitive and ported-source notices—not just each repository's top-level badge. In particular, review `Hardware.Info`'s MIT terms, `NukedOPL3Sharp`'s LGPL-2.1 core terms, the mixed upstream notices in Spice86/Spice86.Audio, and the Dear ImGui/cimgui/ImGui.NET plus any copied renderer/font notices before redistribution.

See [roadmap.md](roadmap.md) for ordering and exit criteria.
