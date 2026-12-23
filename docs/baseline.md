# Windows Baseline — Stage 1

**Date:** 2026-12-22  
**Source state:** branch `main`, commit `516576a` plus Stage 1 working-tree changes (documentation updates and `SignManifests=false` in `4thof4th\4thof4th.csproj`; not yet committed at test time)  
**Host:** Windows 10 Enterprise LTSC, version 10.0.19044, 64-bit (VM)

## Build environment

- Visual Studio Build Tools 2017 15.9.87; MSBuild 15.9.30.58560 (VS 2017 `MSBuild\15.0\Bin\MSBuild.exe`).
- Roslyn `csc.exe` 2.10.0.0; .NET Framework 4.8.09037 runtime; .NET Framework 4.5 reference assemblies present.
- MonoGame SDK **3.6.0.1625** (installed under the legacy `v3.0` layout); exact original MonoGame version is unrecorded — see [dependencies.md](dependencies.md).
- Build-tool VC++ runtimes installed: 2010 (10.0.40219), 2012 (11.0.61030), 2013 (12.0.30501), all x64/x86. These are required by the MonoGame 3.6 content-tool native DLLs, not by the game runtime.
- Arial fonts present; no NuGet/dotnet SDK needed.

## Build results

Command (both configurations):

```powershell
& "C:\Program Files (x86)\Microsoft Visual Studio\2017\BuildTools\MSBuild\15.0\Bin\MSBuild.exe" `
  "4thof4th.sln" /nologo /t:Build /p:Configuration=<Debug|Release> /p:Platform="Any CPU" /verbosity:normal /m:1
```

| Configuration | Result | Warnings | Errors |
|---|---|---|---|
| Debug &#124; Any CPU | **SUCCEEDED** | 6 `CS0169` (unused private fields) | 0 |
| Release &#124; Any CPU | **SUCCEEDED** | 7 `CS0169` (includes `notesbeeper.notes` in `Structures`) | 0 |

Generated content: all 10 assets in `4thof4th\Content\bin\DesktopGL\` (4 fonts, 4 sprites, 2 backgrounds).

Output directory: `4thof4th\bin\DesktopGL\AnyCPU\<Configuration>\`, containing `4thof4th.exe`, `4thof4th.pdb`, `Structures.dll/.pdb`, `MonoGame.Framework.dll(.config)`, `Content\**\*.xnb`, `maps\scenetest.wiml`, x86/x64 native libraries, and unsigned legacy ClickOnce artifacts (`4thof4th.application`, `4thof4th.exe.manifest`, `app.publish\`) because `GenerateManifests` remains `true`.

Required Stage 1 adjustments to reach a successful build:

- Installed missing VC++ 2010/2012/2013 runtimes used by the MonoGame 3.6 content tools (build-time dependency only).
- Disabled ClickOnce manifest signing (`<SignManifests>false</SignManifests>`) because the configured certificate/PFX is absent (KI-02).
- No source code, gameplay logic, assets, maps, or dependencies were changed.

## Runtime smoke test (human-verified)

- **Executable:** `4thof4th\bin\DesktopGL\AnyCPU\Debug\4thof4th.exe`
- **Configuration tested:** **Debug only** (Release was built but not run).
- **Tester:** project owner (human), manual play session.

| Area | Check | Result | Notes |
|---|---|---|---|
| Menu | Navigation and selection | PASS | Exercised while running the full path |
| New Game | Menu → intro | PASS | |
| Intro | Boot/BIOS sequence | PASS | |
| Dialogue | Typewriter dialogue and embedded commands | PASS | |
| Battle | Player, projectiles/emitters, collisions | PASS | |
| Game Over | Game-over screen and `Z` restart | PASS | |
| Fullscreen | Fullscreen toggle | PASS | |
| Load Map | Direct map-load menu path | PASS | Tested separately from New Game |
| Exit | Quit from menu/window | Not separately recorded | |
| Settings / About | Menu sub-screens | Not tested | |

## Issues observed

- None reported. Tester noted nothing noticeably different, with the caveat that the original game was last played a long time ago; this is a recollection-based pass, not a frame-by-frame or behavioural diff against the 2017 build.

## Not verified / limitations

- **Release** executable was not launched.
- Exit path and Settings/About screens were not explicitly exercised.
- No second clean environment/agent has reproduced the build yet.
- Specific known-issue edge cases (KI-05 through KI-13) were not individually stress-tested; this smoke test covers only the normal gameplay path and Load Map.
- Actual runtime behaviour of Linux/macOS native libraries was not tested (Windows-only session).
