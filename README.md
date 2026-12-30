# UsagiEngineStrikes

**An AI-agentic workflow experiment focused on modernising a legacy game engine.**

UsagiEngineStrikes is an experiment in using modern AI agentic development workflows to understand, document, and progressively modernise a legacy C# game engine.

The project revisits **Usagi Engine**, my original game-engine project, which I developed around 2017 as part of my end-of-degree project. Rather than starting with a new engine, this project takes that original codebase as its starting point and explores how an old, relatively small game engine can be understood and improved with today's development tools and AI-assisted workflows.

The original game, **4thof4th**, was a small 2D game prototype built with C# and MonoGame. It experimented with a fictional operating-system boot sequence, BIOS-inspired visuals, retro audio, dialogue, and a basic bullet-hell battle.

This is both a software-modernisation exercise and my first practical experience with AI-agentic development: using agents as part of the engineering process, while keeping architectural decisions, validation, and technical direction under human control.

---

## Background

### The original project: 4thof4th (2017)

`4thof4th` was my end-of-degree project and one of my earliest attempts at developing a game engine of my own.

The project used **Usagi Engine**, an in-house engine-like framework built on top of the MonoGame Game Framework and written in C#.

The game begins as a seemingly harmless, cute 2D experience. It then simulates a buffer overflow, triggering a fictional reboot into a FreeBSD-inspired operating-system environment. The simulated system proceeds through a boot sequence and runs fictional routines that activate an antagonistic AI.

Some of the original experiments included:

- A customised, BIOS-inspired POST sequence using system information.
- A simulated FreeBSD-style bootstrap.
- Retro PC-speaker-style audio and short melodies.
- Keyboard LED interaction.
- Reading selected desktop filenames as part of the fictional experience.
- Dialogue with embedded commands.
- A small bullet-hell-style battle.

The original project was an unfinished prototype. Its purpose here is not to present it as a complete or production-ready engine, but to preserve it as a real legacy codebase that can be studied, understood, and incrementally improved.

### Original source and historical references

The original source is preserved in my GitHub account:

