# Release Versioning, Signing and Archive Policy (KI-02)

**Status:** Implemented 2026-12-29; updated in P4 so primary per-OS archives use the modern `net10.0` + MonoGame 3.8.6.1 host and legacy Mono archives carry explicit `-legacy-` names.

## 1. Version identity

`Version.props` at the repository root is the single source of truth for the release version. `4thof4th` imports it and generates `VersionInfo.g.cs`; `UsagiEngine.Core` imports it through its SDK project and generates assembly metadata at build time. The legacy `Structures` fixture facade also imports `Version.props` but is not shipped in runtime archives.

- **Release version (`<Version>`):** SemVer 2.0, currently `0.2.0-rc.2`.
- **Release tag:** annotated Git tag `v<Version>`, e.g. `v0.2.0-rc.2`, placed on the commit that will be packaged.
- **`AssemblyVersion`:** numeric core plus revision `0` — `0.2.0.0`.
- **`FileVersion` and `AssemblyInformationalVersion`:** numeric four-part `0.2.0.0` and full SemVer `0.2.0-rc.2` respectively.
- **`UsagiEngine.Core.dll` / `UsagiEngine.Platform.dll`:** follow the product version (`AssemblyVersion`/`FileVersion` numeric core + `.0`, `AssemblyInformationalVersion` full SemVer).
- **Legacy `Structures.dll` facade exception:** its `AssemblyVersion` stays **`1.0.0.0`** to keep the preserved legacy `.wiml` `BinaryFormatter` fixtures loadable in tests/tools; its `FileVersion` and `AssemblyInformationalVersion` follow `Version.props`. It is not included in runtime archives after P4.2a.
- **Source commit:** recorded in each archive's `BUILD-INFO.txt`; `tools/package-release.sh` requires a clean tree and the `v<Version>` tag on `HEAD` (pass `--allow-untagged` only for local verification, which marks `SourceTag: untagged`).
- **Historical tags:** `baseline-windows` is retained as historical Stage 1 evidence; it is not a SemVer release tag and is not changed by this policy.

When cutting a new release: update `Version.props`, run tests/builds, commit, then create the matching annotated tag (`git tag -a v<Version> -m "..."`) before packaging. Never rewrite an already-published version tag.

## 2. Signing

- ClickOnce and manifest signing were removed on 2026-12-28 per the 2026-12-26 owner decision; **release archives are unsigned**.
- No certificate or private key is required or committed to build.
- If OS-specific signing is later needed, it must be a separately documented release step; never commit private keys or request the historical 2017 certificate.

## 3. Per-OS archive naming and contents

Primary archives use the modern `net10.0` + MonoGame 3.8.6.1 host published framework-dependent per RID (`win-x64`, `linux-x64`; optional unverified `osx-x64`). Legacy `net48` + MonoGame 3.6 parity/rollback archives carry an explicit `-legacy-` suffix so a Mono-hosted `4thof4th.exe` can never be mistaken for the primary Linux/macOS executable. P4.6 adds separate opt-in tools archives (`-tools-` / `-legacy-tools-`) containing the ImGui Structures editor, `ImGui.NET.dll`, `UsagiEngine.Tools.dll`, target-OS `cimgui` native binary and MIT notices; normal player archives exclude all of these:

