# Prototype Release Candidate Check (P3.5)

**Date:** 2026-12-29  
**Branch:** `Stage2-P3` (source commit `d50ff3a` plus this check record)  
**Disposition:** **Headless Linux/Mono build/test gate and human interactive smoke on Linux and Windows (Release, parity confirmed) pass; macOS explicitly skipped. Not yet approved as a distributable release archive** because legal/notices and release-version/archive gates remain open.

## 1. Clean build, tests and content checks

Starting from an empty generated-output state (`bin`/`obj` removed for both projects, content outputs, tests and map tools):

| Check | Command | Result |
|---|---|---|
| Automated suite | `./tests/run-tests.sh` | **124 passed, 0 failed** |
| Debug build | `xbuild 4thof4th.sln /p:Configuration=Debug "/p:Platform=Any CPU"` | **0 errors**; existing unused-field warnings only; 9/9 content `.xnb` assets |
| Release build | `xbuild 4thof4th.sln /p:Configuration=Release "/p:Platform=Any CPU"` | **0 errors**; existing unused-field warnings only; 9/9 content `.xnb` assets |
| Debug output allowlist | `bash tools/verify-output.sh 4thof4th/bin/DesktopGL/AnyCPU/Debug` | **PASS** (26 files) |
| Release output allowlist | `bash tools/verify-output.sh 4thof4th/bin/DesktopGL/AnyCPU/Release` | **PASS** (26 files) |
| Content smoke | `ContentManifestTests` in suite | **PASS** (9 logical content names; 1 runtime map; source/experimental excluded) |

Both output directories contain `4thof4th.exe`, `Structures.dll`, `MonoGame.Framework.dll`/config, 9 `Content/**/*.xnb`, `maps/scenetest.ubm`, and x86/x64 SDL2/OpenAL native libraries. No ClickOnce artifacts, VHS shader, `scenetest2`, fixture files, or unexpected files are present.

## 2. OS smoke matrix

| Platform | Build/test status | Interactive executable smoke |
|---|---|---|
| Linux (Mono 6.8, xbuild) | **PASS** (Debug/Release builds, 124 tests, content/output allowlist) | **PASS** — human-verified working |
| Windows (VS Build Tools 2017/MSBuild 15.9, .NET Framework 4.8) | **PASS** (Debug/Release builds, 0 errors, 124/124 tests) | **PASS** — human-verified Release build working in parity with Linux |
| macOS | No toolchain/runtime available on this host | **SKIPPED** — explicitly out of scope for this smoke matrix |

The human interactive smoke matrix is therefore green for the supported smoke targets (Linux and Windows); macOS is explicitly skipped and no macOS support claim is made. Packaging, legal/notices and version/archive policy remain separate release gates.

## 3. Output, notices, signing and version identity review

- **Output contents:** match `4thof4th/content-manifest.txt` and `tools/verify-output.sh`; 9 runtime content assets + `maps/scenetest.ubm` only.
- **Third-party notices (KI-17):** `THIRD_PARTY_NOTICES.md` drafts known font/project-art/MonoGame/SDL/OpenAL provenance and excludes the GPL VHS shader from output. **Open:** project root license file, exact historical font redistribution terms, and bundled upstream license/notice texts for the exact distributed MonoGame/native library versions still require human/legal review. (Owner decision 2026-12-29 selects Apache-2.0 for Usagi's own code and defines conditional `LGPL-2.1-only` rules for future P4 `NukedOPL3Sharp` modern-host builds in [p4-migration-plan.md](p4-migration-plan.md); **none** of those P4 dependencies are present in this P3 candidate.)
- **Signing (KI-02):** ClickOnce/manifest signing was intentionally removed per the 2026-12-26 decision; output is unsigned and legacy artifacts are absent. No replacement code-signing process is configured.
- **Version identity (KI-02):** only the historical `baseline-windows` tag exists; both assemblies report `1.0.0.0` (`git describe` at check time: `baseline-windows-9-gd50ff3a`). Release archive naming and tag/assembly/file-version mapping remain undefined; no release archive was built.

## 4. Known limitations carried into the candidate

- Unsupported scene flags (`FX`, `enemy`, `enemylist`, `beep_bgm`, `synth_bgm`, `pcm_bgm`) are accepted for schema compatibility but diagnosed/disabled; their runtime implementations remain roadmap 4.4/4.5 or undefined.
- Audio playback is the temporary Windows-only contained `Console.Beep` adapter; the audio contract/FM validator and fixtures are defined, but real beeper/FM/PCM engines remain roadmap 4.4/4.5. Audio listening is unverified.
- The Structures editor document/session API is implemented and headless-tested; the in-game ImGui overlay/presentation/input capture remains roadmap 4.6.
- WMI, `user32` keyboard LEDs and `Console.Beep` Windows adapters were exercised only as part of the human Windows smoke run, not individually instrumented/asserted; macOS is skipped and its fallbacks/builds are not smoke-tested.
- Live GPU-memory profiling, real GamePad input, extreme aspect-ratio checks and packaging per OS archive remain unperformed; normal gameplay, fullscreen and exit smoke are covered by the human Linux/Windows sessions above.
- Automated tests are extensive but there is no CI workflow/release automation yet (KI-16).

## 5. Release gate checklist

- [x] Clean Debug/Release Linux/Mono builds, content build, 124 automated tests, output allowlist.
- [x] Human Windows and Linux interactive smoke runs on the current candidate (Windows Release verified in parity with Linux).
- [x] macOS explicitly skipped / excluded from the current smoke matrix and support claims.
- [ ] Complete third-party license texts/root license and legal clearance (KI-17).
- [ ] Define release version identity and per-OS archive packaging/notices (KI-02, roadmap 4.2/3.5).
- [ ] Resolve or explicitly ship-with-limitations list above for the intended prototype audience.