- [GitHub repositories](https://github.com/gabuscuv?tab=repositories)
- [Search GitHub for 4thof4th](https://github.com/search?q=4thof4th+user%3Agabuscuv&type=repositories)
- [My developer portfolio](https://gabuscuv.dev)

---

## Project Goals

### 1. Modernise a legacy codebase

Revisit the original implementation and progressively improve its architecture, maintainability, reliability, and development experience.

The intention is to understand the existing implementation before changing it, rather than immediately replacing technologies or rewriting everything.

Key areas include:

- Reconstructing the original architecture and runtime behaviour.
- Documenting dependencies and platform-specific assumptions.
- Identifying technical debt, bugs, and security concerns.
- Establishing a reproducible build and test environment.
- Improving resource and object lifecycle management.
- Replacing obsolete or unsafe APIs.
- Evaluating modern alternatives to legacy integrations.
- Establishing a sustainable foundation for future engine development.

### 2. Explore AI-agentic development workflows

This repository is also a practical experiment in integrating AI agents into software engineering.

The goal is to explore how agents can help with tasks such as:

- Repository exploration and architectural analysis.
- Legacy code comprehension and documentation.
- Dependency discovery and compatibility assessment.
- Technical-debt identification and prioritisation.
- Implementation planning and task decomposition.
- Refactoring and migration proposals.
- Code review and validation.
- Test development and regression prevention.

AI-generated changes are not treated as automatically correct. Proposals and implementations must be reviewed, tested, and checked against the project's actual requirements.

### 3. Preserve the original project

Modernisation should not erase the project's history.

The original architecture, behaviour, design decisions, and limitations should remain documented so that future changes can be understood in context.

---

## Current State

The repository contains the original pre-alpha `4thof4th` prototype upgraded through the Stage 2 roadmap (P1–P3 implemented for the headless validation gate). It still targets the legacy .NET Framework 4.5 + MonoGame 3.x DesktopGL toolchain until the planned P4 migration begins.

Current implementation highlights:

- A C# executable project (`4thof4th`, legacy `net48` + MonoGame 3.6 parity host), a modern `4thof4th.Modern` (`net10.0` + MonoGame 3.8.6.1 NuGet host), a `UsagiEngine.Core` (`netstandard2.0`, MonoGame-free) library for runtime map/domain/simulation/FM scheduling logic and host ports, a shared `UsagiEngine.Platform` (`netstandard2.0;net48`) Hardware.Info adapter, a modern-only `UsagiEngine.Fm.Nuked` (`net10.0`) adapter over separate unmodified `NukedOPL3Sharp.dll`, and a legacy `Structures` fixture facade for `.wiml` tests/tools. Both hosts reference `UsagiEngine.Core.dll` and `UsagiEngine.Platform.dll`; only the modern host references `UsagiEngine.Fm.Nuked.dll`.
- Safe versioned `.ubm` binary map loading/writing (no runtime `BinaryFormatter`; original `.wiml` fixtures preserved).
- Deterministic game-state lifecycle, intro phase machine, dialogue parser, battle removal, player/projectile updates, viewport-aware circle collisions (with a legacy per-pixel demo mode), and normalized utility gradients.
- Cross-platform path helpers and host boundaries for system information, keyboard LEDs, desktop files and audio, with Hardware.Info system discovery on both hosts, shared software PC Speaker/mixer and modern Nuked FM playback (legacy silent FM stub), plus Windows adapters/portable fallbacks.
- Explicit scene-flag feature diagnostics and honest disabled/removed UI behavior, including host-aware `synth_bgm` capability reporting and visible missing/invalid clip diagnostics.
- Retro-audio content/behavior contract, `USAGIFM 1` validator/reference fixtures and runtime `Content/audio/synth_clip.fmclip` (`runtime-audio`); modern Nuked FM playback vs. explicit legacy silent-stub diagnostics.
- Host-independent Structures editor document/session API (undo/redo, validation, atomic save/backup).
- P4.6 ImGui Structures editor overlay on both hosts in explicit `UsagiTools=true` builds: shared `UsagiEngine.Tools` panels/controller, per-MonoGame-version renderers/input adapters, F10 pause/input isolation, preview/asset picker/dialogue preview, dirty-close confirmation, Runtime Debug panel replacing legacy sceneLoader SpriteBatch debug fields, map loading/status/player overrides, renderer/resource cleanup and tools-only packaging notices/allowlists.
- Authoritative content manifest, release output allowlist, root Apache-2.0 `LICENSE`/`NOTICE`, third-party license texts and notices.
- Central `Version.props` (`0.2.0-rc.2`) with generated assembly/file/informational versions and unsigned per-OS archive packaging (`tools/package-release.sh`): primary archives ship modern `net10.0` per-RID builds (ELF `4thof4th` on Linux, `4thof4th.exe` on Windows), while Mono `net48` rollback archives use explicit `-legacy-` names.
- A dependency-free headless test suite with **150 passing tests** (including lifecycle/error-cleanup, P4.3 hardware-mapping, P4.4 PC Speaker/mixer/lifecycle, P4.5 FM scheduler/loader/feature and P4.6 editor controller/tooling-wiring tests) plus **5 modern `FmAdapterTests`** (golden Nuked PCM/stereo/4-op/scheduler) and **`EditorToolsSmoke`** on both `net10.0` and `net48`/Mono.

**Stage 2 status (2026-12-29):** P0–P3 are merged into `main` (Stage 2 Parts 1–3); P4 is **in progress on `Stage2-P4`** with P4.1 spikes and P4.2a/b/c, P4.3, P4.4, P4.5 and P4.6 completed: `UsagiEngine.Core` extraction, simulation/host ports, dual host builds (`4thof4th` legacy `net48` + MonoGame 3.6 and `4thof4th.Modern` `net10.0` + MonoGame 3.8.6.1), the shared `UsagiEngine.Platform` `Hardware.Info 110.0.0.1` adapter replacing application-owned WMI queries on both hosts, the shared software PC Speaker mixer/MonoGame streaming output replacing `Console.Beep`/per-request threads, OPL3-like FM synthesis on modern `net10.0` via the separate `UsagiEngine.Fm.Nuked` adapter over unmodified `NukedOPL3Sharp 1.3.1` (legacy `net48` uses silent `StubFmSynth` and explicitly diagnoses `synth_bgm` unavailable), and the opt-in `UsagiTools=true` ImGui Structures editor overlay on both hosts using shared `UsagiEngine.Tools` panels over `SceneEditorController`/`SceneEditorSession` with separate per-MonoGame-version renderers/input adapters. Next is P4.7 coupling cleanup (see [docs/p4-migration-plan.md](docs/p4-migration-plan.md), [docs/editor-tools.md](docs/editor-tools.md), [docs/p4-spikes.md](docs/p4-spikes.md) and [docs/roadmap.md](docs/roadmap.md)). Primary CI Windows/Linux archives package the modern `net10.0` host (Linux archive contains the ELF `4thof4th` launcher and root Linux native libraries); modern archives include `NukedOPL3Sharp.dll` + LGPL text/source/build/relink materials; legacy Mono `net48` archives (`*-legacy-windows.zip`/`*-legacy-linux.tar.gz`) exclude Nuked and use only the silent stub. Separate `*-tools-*` / `*-legacy-tools-*` archives include the editor, `ImGui.NET`/`cimgui` and their MIT notices, while normal archives exclude them via allowlists. Linux normal/tools Debug/Release builds, PlatformAdapterSmoke on `net10.0` and `net48`/Mono, FmAdapterTests on `net10.0`, `EditorToolsSmoke` on `net10.0` and `net48`/Mono, and 150/150 headless tests pass; Windows Debug/Release builds and 124/124 tests passed before later regression tests (Windows not re-run here), and the owner verified the Windows Release executable works in parity with Linux; macOS is explicitly skipped. KI-17 owner licensing/notice decisions are recorded and applied (including removal of the GPL VHS shader; KTEGAKI retained for P1–P3 historical fidelity with documented limitation), and KI-02 version/archive policy produces verified unsigned Windows/Linux archives (`4thof4th-0.2.0-rc.2-*`). GitHub Actions Linux CI (`.github/workflows/ci.yml`) runs tests, adapter/FM/tools smokes, normal/tools Debug/Release builds, output allowlists and normal/tools unsigned archive packaging (including Windows archives built from Linux). Remaining open items are P4-scoped live audio listening and interactive GPU/input/DPI editor validation; Windows/macOS interactive runtime smoke is not automated. See [docs/release-candidate.md](docs/release-candidate.md) and [docs/releasing.md](docs/releasing.md).

---

## Architecture and Technical Status

| Area | Current status |
|---|---|
| Build system | SDK-style `UsagiEngine.Core`/`UsagiEngine.Platform`/`UsagiEngine.Fm.Nuked`/`UsagiEngine.Tools` + dual hosts (`net48` legacy solution via `xbuild`/MSBuild with MonoGame 3.6 content pipeline; `net10.0` modern SDK host with MonoGame 3.8.6.1 packages) |
| Persistence | Validated `USAGIMAP` v1 `.ubm` format and explicit load-result/error contracts |
| Runtime/gameplay | Deterministic screen lifecycle, intro phases, bounds-safe dialogue, time/edge-based player/projectiles and staged battle updates |
| Platform integration | DesktopGL Windows/Linux policy with `PlatformHostServices` (macOS skipped); `Hardware.Info` 110.0.0.1 system discovery on both hosts; shared PC Speaker/mixer on both hosts; Windows keyboard-LED adapter with non-Windows no-op |
| Collision/tooling | Scaled circle hitboxes by default with a legacy per-pixel toggle; host-independent editor session/controller API and opt-in P4.6 ImGui tools overlay on both hosts |
| Audio | Deterministic 44.1 kHz PC Speaker/mixer + shared pull-driven host output (`SharedRetroAudioService`/`DynamicSoundEffectInstance`), plus modern-only OPL3-like FM via `IFmSynth`/USAGIFM scheduler and Nuked adapter; legacy host FM is the explicit silent stub |
| Testing/CI | 150 headless tests + 5 modern FM adapter tests + `EditorToolsSmoke` on `net10.0`/`net48`, Hardware.Info adapter smoke on `net10.0` and `net48`/Mono, normal/tools output allowlist verification and GitHub Actions Linux CI (`.github/workflows/ci.yml`) running tests, builds and normal/tools archive packaging; live audio listening, interactive ImGui GPU/input validation and Windows/macOS runtime smoke not automated (KI-16) |
| Release readiness | ClickOnce removed; Apache-2.0 `LICENSE`/`NOTICE`, `LICENSES/` texts and notices added (KI-17); version/tag policy and unsigned per-OS archive script implemented (`Version.props`, `docs/releasing.md`, KI-02). Human smoke passes on Linux and Windows; macOS skipped |

The executable has been interactively smoke-tested on Linux and Windows (owner-verified Release parity); macOS is explicitly skipped and no macOS support claim is made.

---

## Modernisation Roadmap

The roadmap progresses from understanding and stabilising the legacy codebase to behavior fixes and, finally, framework modernisation. Detailed step status is in [docs/roadmap.md](docs/roadmap.md).

### P0–P1 — Baseline, safety and stability (merged)

- [x] Initial audit, dependency inventory and modernisation roadmap.
- [x] Reproducible Stage 1 Windows baseline and preserved legacy source/fixtures.
- [x] Initial characterization tests and repeatable headless test runner.
- [x] Safe versioned `.ubm` maps, explicit scene-loading/error recovery, transactional screen lifecycle and deterministic battle updates.
- [x] Bounds-safe dialogue parser and platform-path/service boundaries.
- [x] ClickOnce metadata removed; safe runtime output rules and content manifest established.
- [x] KI-17 license/notice decisions and KI-02 version/archive policy implemented with unsigned per-OS archive packaging.
- [x] GitHub Actions Linux CI (tests, Debug/Release builds, allowlist, archive packaging; Windows archives built from Linux).
- [ ] Remaining: Windows/macOS interactive runtime smoke is not automated; macOS remains explicitly out of scope; P4 validation deferred.

### P2 — Gameplay consistency (merged)

- [x] Deterministic time-based intro phase machine and credits.
- [x] Scaled circle hitboxes by default, optional legacy per-pixel mode and viewport refresh.
- [x] Time/edge-based player controls, life rules and projectile motion.
- [x] Normalized multi-color gradient axes.

### P3 — Feature/content completion and prototype release candidate (merged)

- [x] Feature-support diagnostics and honest menu/Game Over behavior.
- [x] Authoritative content manifest, output allowlist, root license and third-party notices/license texts.
- [x] Retro-audio note-sheet/`USAGIFM 1` contract validators and reference fixtures.
- [x] Host-independent Structures editor document/session API.
- [x] Clean build/test/output allowlist validation recorded as P3.5 release candidate (explicitly **not approved for distribution**).

### P4 — Modernisation (started on `Stage2-P4`)

Owner decisions are recorded in [docs/p4-migration-plan.md](docs/p4-migration-plan.md); P4.1 spike evidence is in [docs/p4-spikes.md](docs/p4-spikes.md):

- Primary modern target **`net10.0` + MonoGame 3.8.6.1 DesktopGL**; time-boxed legacy **`net48` + MonoGame 3.6.0.1625 DesktopGL** parity/rollback reference.
- Shared **`netstandard2.0` `UsagiEngine.Core`** with no MonoGame references.
- `Hardware.Info` system-information adapter and opt-in ImGui editor overlay on both hosts (shared UI + per-MonoGame-version adapters).
- Modern-host FM synthesis via `NukedOPL3Sharp` (separately linked, `LGPL-2.1-only`); legacy host uses a simple silent FM stub. The shared `IFmSynth` boundary is designed to remain OPNA-compatible.
- P4.1 spikes, P4.2 migration, P4.3 Hardware.Info/WMI replacement, P4.4 PC Speaker audio, P4.5 FM synthesis and P4.6 editor overlay are complete; next is P4.7 coupling cleanup with tests and no silent feature claims.

Technology choices remain subject to compatibility, licensing, architectural fit, and validation.

---

## Technology Stack

### Current implementation (Stage 2/P4 in progress)

- **Language:** C#
- **Frameworks:** SDK-style `UsagiEngine.Core` (`netstandard2.0`), `UsagiEngine.Platform` (`netstandard2.0;net48`), `UsagiEngine.Fm.Nuked` (`net10.0`), `UsagiEngine.Tools` (`netstandard2.0`, tools builds only), legacy host `4thof4th` (`net48`), modern host `4thof4th.Modern` (`net10.0`)
- **Game framework:** MonoGame DesktopGL — legacy `3.6.0.1625` via pinned SDK; modern `3.8.6.1` via NuGet packages
- **Toolchain:** `.NET SDK 10` for Core/Platform/modern host; `xbuild` + Mono 6.8 (Linux) / VS 2017 MSBuild (Windows) + pinned MonoGame 3.6 SDK for the legacy host
- **Content pipeline:** MonoGame Content Builder per host (9 runtime `.xnb` content assets each) + 1 runtime `runtime-audio` clip (`Content/audio/synth_clip.fmclip`) + 1 runtime map
- **Platform integrations:** Hardware.Info 110.0.0.1 on both hosts, shared PC Speaker mixer + MonoGame streaming audio, modern-only Nuked FM / legacy silent stub, Win32 keyboard LEDs and filesystem behind host interfaces with portable fallbacks
- **Tests/CI:** custom headless .NET Framework console runner (`./tests/run-tests.sh`), 150 tests; Hardware.Info adapter smoke (`tests/PlatformAdapterSmoke`) on `net10.0` and `net48`/Mono; modern Nuked FM golden runner (`tests/FmAdapterTests`); ImGui tools smoke (`tests/EditorToolsSmoke`) on `net10.0` and `net48`/Mono; GitHub Actions Linux CI workflow (`ubuntu-24.04`, Mono 6.8/xbuild, MonoGame 3.6 SDK)

### P4 stack status (in progress)

The following stacks and roles were selected for P4 (recorded 2026-12-29; see [docs/p4-migration-plan.md](docs/p4-migration-plan.md)):

- **Modern .NET and MonoGame** — primary `net10.0` + MonoGame `3.8.6.1` DesktopGL (`4thof4th.Modern`, NuGet restore + rebuilt content), plus time-boxed legacy `net48` + MonoGame `3.6.0.1625` DesktopGL (`4thof4th`) sharing `UsagiEngine.Core` (no MonoGame reference). Both hosts build in CI; legacy retains pinned MonoGame 3.6 SDK natives.
- **Hardware.Info** — implemented in `UsagiEngine.Platform` using pinned `110.0.0.1` (MIT, `netstandard2.0;net48`) on both hosts behind `ISystemInfoProvider`; selective BIOS/CPU/computer-system/memory refreshes, no application-owned WMI queries.
- **NukedOPL3Sharp** — implemented in P4.5 pinned at `1.3.1` (`LGPL-2.1-only`) on the modern `net10.0` host via separate dynamically linked `UsagiEngine.Fm.Nuked`; `NukedOPL3Sharp.dll` ships unmodified/separate with `LICENSES/LGPL-2.1.txt`, exact source zip in `third_party/`, build instructions and `RELINKING.md` only in modern archives. Legacy `net48` uses `StubFmSynth` and reports `synth_bgm` unavailable. `IFmSynth` stays OPNA-compatible for a future backend on both runtimes.
- **ImGui.NET** — implemented P4.6 with pinned `1.91.6.1` (`netstandard2.0`, MIT) for opt-in tools overlays on both hosts, shared `UsagiEngine.Tools` UI over `SceneEditorController`/`SceneEditorSession`, separate `UsagiEngine.MonoGame36`/`UsagiEngine.MonoGame38` renderer/input adapters, tools-only `cimgui`/notices and normal-build allowlist exclusion.
- **PC Speaker / shared mixer** — P4.4 implemented a dependency-free managed phase-accumulator square-wave renderer in Core with deterministic PCM/WAV tests and MonoGame `DynamicSoundEffectInstance` streaming on both hosts; Spice86 was not adopted.
- **Licensing posture:** Usagi's own code and commissioned artwork are Apache-2.0 (`LICENSE`/`NOTICE`). KI-17 owner decisions are recorded in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) and [docs/known-issues.md](docs/known-issues.md); KTEGAKI retention is a documented P1–P3 limitation to revisit in P4. `NukedOPL3Sharp` remains `LGPL-2.1-only` via unmodified separate-DLL dynamic linking only.

---

## Verification (current Stage 2/P3 baseline)

On Linux with Mono 6.8/`xbuild`:

```sh
# Headless test suite (150 tests)
./tests/run-tests.sh

# Hardware.Info adapter smoke on modern net10.0 and legacy net48/Mono
dotnet build tests/PlatformAdapterSmoke/PlatformAdapterSmoke.csproj -c Debug --nologo -v:q
dotnet tests/PlatformAdapterSmoke/bin/Debug/net10.0/PlatformAdapterSmoke.dll
mono tests/PlatformAdapterSmoke/bin/Debug/net48/PlatformAdapterSmoke.exe

# Modern-only Nuked FM adapter golden/scheduler tests
dotnet run --project tests/FmAdapterTests/FmAdapterTests.csproj -v:q

# Shared ImGui tools UI smoke on modern net10.0 and legacy net48/Mono
dotnet build tests/EditorToolsSmoke/EditorToolsSmoke.csproj -c Debug --nologo -v:q
dotnet tests/EditorToolsSmoke/bin/Debug/net10.0/EditorToolsSmoke.dll
mono tests/EditorToolsSmoke/bin/Debug/net48/EditorToolsSmoke.exe

# Debug / Release builds (Core + Platform first, then legacy MonoGame host)
dotnet build UsagiEngine.Core/UsagiEngine.Core.csproj -c Debug --nologo -v:q
dotnet build UsagiEngine.Core/UsagiEngine.Core.csproj -c Release --nologo -v:q
dotnet build UsagiEngine.Platform/UsagiEngine.Platform.csproj -c Debug --nologo -v:q
dotnet build UsagiEngine.Platform/UsagiEngine.Platform.csproj -c Release --nologo -v:q
xbuild 4thof4th.sln /nologo /verbosity:minimal /p:Configuration=Debug "/p:Platform=Any CPU"
xbuild 4thof4th.sln /nologo /verbosity:minimal /p:Configuration=Release "/p:Platform=Any CPU"

# Release output allowlist checks (legacy + modern hosts)
bash tools/verify-output.sh 4thof4th/bin/DesktopGL/AnyCPU/Debug legacy
bash tools/verify-output.sh 4thof4th/bin/DesktopGL/AnyCPU/Release legacy
dotnet build 4thof4th.Modern/4thof4th.Modern.csproj -c Debug --nologo -v:q
dotnet build 4thof4th.Modern/4thof4th.Modern.csproj -c Release --nologo -v:q
bash tools/verify-output.sh 4thof4th.Modern/bin/Debug/net10.0 modern
bash tools/verify-output.sh 4thof4th.Modern/bin/Release/net10.0 modern
dotnet publish 4thof4th.Modern/4thof4th.Modern.csproj -c Release -r linux-x64 --self-contained false --nologo -v:q
dotnet publish 4thof4th.Modern/4thof4th.Modern.csproj -c Release -r win-x64 --self-contained false --nologo -v:q
bash tools/verify-output.sh 4thof4th.Modern/bin/Release/net10.0/linux-x64/publish modern-linux
bash tools/verify-output.sh 4thof4th.Modern/bin/Release/net10.0/win-x64/publish modern-windows

# Opt-in tools editor builds (separate bin-tools outputs and *-tools-* archives)
dotnet build UsagiEngine.Tools/UsagiEngine.Tools.csproj -c Debug --nologo -v:q
xbuild 4thof4th.sln /nologo /verbosity:minimal /p:Configuration=Debug "/p:Platform=Any CPU" /p:UsagiTools=true
dotnet build 4thof4th.Modern/4thof4th.Modern.csproj -c Debug -p:UsagiTools=true --nologo -v:q
bash tools/verify-output.sh 4thof4th/bin-tools/DesktopGL/AnyCPU/Debug legacy-tools
bash tools/verify-output.sh 4thof4th.Modern/bin-tools/Debug/net10.0 modern-tools

# Build Release, publish modern per-RID normal/tools archives and package unsigned Windows/Linux archives
# (requires clean tree + v<version> tag)
tools/package-release.sh
```

Platform build prerequisites and test architecture are documented in [docs/dependencies.md](docs/dependencies.md) and [docs/testing.md](docs/testing.md). Tools editor usage/build/limits are documented in [docs/editor-tools.md](docs/editor-tools.md). Windows builds/tests use the same legacy solution with VS 2017 MSBuild and .NET Framework 4.8 (124/124 passed before later regression tests; Linux currently passes 150/150 headless tests, both adapter-smoke targets, 5/5 modern FM adapter tests and EditorToolsSmoke on both target frameworks). Version/tag policy and unsigned archive packaging are documented in [docs/releasing.md](docs/releasing.md); macOS remains explicitly unverified.

---

## Development Philosophy

The project follows a few principles:

1. **Understand before modifying.** Establish what the original code does before changing it.
2. **Preserve before modernising.** Keep historical behaviour and design decisions traceable.
3. **Validate before migrating.** Avoid large framework upgrades without a reproducible baseline.
4. **Prefer incremental changes.** Keep changes small enough to review and test.
5. **Treat AI as an engineering assistant.** Agents can research, analyse, plan, and implement, but their output still needs validation.
6. **Document decisions.** Record why a change was made, not just what changed.

---

## Repository Documentation

The project is accompanied by documentation intended to keep the modernisation process traceable:

- `architecture.md` — architecture and current-state audit.
- `dependencies.md` — original dependencies, candidate replacements and planned P4 stack.
- `known-issues.md` — known defects, unfinished features, and technical risks.
- `roadmap.md` — roadmap phases, validation gates and recorded owner decisions.
- `map-format.md` — versioned `USAGIMAP` v1 `.ubm` binary map format.
- `testing.md` — headless test architecture, coverage, commands and limitations.
- `dialogue.md` — dialogue/script grammar and completion rules.
- `intro.md` — intro phase timeline, skip and credits behaviour.
- `geometry.md` — render/collision circle policy, legacy toggle and viewport refresh.
- `player-projectiles.md` — player input semantics, life rules and projectile motion.
- `feature-support.md` — menu, scene-flag and placeholder support decisions.
- `content-manifest.md` — runtime/source/experimental asset classification and output allowlist.
- `audio-contract.md` — legacy note-sheet rules, `USAGIFM 1` clip format, channels and command policy.
- `editor-scope.md` — Structures editor field scope, document/session API and in-game host workflow.
- `editor-tools.md` — P4.6 opt-in `UsagiTools=true` builds, F10 overlay usage, safety/resource ownership, tools archives and unverified interactive limits.
- `release-candidate.md` — P3.5 release-candidate check results, limitations and open gates.
- `p4-migration-plan.md` — P4 owner decisions and dual-runtime migration plan (`netstandard2.0` Core, modern `net10.0` + MonoGame 3.8.6.1, time-boxed legacy `net48` + MonoGame 3.6). **P4.1–P4.6 complete; P4.7 next.**
- `p4-spikes.md` — P4.1 verified compatibility/license spike results and output-inventory notes.
- `releasing.md` — version identity (`Version.props`), tag/signing policy and per-OS archive packaging.
- `scene-loading.md` — scene-loading result contract, states and recovery.
- Root `LICENSE`, `NOTICE`, `THIRD_PARTY_NOTICES.md` and `LICENSES/` — project and third-party licensing texts and owner KI-17 decisions.

---

## Project Status

<badge color="warning">Early modernisation / experimental</badge>

UsagiEngineStrikes is an ongoing experiment. It is not currently a production-ready game engine, nor is the original game considered complete.

Its primary objective is to explore how a real legacy project can be analysed and modernised through a disciplined engineering process that incorporates AI-agentic workflows.

**Understand before modifying. Preserve before modernising.**

