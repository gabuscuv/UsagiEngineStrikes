# Release Versioning, Signing and Archive Policy (KI-02)

**Status:** Implemented 2026-12-29 for the Stage 2 / P3 prototype release line.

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

Built output remains under `4thof4th/bin/DesktopGL/AnyCPU/Release/` and is validated by `tools/verify-output.sh`. The packaging script wraps it into per-OS archives named:

| OS | Archive | Notes |
|---|---|---|
| Windows (`windows`) | `4thof4th-<version>-windows.zip` | x86 + x64 Windows native DLLs (`SDL2.dll`, `soft_oal.dll`); Linux/macOS native libraries excluded. |
| Linux (`linux`) | `4thof4th-<version>-linux.tar.gz` | x86 + x64 Linux native libraries (`libSDL2-2.0.so.0`, `libopenal.so.1`). |
| macOS (`macos`) | `4thof4th-<version>-macos.tar.gz` | Root `libSDL2-2.0.0.dylib`, `libopenal.1.dylib`; **macOS is explicitly skipped from current smoke/support claims** and must be verified before distribution claims. |

Each archive extracts into a top-level folder `4thof4th-<version>-<os>/` containing:

- `4thof4th.exe`, `UsagiEngine.Core.dll`, `UsagiEngine.Platform.dll`, `MonoGame.Framework.dll`, `MonoGame.Framework.dll.config`, Hardware.Info and its resolved `net48` transitive dependency DLLs (see `tools/verify-output.sh`/`tools/package-release.sh`), plus available symbol files (`.mdb`/`.pdb`);
- `Content/**/*.xnb` and `maps/scenetest.ubm` (the 9 runtime content assets + demo map);
- the OS-specific native libraries listed above;
- `LICENSE`, `NOTICE`, `THIRD_PARTY_NOTICES.md`, `LICENSES/` and `README.md`;
- `BUILD-INFO.txt` with `Version`, `AssemblyVersion`, `CoreAssemblyVersion`, `FileVersion`, `Configuration`, `TargetOS`, `SourceCommit`, `SourceTag` and `Signed: false`.

`dist/SHA256SUMS` lists the SHA-256 of each produced archive. `dist/` is ignored by Git and is not committed.

## 4. Packaging command

On a clean checkout with the tag present and Mono/xbuild available:

```sh
# Build Release, verify output allowlist/versions and package Windows + Linux
tools/package-release.sh

# Other options
tools/package-release.sh --skip-build       # package existing verified Release output
tools/package-release.sh --os all            # also produce the unverified macOS archive
tools/package-release.sh --os linux          # only one OS
tools/package-release.sh --allow-untagged    # local verification only (SourceTag: untagged)
```

The script verifies:

1. `Version.props` values are internally consistent (`AssemblyVersion`/`FileVersion` = SemVer core + `.0`); the script builds `UsagiEngine.Core` and `UsagiEngine.Platform` with `dotnet` before the legacy host project.
2. Working tree is clean (unless explicitly allowed for local iteration) and the release tag matches `HEAD` unless `--allow-untagged` is given.
3. `tools/verify-output.sh` passes for the Release output.
4. `4thof4th.exe` and `UsagiEngine.Core.dll` have the expected assembly, file and informational versions (via `monodis`). `4thof4th.Modern` (`net10.0` + MonoGame 3.8.6.1) is built and verified by the `tools/verify-output.sh ... modern` profile in CI; modern archive packaging remains to be added after its runtime smoke/allowlist profiles settle.
5. Archives contain only allowed files and include the legal notices and `BUILD-INFO.txt`.

## 5. Validation and rollback

- The historical Windows baseline remains tagged `baseline-windows` and can be rebuilt from its original notes; new release archives are built from the `v<version>` tag recorded in `BUILD-INFO.txt`.
- `tools/verify-output.sh` rejects unexpected build files before packaging.
- Archive checksums are recorded in `dist/SHA256SUMS`; archive assembly metadata must match `Version.props` and the tag.
- GitHub Actions Linux CI (`.github/workflows/ci.yml`) runs the test suite, Hardware.Info adapter smoke, Debug/Release builds, per-host output allowlists and this packaging script (strict on `v*` tags, `--allow-untagged` for non-tag verification), uploading archives as workflow artifacts.
