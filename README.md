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

The original codebase is an early prototype/pre-alpha project.

The current implementation contains:

- A C# executable project and a separate structures library.
- MonoGame/XNA-style game APIs.
- A stack-based game-state manager.
- Menu, intro, dialogue, and basic battle states.
- Binary map loading.
- Player and projectile logic.
- Pixel-based collision utilities.
- Windows-specific system-information and hardware interactions.
- Retro audio functionality.

The original codebase targets .NET Framework 4.5 and uses a legacy MonoGame 3.x toolchain. The repository does not record the exact original MonoGame version; the Stage 1 Windows baseline uses MonoGame SDK 3.6.0.1625 (see [docs/dependencies.md](docs/dependencies.md)).

**Important:** The initial assessment is based on static source inspection and build attempts. The original game has not yet been successfully built and executed in the current audit environment. Its runtime behaviour therefore still needs to be validated.

---

## Architecture and Technical Findings

The initial review identified several areas that require attention before substantial modernisation.

| Area | Initial finding |
|---|---|
| Build system | Legacy Visual Studio solution and MonoGame content pipeline |
| Runtime | Synchronous game loop and state transitions |
| Persistence | BinaryFormatter-based map loading |
| Platform integration | Windows-specific WMI and Win32 functionality |
| Audio | Legacy PC-speaker-style audio implementation |
| Resource management | Areas requiring lifecycle and ownership review |
| Gameplay | Partially implemented character and projectile systems |
| Testing | No automated test suite or CI pipeline |

These findings are the starting point for the modernisation roadmap, not a claim that every original design choice must be discarded.

---

## Modernisation Roadmap

The roadmap prioritises understanding and stabilising the original project before introducing major changes.

### Phase 0 — Baseline and project understanding

- [x] Initial architecture and current-state audit.
- [x] Initial dependency inventory.
- [x] Initial modernisation roadmap.
- [ ] Reproduce the original build environment.
- [ ] Establish a known-good baseline.
- [ ] Identify and document original gameplay behaviour.
- [ ] Review existing assets and licensing.

### Phase 1 — Safety and stability

- Replace unsafe serialization with a safer map format.
- Improve scene-loading error handling.
- Review entity collection mutation and object lifecycles.
- Improve dialogue parsing and bounds handling.
- Define platform-specific integration boundaries.
- Establish automated tests for core logic.

### Phase 2 — Gameplay correctness

- Review input handling and game-loop behaviour.
- Validate collision and projectile logic.
- Improve timing and update behaviour.
- Resolve known gameplay issues.
- Separate unfinished features from confirmed defects.

### Phase 3 — Engine capabilities

- Define a coherent audio abstraction.
- Review the original PC-speaker implementation.
- Evaluate OPL3-style audio emulation.
- Establish the scope of a potential editor.
- Evaluate an ImGui-based tooling approach.

### Phase 4 — Modernisation

- Evaluate migration to a modern .NET target.
- Evaluate a newer MonoGame version.
- Introduce hardware-information abstractions.
- Evaluate modern audio and editor integrations.
- Improve build automation and development workflows.

Technology choices remain subject to compatibility, licensing, architectural fit, and validation.

---

## Technology Stack

### Original implementation

- **Language:** C#
- **Framework:** .NET Framework 4.5
- **Game framework:** MonoGame 3.x / XNA-style APIs (exact original version not recorded; Stage 1 baseline toolchain is 3.6.0.1625 — see [docs/dependencies.md](docs/dependencies.md))
- **IDE/toolchain:** Visual Studio 2017-era solution and MSBuild
- **Content pipeline:** MonoGame Content Builder
- **Platform integrations:** WMI, Win32, filesystem, and Console.Beep

### Candidate technologies

The following are not current dependencies of the P3 code. For P4, the owner has selected target stacks and delivery roles (recorded 2026-12-29, **planned only — not implemented**; see [docs/p4-migration-plan.md](docs/p4-migration-plan.md)):

- **Modern .NET and MonoGame** — selected modern target `net10.0` + MonoGame `3.8.6.1` DesktopGL, plus time-boxed legacy `net48` + MonoGame `3.6.0.1625` DesktopGL sharing a `netstandard2.0` `UsagiEngine.Core` (no MonoGame reference).
- **Hardware.Info** — selected system-information abstraction (`110.0.0.1` candidate, MIT, `netstandard2.0`) on both hosts behind `ISystemInfoProvider`.
- **NukedOPL3Sharp** — selected OPL3-like FM chip (`1.3.1` candidate, `LGPL-2.1-only`) on the modern `net10.0` host via a separate dynamically linked adapter; legacy `net48` host uses a silent FM stub and reports `synth_bgm` unavailable. `IFmSynth` is designed to stay OPNA-compatible for a future backend on both runtimes.
- **ImGui.NET** — selected editor binding (candidate `1.91.6.1` with `netstandard2.0` target) for dev/tools overlays on both hosts, with shared editor UI and separate per-MonoGame-version renderers.
- **Spice86 components / Spice86.Audio** — earlier PC Speaker/PIT/mixer research candidates; P4.4 prefers a managed square-wave renderer with MonoGame `DynamicSoundEffectInstance` streaming where equivalent, verified in P4.1.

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
- `dependencies.md` — original dependencies and candidate replacements.
- `known-issues.md` — known defects, unfinished features, and technical risks.
- `roadmap.md` — planned modernisation phases and priorities.
- `dialogue.md` — dialogue/script grammar and completion rules.
- `intro.md` — intro phase timeline, skip and credits behaviour.
- `geometry.md` — render/collision circle policy, legacy toggle and viewport refresh.
- `player-projectiles.md` — player input semantics, life rules and projectile motion.
- `feature-support.md` — menu, scene-flag and placeholder support decisions.
- `content-manifest.md` — runtime/source/experimental asset classification and output allowlist.
- `audio-contract.md` — legacy note-sheet rules, `USAGIFM 1` clip format, channels and command policy.
- `editor-scope.md` — Structures editor field scope, document/session API and in-game host workflow.
- `release-candidate.md` — P3.5 release-candidate check results, limitations and open gates.
- `p4-migration-plan.md` — P4 owner decisions and dual-runtime migration plan (`netstandard2.0` Core, modern `net10.0` + MonoGame 3.8.6.1, time-boxed legacy `net48` + MonoGame 3.6). **Planned only, not implemented.**
- `scene-loading.md` — scene-loading result contract, states and recovery.

---

## Project Status

<badge color="warning">Early modernisation / experimental</badge>

UsagiEngineStrikes is an ongoing experiment. It is not currently a production-ready game engine, nor is the original game considered complete.

Its primary objective is to explore how a real legacy project can be analysed and modernised through a disciplined engineering process that incorporates AI-agentic workflows.

**Understand before modifying. Preserve before modernising.**

