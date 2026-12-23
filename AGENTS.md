# AGENTS.md

## Project

`4thof4th`: 2D prototype ("Usagi Engine"), C#, .NET Framework 4.5, MonoGame 3.x DesktopGL (exact original version unconfirmed; Stage 1 baseline uses 3.6.0.1625, see `docs/dependencies.md`).
Two projects: `4thof4th/` (game) and `ClassLibrary1/` (`Structures.dll`).
Goal: baseline on Windows, then a platform-independent build. Preserve behaviour and the retro/meta feel.

## Read first

`docs/architecture.md`, `docs/known-issues.md` (KI-xx), `docs/dependencies.md`, `docs/roadmap.md`.
Cite the KI number in commits.

## Where am I?

Repo root is the folder containing `4thof4th.sln`. Run commands from there.

    4thof4th.sln
    4thof4th/                  game (4thof4th.csproj, Program.cs)
      1_Class/                 menu, intro, scene loading, dialogue
      2_CharacterStructure/    player, enemy
      3_BulletStructure/       bullets, emitters
      4_GameStates/            state manager
      5_OtherEngines/          OS integration, audio
      6_Utils/                 collisions, textures
      Content/                 assets, Content.mgcb
      maps/                    .wiml maps
      Properties/, app.manifest, Icon.*
      doc (obsoleto e inutil)/ ignore
    ClassLibrary1/             Structures.dll (Structures.csproj, scene.cs)
      bin/, obj/               build output: never edit, copy or commit
    docs/                      audit

Check the OS and follow only that stage: Windows = Stage 1, Linux = Stage 2.
Sync through Git only.

## Stage 1: Windows VM (baseline)

No upgrades or refactors.

- Restore MonoGame 3.x DesktopGL content targets (Stage 1 baseline: 3.6.0.1625) and .NET 4.5 reference assemblies (see `dependencies.md`).
- Build `4thof4th.sln` with MSBuild. Try VS2015 (v14); if the solution or C# syntax needs v15, use VS2017 and say so.
- Ask the human to play: menu, intro, dialogue, battle, game over, fullscreen. Record results in `docs/baseline.md`.
- Export both `.wiml` maps to JSON with a small .NET 4.5 converter referencing `Structures.dll`. Include private fields. Commit originals and JSON.
- Only deserialize the two repository maps.
- Tag `baseline-windows`.

## Stage 2: Host (upgrade and port)

New branch, in this order:

1. Add characterization tests for map data, dialogue parsing and collisions.
2. Replace `BinaryFormatter` loading with the JSON maps (KI-03).
3. SDK-style projects, .NET 9+, MonoGame 3.8.x DesktopGL, `MonoGame.Content.Builder.Task`.
4. Put WMI, keyboard LEDs, user/file info and beeps behind interfaces (KI-04, KI-13). Keep Windows implementations; give Linux safe fallbacks.
5. Fix `maps\\...` paths with `Path.Combine`; check asset filename case.
6. Fix scene and dialogue defects (KI-05 to KI-07), one commit each.

## AI attribution

Every commit containing AI-assisted work ends with trailers, after a blank line:

    Assisted-by: OpenCode:<model-id> [analysis-tool]

| Trailer | Use | Who adds it |
| --- | --- | --- |
| `Assisted-by:` | AI helped write, fix or analyse the change | agent |
| `Generated-by:` | file or change is almost entirely AI output | agent, instead of `Assisted-by` |
| `Signed-off-by:` | legal certification of the contribution | human only |
| `Reviewed-by:`, `Tested-by:` | a person reviewed or ran it | human only |

- Use the real model ID of the session; if unknown, ask.
- List only analysis tools (e.g. Roslyn analyzers), not git, compilers or editors.
- Do not add `Co-authored-by:` for an AI.
- When squashing, keep every distinct `Assisted-by:` line.
- In PR descriptions, state what AI did and what a human verified.

## Rules

- Small changes; build and test after each.
- `Content/FX/VHS.fx` is GPL and unused: do not enable or copy it without asking.
- Do not add libraries, commit or push without asking.
- Report what you could not verify.