| Host/OS | Archive | Notes |
|---|---|---|
| Modern Windows (`windows`) | `4thof4th-<version>-windows.zip` | `win-x64` publish output: `4thof4th.exe`, `SDL2.dll`, `openal.dll`; requires the .NET 10 runtime. |
| Modern Linux (`linux`) | `4thof4th-<version>-linux.tar.gz` | `linux-x64` publish output: ELF executable `4thof4th`, root `libSDL2-2.0.so.0`, `libopenal.so`; requires the .NET 10 runtime. |
| Modern macOS (`macos`, optional) | `4thof4th-<version>-macos.tar.gz` | `osx-x64` publish output: `4thof4th` apphost + root dylibs; **macOS is explicitly skipped from current smoke/support claims** and must be verified before distribution claims. |
| Legacy Windows | `4thof4th-<version>-legacy-windows.zip` | Time-boxed `net48` + MonoGame 3.6 Mono build (`4thof4th.exe`, x86/x64 `SDL2.dll`/`soft_oal.dll`); requires .NET Framework 4.8. |
| Legacy Linux | `4thof4th-<version>-legacy-linux.tar.gz` | Time-boxed `net48` + MonoGame 3.6 managed `4thof4th.exe`, x86/x64 Linux native libraries; requires Mono. |
| Legacy macOS | `4thof4th-<version>-legacy-macos.tar.gz` | Time-boxed `net48` build + root dylibs; requires Mono; unverified/skipped. |
| Modern tools (Windows/Linux/macOS) | `4thof4th-<version>-tools-<os>.zip|tar.gz` | Same modern host + `UsagiEngine.Tools.dll`, `ImGui.NET.dll`, target-OS `cimgui` and ImGui.NET/Dear ImGui/cimgui MIT texts; opt-in editor build (`UsagiTools=true`). Interactive runtime unverified. |
| Legacy tools (Windows/Linux/macOS) | `4thof4th-<version>-legacy-tools-<os>.zip|tar.gz` | Time-boxed `net48` host + `UsagiEngine.Tools.dll`, `ImGui.NET.dll`, target-OS `cimgui` and MIT texts; silent FM stub/no Nuked; opt-in editor build (`UsagiTools=true`). Interactive runtime unverified. |

Primary modern archives extract to `4thof4th-<version>-<os>/` and contain the host launcher (`4thof4th` on Linux/macOS, `4thof4th.exe` on Windows), `4thof4th.dll`, `.deps.json`, `.runtimeconfig.json`, `UsagiEngine.Core.dll`, `UsagiEngine.Platform.dll`, `UsagiEngine.Fm.Nuked.dll`, the unmodified separate `NukedOPL3Sharp.dll`, `MonoGame.Framework.dll`, `NVorbis.dll`, the Hardware.Info graph DLLs, available PDBs, the root native libraries listed above, `Content/**/*.xnb` + `Content/audio/synth_clip.fmclip`, `maps/scenetest.ubm`, legal notices, `BUILD-INFO.txt`, and (modern only, because Nuked is present) `LICENSES/LGPL-2.1.txt`, `RELINKING.md` and `third_party/` containing the exact NukedOPL3Sharp source archive/build instructions. `NukedOPL3Sharp` is LGPL-2.1-only and dynamically loaded, not merged into project assemblies.

Modern tools archives use the same layout as primary modern archives plus `UsagiEngine.Tools.dll`, `ImGui.NET.dll`, target-OS `cimgui` (`cimgui.dll`/`libcimgui.so`/`libcimgui.dylib`), `LICENSES/ImGui.NET-MIT.txt`, `LICENSES/Dear-ImGui-MIT.txt`, `LICENSES/cimgui-MIT.txt` and `docs/editor-tools.md`; modern tools still include Nuked/LGPL/source materials because the modern host uses Nuked. Legacy tools archives use the legacy layout plus `UsagiEngine.Tools.dll`, `ImGui.NET.dll`, target-OS `cimgui` and the three MIT texts/editor doc, and still ship no Nuked/LGPL/source/relink files.

Legacy archives extract to `4thof4th-<version>-legacy-<os>/` and contain `4thof4th.exe` (managed entry point requiring Mono on Linux/macOS), `UsagiEngine.Core.dll`, `UsagiEngine.Platform.dll`, `MonoGame.Framework.dll(.config)`, the resolved `net48` Hardware.Info dependency graph (framework `System.Management`, no copied `System.Management.dll`), x86/x64 native libraries, content/audio/map, notices and `BUILD-INFO.txt`. Legacy archives intentionally ship **no** `UsagiEngine.Fm.Nuked.dll`, `NukedOPL3Sharp.dll`, `LICENSES/LGPL-2.1.txt`, `RELINKING.md` or `third_party/` source package; `StubFmSynth` is silent and `FeatureSupport` diagnoses `synth_bgm` unavailable. Linux/macOS legacy archives intentionally keep the `.exe` name because Mono executes that managed assembly.

All archives include `LICENSE`, `NOTICE`, `THIRD_PARTY_NOTICES.md`, `LICENSES/`, `README.md` and `BUILD-INFO.txt` with `Version`, `AssemblyVersion`, `CoreAssemblyVersion`, `FileVersion`, `Configuration`, `Host`, `Runtime`, `TargetOS`, `ToolsEditor` (`yes`/`no`), `SourceCommit`, `SourceTag` and `Signed: false`.

`dist/SHA256SUMS` lists the SHA-256 of every produced archive. `dist/` is ignored by Git and is not committed.

## 4. Packaging command

On a clean checkout with the tag present, .NET SDK 10 and Mono/xbuild available:

```sh
# Build Release, publish modern per-RID outputs, verify allowlists/versions and package
tools/package-release.sh

# Other options
tools/package-release.sh --skip-build       # package existing Release/publish outputs
tools/package-release.sh --os all            # also produce the unverified macOS archives
tools/package-release.sh --os linux          # only one OS (both modern + legacy archives)
tools/package-release.sh --allow-untagged    # local verification only (SourceTag: untagged)
```

With `--skip-build`, the legacy Release output and modern RID publish outputs must already exist. CI runs these publishes before packaging:

```sh
dotnet publish 4thof4th.Modern/4thof4th.Modern.csproj -c Release -r linux-x64 --self-contained false --nologo -v:q
dotnet publish 4thof4th.Modern/4thof4th.Modern.csproj -c Release -r win-x64 --self-contained false --nologo -v:q
dotnet publish 4thof4th.Modern/4thof4th.Modern.csproj -c Release -r linux-x64 --self-contained false -p:UsagiTools=true --nologo -v:q
dotnet publish 4thof4th.Modern/4thof4th.Modern.csproj -c Release -r win-x64 --self-contained false -p:UsagiTools=true --nologo -v:q
```

With `--skip-build`, the legacy normal and tools Release outputs (`4thof4th/bin*/DesktopGL/AnyCPU/Release`) and modern normal/tools RID publish outputs (`4thof4th.Modern/bin*/Release/net10.0/<rid>/publish`) must already exist.

The script verifies:

1. `Version.props` values are internally consistent (`AssemblyVersion`/`FileVersion` = SemVer core + `.0`); unless `--skip-build` is set, it builds `UsagiEngine.Core`, `UsagiEngine.Platform`, `UsagiEngine.Tools`, legacy normal/tools hosts and publishes modern normal/tools hosts for each target OS.
2. Working tree is clean (unless explicitly allowed for local iteration) and the release tag matches `HEAD` unless `--allow-untagged` is given.
3. `tools/verify-output.sh` passes for legacy normal/tools Release outputs (`legacy`, `legacy-tools`) and each modern normal/tools publish output (`modern-<os>`, `modern-<os>-tools`), including modern-only `UsagiEngine.Fm.Nuked.dll`/`NukedOPL3Sharp.dll`, runtime audio clip presence, legacy exclusion of Nuked outputs and tools-only ImGui/cimgui presence with normal-build exclusion.
4. Legacy `4thof4th.exe`/`UsagiEngine.Core.dll`/`UsagiEngine.Platform.dll` (and `UsagiEngine.Tools.dll` for tools) and modern `4thof4th.dll`/`UsagiEngine.Platform.dll`/`UsagiEngine.Fm.Nuked.dll` (and `UsagiEngine.Tools.dll` for tools) have the expected assembly, file and informational versions (via `monodis`).
5. Archives contain only allowed files and include the legal notices and `BUILD-INFO.txt`.

## 5. Validation and rollback

- The historical Windows baseline remains tagged `baseline-windows` and can be rebuilt from its original notes; new release archives are built from the `v<version>` tag recorded in `BUILD-INFO.txt`.
- `tools/verify-output.sh` rejects unexpected build files before packaging.
- Archive checksums are recorded in `dist/SHA256SUMS`; archive assembly metadata must match `Version.props` and the tag.
- GitHub Actions Linux CI (`.github/workflows/ci.yml`) runs the test suite, Hardware.Info adapter smoke, Nuked FM adapter tests, editor tools smoke, normal/tools Debug/Release builds, per-host output allowlists, modern normal/tools Windows/Linux publishes and this packaging script (strict on `v*` tags, `--allow-untagged` for non-tag verification), uploading all primary/tools/`-legacy-`/`-legacy-tools-` archives as workflow artifacts.
