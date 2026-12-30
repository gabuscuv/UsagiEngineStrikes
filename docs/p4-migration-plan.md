# P4 Dual-Runtime Migration Plan and Owner Decisions (In Progress — P4.6 Complete)

**Decision date:** 2026-12-29  
**Status:** **IN PROGRESS — `Stage2-P4` branch created; P4.1 spikes, P4.2a/b/c, P4.3, P4.4, P4.5 and P4.6 completed; next is P4.7.** `UsagiEngine.Core` (`netstandard2.0`), `UsagiEngine.Platform` (`netstandard2.0;net48`, Hardware.Info `110.0.0.1`), legacy `4thof4th` (`net48` + MonoGame 3.6) and modern `4thof4th.Modern` (`net10.0` + MonoGame 3.8.6.1) are building/tested with per-host allowlists. Verified spike evidence is in [p4-spikes.md](p4-spikes.md).

---

## 1. Owner decisions (locked)

| # | Topic | Decision |
|---|---|---|
| 1 | Legacy support lifetime | The MonoGame 3.6 host is a **time-boxed parity / rollback reference**, not the long-term shipping product. `net10.0` + MonoGame 3.8.6.1 is the primary product target. Legacy has an explicit retirement gate (section 8). |
| 2 | Legacy .NET Framework floor | Raise the legacy host from `v4.5` to **`.NET Framework 4.8`** **if the intended MonoGame 3.6 SDK still works on it** (verified in P4.1). If a MonoGame 3.6-on-4.8-specific issue appears, **`net472`** is the permitted fallback. Never fall back to `4.5` (it cannot consume `netstandard2.0`). |
| 3 | `UsagiEngine.Core` boundary | Keep `UsagiEngine.Core` as **`netstandard2.0` with zero `MonoGame.Framework` references** and zero LGPL code. Separate libraries compiled specifically against different MonoGame versions are acceptable and expected for rendering/input/audio-output/ImGui adapters. |
| 4 | Modern target | Confirm **`net10.0`** for the modern host. MonoGame 3.8.6.1's DesktopGL package targets `net8.0` and is NuGet-compatible with `net10.0`. .NET 8 LTS support ended in November 2026, while the .NET 10 SDK (`10.0.405`) is already installed on this machine. |
| 5 | Feature scope on hosts | Hardware info (4.3), FM audio (4.5) and the ImGui editor (4.6) are wanted on **both** hosts, subject to decision 1's time-box and the FM stub rule below. |
| 6 | FM backend split (Option B) | **Modern `net10.0` host:** `NukedOPL3Sharp` through a separate dynamically linked adapter. **Legacy `net48` host:** a **simple silent stub** (`StubFmSynth`), explicitly **not** a second FM synthesizer implementation. |
| 7 | Future OPNA compatibility | Keep the Core synth API usable by a future **OPNA (YM2608)** system on **both** runtimes without breaking callers: shared 4-op voice-patch model, note/pan control, `int` register addresses, capability flags, plain-array PCM buffers and optional extension interfaces. |
| 8 | License posture for Usagi code | Usagi's own code and commissioned project artwork are licensed under **Apache-2.0** (`LICENSE`/`NOTICE` added 2026-12-29). LGPL (`NukedOPL3Sharp` `LGPL-2.1-only`) is acceptable **only via compliant dynamic linking of an unmodified separate DLL**. KI-17 owner decisions are recorded in [known-issues.md](known-issues.md) and [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md), including the owner-accepted KTEGAKI P1–P3 limitation. |

Also confirmed earlier and unchanged: DesktopGL on Windows, Linux and macOS (1.5 decision); drop ClickOnce/signing metadata and ship per-OS archives with third-party notices (0.1 / 0.3 decisions). KI-02 version/tag mapping and unsigned archive packaging are defined in [releasing.md](releasing.md) and implemented by `tools/package-release.sh`; P4 must extend the per-host/per-configuration output allowlists while preserving that version/archive policy.

---

## 2. Verified NuGet package facts (checked 2026-12-29)

Metadata was checked from `api.nuget.org` nuspec/version endpoints and NuGet Gallery framework listings:

| Package / version | Package target framework(s) | License | Verified dependencies / notes |
|---|---|---|---|
| `MonoGame.Framework.DesktopGL` **3.6.0.1625** | `net40` (compatible with `net45`–`net48`) | Legacy package licenseUrl; verify bundled MS-PL/upstream notices | No package dependencies in nuspec; legacy native SDL2/OpenAL packaging still must be verified on `net48` and Mono 6.8. |
| `MonoGame.Framework.DesktopGL` **3.8.6.1** | **`net8.0`** (NuGet lists compatibility with `net9.0` and `net10.0`) | `MS-PL` | Depends on `MonoGame.Library.OpenAL` 1.24.3.4, `MonoGame.Library.SDL` 2.32.10.2 and `NVorbis` 0.10.4. Produces modern native runtime assets that do not match the legacy 26-file allowlist. MonoGame 3.8.6 recommends its new code-first Content Builder; classic `.mgcb` support via `MonoGame.Content.Builder.Task` must be verified in P4.1. |
| `Hardware.Info` **110.0.0.1** (and `110.0.0.1` meta-package; `101.1.1.1` also checked) | **`netstandard2.0`** | **`MIT`** | Depends on `Hardware.Info.Core` 110.0.0.1 and `System.Management` 8.0.0. `Hardware.Info.Core` adds `Microsoft.Extensions.Logging.Abstractions` 8.0.0, `Microsoft.Win32.Registry` 5.0.0 and `System.Diagnostics.PerformanceCounter` 8.0.0. `System.Management` 8.0.0 declares a `.NETFramework4.6.2` framework assembly plus a `netstandard2.0` group. |
| `ImGui.NET` **1.91.6.1** (also `1.89.9.4`) | `net6.0`, `net8.0`, and **`netstandard2.0`** | Verify ImGui.NET / Dear ImGui / cimgui notices in pinned package | `netstandard2.0` group depends on `System.Buffers` 4.5.1, `System.Numerics.Vectors` 4.5.0 and `System.Runtime.CompilerServices.Unsafe` 6.0.0. Supplies bindings + native `cimgui` assets, **not** a MonoGame 3.6 renderer. |
| `NukedOPL3Sharp` **1.0.0, 1.2.1, 1.3.1** (all published versions checked are `netstandard2.1` or newer) | **`netstandard2.1`**, `net8.0` and/or `net10.0` depending on version (`1.3.1` = `net10.0`, `net8.0`, `netstandard2.1`) | **`LGPL-2.1-only`** (not `-or-later`) | Copyright Stefan Hueg & nukeykt. `1.3.1` commit `c6171530c68403fa05ec659e155b8f382bb979d0`. **Cannot run on `net48`** (no `netstandard2.1` support on .NET Framework) and **cannot be referenced by a `netstandard2.0` project**. |

A `netstandard2.0` project cannot compile against `MonoGame.Framework.DesktopGL` 3.8.6.1 (`net8.0`-only assets). That is the technical reason `UsagiEngine.Core` must not reference `MonoGame.Framework`.

---

## 3. Planned target layout (two processes, never two MonoGame versions in one process)

```text
UsagiEngine.Core                  netstandard2.0
  NO MonoGame, NO Nuked, NO ImGui, NO direct WMI references.
  Map schema/reader/writer/loader, SceneEditorSession/SceneDocument, DialogueParser,
  CollisionGeometry, intro phase machine, player/projectile & battle simulation,
  scene state machines, FeatureSupport rules, audio contracts + USAGIFM 1 scheduler,
  IFmSynth + engine-owned FmPatch DTO, and host ports (IAudioOutput, ISystemInfoProvider, ...).

UsagiEngine.Platform              netstandard2.0 (or shared adapter source)
  Hardware.Info 110.0.0.1 -> ISystemInfoProvider with existing timeout/fallback policy;
  platform keyboard LED / user-info / desktop file shims behind interfaces.

UsagiEngine.MonoGame36            net48, MonoGame.Framework.DesktopGL 3.6.0.1625
  SpriteBatch/Texture2D/SpriteFont renderer, Keyboard/GamePad input snapshot adapter,
  content loader, DynamicSoundEffectInstance PCM sink, ImGui MonoGame 3.6 renderer +
  input capture (shared renderer/UI source with the 3.8 adapter, compiled per host).

UsagiEngine.MonoGame38            net10.0, MonoGame.Framework.DesktopGL 3.8.6.1
  Same adapter roles compiled against MonoGame 3.8.6.1 + ImGui editor overlay.

UsagiEngine.Fm.Nuked              net10.0 (modern-only optional/separate integration assembly)
  Apache-2.0 adapter wrapper implementing IFmSynth over unmodified NukedOPL3Sharp.dll.
  Public-API composition only; never referenced by UsagiEngine.Core.

Executables:
  4thof4th.Legacy                 net48   (MonoGame 3.6 DesktopGL, parity/rollback host)
  4thof4th                        net10.0 (MonoGame 3.8.6.1 DesktopGL, primary host)
```

Key rules:

- `MonoGame.Framework` 3.6 and 3.8.6.1 are **two separate executables/builds**, never loaded side-by-side into one process.
- Core never exposes `Texture2D`, `SpriteBatch`, `KeyboardState`, `GameTime` or `Microsoft.Xna.Framework.*` types in its public contracts. Core emits logical render commands (asset/sprite key, position, scale, rotation, tint, depth) or calls a narrow `IRenderer2D` owned by Core; each host maps logical assets to its own cached `Texture2D`/`SpriteFont` instances. Input crosses into Core as engine-owned snapshot structs; timing is an explicit elapsed-time (`TimeSpan`/seconds) parameter.
- Shared MonoGame renderer/input/ImGui code is **linked source compiled separately into `UsagiEngine.MonoGame36` and `UsagiEngine.MonoGame38`** (or a shared-project `.projitems` imported by both), with small conditional-compilation shims only for genuine 3.6 vs 3.8 API differences. Prebuilt third-party MonoGame renderer packages are avoided unless their exact assembly matches the target MonoGame version.
- Windows-specific WMI/`user32`/`Console.Beep` code stays in platform/host adapters behind interfaces, never in Core.

---

## 4. Feature-by-feature delivery plan on both hosts

### 4.3 Hardware information (`Hardware.Info` on both) — COMPLETED 2026-12-29
- Reference `Hardware.Info` **110.0.0.1** (`netstandard2.0`, MIT) from a shared platform adapter implementing the existing `ISystemInfoProvider`.
- Keep the existing timeout/fallback wrapper and `SystemInfoSnapshot` DTO validation; do **not** call `RefreshAll()` — refresh only BIOS, CPU, computer-system and memory data required by the intro.
- P4.1 must verify:
  - Windows `net48` assembly binding against framework `System.Management` (declared `net462` framework assembly in the 8.0.0 nuspec) with no runtime `FileLoadException`/version conflict.
  - Linux `net48`/Mono non-WMI (`/proc`, `/sys`, `/dev`) discovery without `System.Management` load failures, and Linux `net10.0` discovery.
  - Transitive dependency outputs (`Hardware.Info.Core.dll`, `Microsoft.Extensions.Logging.Abstractions.dll`, `Microsoft.Win32.Registry.dll`, `System.Diagnostics.PerformanceCounter.dll`, etc.) are explicitly listed in the new per-host output allowlists.
- Direct `System.Management` / `ManagementObjectSearcher` usage is removed from game/Core source once the migration lands.

### 4.4 PC Speaker audio — COMPLETED 2026-12-29
- The FM stub decision applies to **P4.5 FM synthesis**, not P4.4 PC Speaker synthesis. A pure C# PC Speaker renderer in `netstandard2.0` Core producing PCM can run on both hosts through `IAudioOutput` (`DynamicSoundEffectInstance` is available in both MonoGame 3.6 and 3.8). Whether the legacy host uses full PC Speaker PCM or keeps minimal fallback there can be confirmed during 4.4 parity testing; the legacy 32 Hz beep contract must be honored wherever software beeper playback is enabled.
- Implemented on both hosts with a managed phase-accumulator square-wave renderer (no Spice86 dependency), fixed 44.1 kHz stereo mixer, headroom/clamping, bounded pending replacement, MonoGame `DynamicSoundEffectInstance` host output and lifecycle cancellation. 8 deterministic tests (138 total) pass; live listening/OS audio-device smoke remains pending.

### 4.5 FM audio (Option B: Nuked on modern, silent stub on legacy) — COMPLETED 2026-12-29

**Implementation status:** Core `IFmSynth`/`FmPatch`/`StubFmSynth`, `FmClipScheduler` and `FmClipAssetLoader` implemented; modern `UsagiEngine.Fm.Nuked`/`NukedOPL3Sharp` 1.3.1 installed and verified with deterministic golden PCM/stereo/loop/4-op tests; legacy host uses `StubFmSynth` only and host-aware FeatureSupport reports it. Runtime `Content/audio/synth_clip.fmclip` is packaged as `runtime-audio`; modern archives include LGPL text/source/build/relink materials while legacy archives exclude Nuked. 8 Core FM tests (146 total) + 5 modern `FmAdapterTests` pass; live listening remains unverified.

- **Modern `net10.0` host:**
  - `UsagiEngine.Fm.Nuked` (or a dedicated class folder inside the modern host assembly, kept separate from Core) wraps `NukedOPL3Sharp` **1.3.1** behind `IFmSynth`.
  - The `NukedOPL3Sharp.dll` file shipped in archives is **unmodified** (official upstream package DLL or an untouched build of the exact pinned commit), dynamically linked, never ILMerged/embedded into the game exe, and never statically compiled into Core.
  - `USAGIFM 1` sample-timed scheduling, voice/channel mapping, looping, volume and stop/retrigger policies run in Core's scheduler; the chip adapter handles register writes and renders stereo PCM into the shared mixer/output (`DynamicSoundEffectInstance`).
  - `synth_bgm` becomes a supported runtime feature **only on the modern host** once adapter loading, clip validation, PCM output and listening/golden tests pass.

- **Legacy `net48` host — `StubFmSynth` only:**
  - Implements `IFmSynth` with `IsAvailable = false` and `Capabilities = SynthCapabilities.None`.
  - `Reset`, `SetPatch`, `NoteOn`, `NoteOff` and `WriteRegister` are safe no-ops (null-safe on patches, no background threads, no timers, no allocation-heavy work).
  - `Render` zero-fills the output slice (or returns cleanly if the host skips audio submission when `IsAvailable == false`); it never throws, blocks or opens audio devices itself.
  - `Dispose` is an idempotent no-op.
  - **Feature honesty (P3.1 policy):** `FeatureSupport` is driven by **host-supplied capabilities**, not one static global list. On the legacy host, `synth_bgm` stays **unavailable/supported=false** and emits a clear diagnostic such as: `synth_bgm unavailable on legacy MonoGame 3.6 host: FM synthesis stubbed (silent) for parity/rollback host.` The game never claims FM music is playing.

### 4.6 ImGui Structures editor on both hosts — COMPLETED 2026-12-29
- **Implemented:** `UsagiEngine.Tools` (`netstandard2.0`, `ImGui.NET` **1.91.6.1**) contains one shared ImGui panel/controller layer over Core `SceneEditorController`/`SceneEditorSession`/`SceneDocument`. The per-host adapters are compiled into the host libraries from `UsagiEngine.MonoGame36/ImGuiHostAdapter.cs` (MonoGame 3.6 `net48`) and `UsagiEngine.MonoGame38/ImGuiHostAdapter.cs` (MonoGame 3.8.6.1 `net10.0`), with no prebuilt MonoGame renderer package.
- **Implemented:** explicit `UsagiTools=true` opt-in builds use separate `bin-tools/` outputs; normal player builds exclude `USAGI_TOOLS` source blocks, `UsagiEngine.Tools.dll`, `ImGui.NET.dll` and native `cimgui`. `tools/verify-output.sh` has `legacy-tools`, `modern-tools` and `modern-<os>-tools` profiles that allow/reject the correct sets; package-release emits separate `*-tools-*` / `*-legacy-tools-*` archives containing ImGui.NET/Dear ImGui/cimgui MIT texts and `docs/editor-tools.md`, while normal archives contain none.
- **Implemented:** F10 overlay toggle, pause/input isolation while open, edit/preview cloned snapshot modes, every safe-schema property, nullable typed enemy collections, content-root asset picker, validation-blocked Save/Save As, dirty-close confirmation, atomic `.ubm` save + `.bak`, protected-fixture refusal, transactional Reload, side-effect-free dialogue preview and host background texture preview. Renderers draw after the scene, disable `imgui.ini` output, save/restore viewport/scissor/rasterizer/blend/depth/sampler state, rebuild resources on `DeviceReset`, and dispose input/context/font/preview/effect/state resources during shutdown.
- **Validation:** 150 headless tests (including controller preview/asset/dialog/reload, tooling wiring and runtime debug/player/status/map-replacement hooks), `EditorToolsSmoke` on `net10.0` and `net48`/Mono, tools Debug/Release builds and allowlists, and local archive checks pass. Interactive GPU/input/resize/fullscreen/DPI behavior and Windows/macOS tools runtime remain unverified and are documented as open manual validation.
- Standalone editor host remains optional and post-MVP, reusing the exact same controller/session/UI code. See [editor-tools.md](editor-tools.md) and [editor-scope.md](editor-scope.md).

---

## 5. OPNA-ready `IFmSynth` boundary (for future YM2608 support on both runtimes)

The interface lives in `UsagiEngine.Core` (`netstandard2.0`, pure C#, Apache-2.0). It uses no `Span<T>` (keeping `netstandard2.0` free of `System.Memory` plumbing for this boundary), no Nuked types and no MonoGame types:

```csharp
[Flags]
public enum SynthCapabilities
{
    None = 0,
    Patches = 1,       // SetPatch + NoteOn/NoteOff voice-level control
    RawRegisters = 2,  // WriteRegister transport supported
    Panning = 4        // Per-channel stereo panning supported
}

public interface IFmSynth : IDisposable
{
    int SampleRate { get; }
    SynthCapabilities Capabilities { get; }
    bool IsAvailable { get; }

    void Reset();
    void SetPatch(int channel, FmPatch patch);      // engine-owned 4-operator patch DTO
    void NoteOn(int channel, double frequencyHz, byte velocity, int panPercent);
    void NoteOff(int channel);
    void WriteRegister(int address, byte value);    // int covers OPNA bank offsets >= 0x100

    void Render(float[] left, float[] right, int offset, int count);
}
```

Design rationale:

- **4-operator `FmPatch`:** both OPL3 4-op mode and OPNA FM voices use up to four operators. `FmPatch` is an engine-owned data model (operator multipliers, total levels, envelope rates, sustain level/waveform, algorithm, feedback, stereo flags), never Nuked's internal patch struct.
- **`int address` in `WriteRegister`:** OPL3 addresses fit in a byte, but OPNA bank 1 uses offsets such as `0x100–0x1B6` (and additional SSG/rhythm/ADPCM registers below `0x2D`/`0x1C`). Using `int` avoids changing signatures for OPNA.
- **Capability checks instead of type checks:** `USAGIFM 1` commands that require `RawRegisters` check `Capabilities` and emit a diagnostic/skip cleanly when unsupported rather than crashing or silently pretending. `StubFmSynth` has `Capabilities.None`.
- **Optional OPNA extension interfaces:** base `IFmSynth` stays stable. A future OPNA backend can implement `IFmSynth` directly on both `net48` and `net10.0` (pure C# `netstandard2.0` core or shared source compiled per host) and expose `IOpnaSynth : IFmSynth` for SSG channel writes, rhythm/ADPCM channel control or timer status only to callers that opt in. PCM still flows through the same Core mixer / `IAudioOutput` (`DynamicSoundEffectInstance`) on both MonoGame 3.6 and 3.8.

**Format caveat (`USAGIFM 1` vs OPNA):** `USAGIFM 1` v1 currently defines OPL3-style register-pair patches (`regHex:valueHex`) and 18 voices. Those numeric OPL3 register addresses must **not** be blindly replayed into a YM2608 register file. Two clean paths keep API compatibility while respecting hardware differences:
1. Convert OPL3 register patches into the engine-owned 4-op `FmPatch` model and drive OPNA through `SetPatch`/`NoteOn`/`NoteOff` (approximate cross-chip playback), or
2. Introduce a versioned, chip-tagged clip format (e.g. an explicit `chip`/`USAGIFM 2` extension or dedicated OPNA format) for native OPNA register/SSG/ADPCM compositions, fed to `IOpnaSynth`/`WriteRegister`. The Core playback/mixer/host-output APIs stay unchanged either way.

---

## 6. Apache-2.0 + LGPL-2.1-only policy (NukedOPL3Sharp)

**Scope of this section:** engineering rules for combining Usagi's Apache-2.0 code with `NukedOPL3Sharp` `LGPL-2.1-only`. This is not formal legal advice; KI-17 owner license/notice decisions were recorded on 2026-12-29 for P1–P3, while legal review of future P4 dependencies remains part of the package gate. Note that Nuked's license is **`LGPL-2.1-only`**, so it **cannot** be upgraded to LGPL-3.0 (which is broadly compatible with Apache-2.0). Compliance therefore relies on **LGPL-2.1 Sections 5–6** (works that use the Library via dynamic linking).

### Allowed
- Shipping `NukedOPL3Sharp.dll` as an **unmodified, separate file** dynamically loaded by the `net10.0` host, called through its public API by an Apache-2.0 adapter wrapper using composition.
- Keeping `UsagiEngine.Core` 100% free of Nuked source, binaries and NuGet dependencies so Core remains cleanly redistributable under Apache-2.0 on its own.

### Forbidden
- Copying Nuked `.cs` files into `UsagiEngine.Core` or compiling its source statically into Core/game libraries.
- Merging/embedding `NukedOPL3Sharp.dll` into `4thof4th.exe` or `UsagiEngine.Core.dll` (e.g., ILMerge, Costura.Fody embedding) in a way that breaks separate replacement/relinking.
- Modifying Nuked source and distributing it under Apache-2.0 or closed terms (modifications and derivative chip files must stay `LGPL-2.1-only`, with source provided and reverse engineering/debugging permitted under §6(d)).
- Relicensing Nuked code under Apache-2.0, or placing EULA/license terms on the combined distribution that prohibit modification/reverse engineering of the LGPL component.

### Required packaging contents for any archive containing `NukedOPL3Sharp.dll`
1. Project `LICENSE` (Apache-2.0) clearly scoped to Usagi Engine's own code.
2. `THIRD_PARTY_NOTICES.md` entry stating `NukedOPL3Sharp` (version, commit, copyright Stefan Hueg & nukeykt) is **`LGPL-2.1-only`**, dynamically linked as a separate unmodified component, and **not** covered by the project's Apache-2.0 license.
3. Full license text at `LICENSES/LGPL-2.1.txt`.
4. Corresponding source + build/relink package:
   - `third_party/NukedOPL3Sharp-<commit>-source.zip` containing the exact corresponding source for the shipped binary plus build instructions, and
   - `RELINKING.md` explaining that users may replace `NukedOPL3Sharp.dll` with an interface-compatible modified build (and any binding redirect considerations).
5. Only modern archives/tools configurations that actually load Nuked include it; Core packages and the legacy `net48` archive do not ship `NukedOPL3Sharp.dll` at all.

`Hardware.Info` (`MIT`), `ImGui.NET` / `cimgui` / Dear ImGui notices (`LICENSES/ImGui.NET-MIT.txt`, `LICENSES/Dear-ImGui-MIT.txt`, `LICENSES/cimgui-MIT.txt`, tools archives only), MonoGame `MS-PL` and native library notices are now recorded in third-party notices and per-host archive manifests. Root `LICENSE`/`NOTICE`, current `LICENSES/` texts and KI-17 owner decisions (including the retained KTEGAKI limitation to revisit in P4) are recorded in the repository; any P4 package graph still requires its own license/notices review before shipping.

---

## 7. Content pipeline, packaging and test strategy per host

- **Separate content outputs per host.** Rebuild `.xnb` assets with the matching MonoGame version rather than assuming 2017 `.xnb` outputs behave identically (MonoGame 3.8.6 explicitly changed SpriteFont spacing handling). P4.1 verifies both `MonoGame.Content.Builder.Task` (`.mgcb`) and MonoGame 3.8.6's recommended code-first Content Builder.
- **Per-host manifests and output allowlists.** The current `4thof4th/content-manifest.txt` + `tools/verify-output.sh` 26-file profile describes only the legacy MonoGame 3.x build. P4.2 must define explicit expected file sets for:
  - Legacy `net48` runtime archive (MonoGame 3.6 natives, no Nuked; `cimgui` only in tools builds; Hardware.Info transitive DLLs as verified).
  - Modern `net10.0` runtime archive (MonoGame 3.8.6.1 NuGet native runtimes, `NVorbis`, `Hardware.Info` graph; `NukedOPL3Sharp.dll` + LGPL notices/source only where FM is enabled).
  - Modern/legacy **tools** configurations including `ImGui.NET`, `cimgui` native assets and editor dependencies. Normal player builds exclude editor assemblies/native `cimgui` per `editor-scope.md`.
- **Tests.** Migrate the headless test suite to exercise `UsagiEngine.Core` directly on .NET 10, while also building/running compatibility checks against `net48` (Mono on Linux and .NET Framework 4.8 on Windows). Golden PCM/scheduler tests verify the modern Nuked adapter (deterministic settings pinned); the legacy `StubFmSynth` gets explicit tests for no-throw, silence output, `IsAvailable=false` and truthful `FeatureSupport` diagnostics. Interactive OS smoke is required on both executables before any parity claim; legacy smoke is only required for its time-boxed lifetime.

---

## 8. Legacy time-box and retirement gate

Legacy `net48` + MonoGame 3.6 is maintained **only until the retirement criteria below are met and signed off by the owner**:

1. Modern `net10.0` + MonoGame 3.8.6.1 build passes the full automated Core test suite and golden/scheduler audio tests.
2. Interactive smoke passes on Windows, Linux and macOS on the modern executable (intro, menu, dialogue, battle, Game Over, audio playback, Hardware.Info/fallback and tools editor overlay).
3. Modern-host P4.3, P4.4, P4.5, P4.6 and P4.7 targets are implemented and validated (legacy FM stub is documented and excluded from modern parity requirements).
4. Owner explicitly approves retiring the legacy projects, MonoGame 3.6 native binaries and legacy allowlist profiles (and removes them in a dedicated cleanup commit rather than leaving dead build paths).

---

## 9. Execution sequence (P4 branch started)

**Status 2026-12-29:** `Stage2-P4` was created from `main` (`3b15194`, `v0.2.0-rc.2`). P4.1 spikes ran in isolation on Linux with .NET SDK 10.0.405/Mono 6.8: MonoGame 3.8.6.1 `net10.0` build/reflection and 9-asset `.mgcb` rebuild passed; MonoGame 3.6.0.1625 `net48` compile/reflection passed (NuGet has no native libs; keep SDK natives); Hardware.Info 110.0.0.1 live Linux CPU/memory worked on `net48`/Mono and `net10.0`; ImGui.NET 1.91.6.1 native context worked on both; NukedOPL3Sharp 1.3.1 rendered non-zero PCM on `net10.0`. Exact evidence/limitations: [p4-spikes.md](p4-spikes.md). Windows/macOS interactive runtime, Windows WMI binding and device audio output remain follow-ups; production projects are unchanged until P4.2.

1. **Branch created:** `Stage2-P4` from `main` (`3b15194`, `v0.2.0-rc.2`).
2. **P4.1 spikes (completed 2026-12-29, isolated from production runtime):**
   - Spike `net48` + `MonoGame.Framework.DesktopGL 3.6.0.1625` (SDK-style or PackageReference conversion without `MonoGameInstallDirectory` HintPaths): build on Mono 6.8 and Windows .NET 4.8; verify startup/graphics init, SDL2/OpenAL native loading, loading of the 9 content `.xnb` assets, and `DynamicSoundEffectInstance`. If `net48` fails specifically due to 4.8-vs-MonoGame-3.6 behavior, test `net472` (never `4.5`).
   - Spike `net10.0` + `MonoGame.Framework.DesktopGL 3.8.6.1`: window/graphics init, content build (`.mgcb` task vs code-first Content Builder), rebuilt SpriteFont rendering and `DynamicSoundEffectInstance` PCM output.
   - Spike `Hardware.Info 110.0.0.1` on `net48` and `net10.0` (Windows `System.Management` resolution and Linux Mono `/proc`/`/sys` paths).
   - Spike `ImGui.NET 1.91.6.1` on `net48`/Mono and `net10.0`, including native `cimgui` RID loading and a minimal custom MonoGame renderer compiled separately against 3.6 and 3.8.6.1.
   - Spike `NukedOPL3Sharp 1.3.1` on `net10.0` only: `USAGIFM 1` register/note drive, deterministic PCM render, `DynamicSoundEffectInstance` streaming, exact dependency/output file inventory and corresponding-source packaging format. Record all licenses and verify archive contents.
   - Commit verified P4.1 version matrix and update `docs/dependencies.md`/`THIRD_PARTY_NOTICES.md` with actual resolved graphs.
3. **P4.2 in reversible steps (each independently buildable and test-green):**
   - **P4.2a (COMPLETED 2026-12-29):** created SDK-style `UsagiEngine.Core` (`netstandard2.0`) with the map DTO/format/reader/writer/loader, `SceneDocument`/`SceneEditorSession`/`SceneEnemyEntry`, `DialogueParser`, `FeatureSupport`, `RetroAudioContract`, `GamePaths` and `CollisionGeometry` (with engine-owned `FloatPoint`, no MonoGame reference). Legacy `Structures` is now a net45 fixture/tool facade compiling linked Core data/schema sources and keeping `AssemblyVersion 1.0.0.0` for preserved `.wiml` fixture tests/tools; `4thof4th` was raised to `net48` and references `UsagiEngine.Core.dll` (plus netstandard facade), removing its direct `Structures` project reference. Game output/allowlist/archive scripts now package `UsagiEngine.Core.dll`; Debug/Release builds, 128 tests and output allowlists pass. The remaining `4thof4th`/MonoGame coupling stays for P4.2b/c.
   - **P4.2b (COMPLETED 2026-12-29):** added Core `EnginePorts.cs` (`RenderColor`, `SpriteDrawCommand`, `TextDrawCommand`, `IRenderer2D` input/audio ports with `IAudioOutput`), `PlayerSimulation.cs` (`PlayerInputSnapshot`, player movement/jump/cooldown state machine), `ProjectileSimulation.cs` (`OrbitingProjectileSimulation`, `PlayerBulletSimulation`), and moved pure platform boundary services (`HostServices.cs`: interfaces, `SystemInfoSnapshot`, loaders/formatters, fallback providers, desktop files, note validation, legacy beep service) into Core. `Player`, `BulletGeneric`, `PlayerBullet` now delegate motion/firing logic to Core while preserving MonoGame drawing/Audio wrappers; all 128 tests, Debug/Release builds and allowlists pass. Scene/UI presentation state (Intro/Menu/Dialog/GameStateManager rendering and host input capture) remains intentionally in the legacy host assembly for P4.2c/P4.7.
   - **P4.2c (COMPLETED 2026-12-29, with WMI/Hardware.Info deferred to P4.3):** added `4thof4th.Modern/4thof4th.Modern.csproj` (`net10.0`, `MonoGame.Framework.DesktopGL` 3.8.6.1, `MonoGame.Content.Builder.Task`/`dotnet-mgcb` 3.8.6.1 via project tool manifest, `UsagiEngine.Core` project reference, shared game source compile links, dedicated `Content` mirror with all 9 runtime assets rebuilt as 3.8.6.1 `.xnb`, linked `maps/scenetest.ubm`); legacy `4thof4th` remains the pinned `net48` + MonoGame 3.6 SDK parity host. Added explicit `legacy|modern` profiles to `tools/verify-output.sh` (modern profile includes .NET 10 host files, framework/NVorbis/Platform transitive outputs, package runtimes and rebuilt content/map; legacy profile updated for `UsagiEngine.Core.dll`). CI now runs the 128-test suite, legacy Debug/Release builds/allowlists and modern `net10.0` Debug/Release builds/allowlists. Modern host uses NuGet package restore only (no machine-wide MonoGame install); legacy host retains the pinned MonoGame 3.6 SDK installer requirement until retirement. Direct `System.Management`/WMI remains in the host temporarily via `System.Management` 8.0.0 package; replacing it with `Hardware.Info` behind `ISystemInfoProvider` is the next P4.3 step. Modern host interactive window/GPU/audio smoke is not run in this headless environment.
4. **P4.3 (COMPLETED 2026-12-29):** added shared `UsagiEngine.Platform` (`netstandard2.0;net48`) with pinned `Hardware.Info` `110.0.0.1` implementing `ISystemInfoProvider`; selective BIOS/CPU (percent/perf-counter sampling disabled)/computer-system/memory refreshes (never a full refresh); pure Core `SystemInfoHardwareMapper` with deterministic multi-device selection and invalid/missing data normalization; removed legacy direct `System.Management`/`ManagementObjectSearcher` source and direct references; added Hardware.Info on all platforms behind existing timeout/fallback policy; updated per-host allowlists/archives/CI; added `PlatformAdapterSmoke` (`net10.0` + `net48`/Mono Linux pass), 3 platform tests (131 total) and MIT notices/license texts. Windows WMI binding/interactive smoke remain unverified.
5. **P4 archive packaging follow-up (COMPLETED 2026-12-29):** primary `windows`/`linux` CI archives now package modern `net10.0` per-RID publish outputs (Linux has ELF `4thof4th` and root Linux natives; Windows has `4thof4th.exe` and Windows natives; both framework-dependent on .NET 10), with legacy `net48` Mono builds under explicit `-legacy-<os>` names. Added `modern-<os>` allowlist profiles and publish checks to CI; corrected the misleading legacy Mono Linux artifact.
6. **P4.4 (COMPLETED 2026-12-29):** added Core `PcSpeakerSequence`/`PcSpeakerSynth`, three-channel `SharedAudioMixer`, deterministic `PcmAudioConverter` and pull-driven `SharedRetroAudioService`; both hosts use `MonoGameAudioOutput`/`MonoGameRetroAudioService` over `DynamicSoundEffectInstance` with preallocated 512-frame blocks. Removed `Console.Beep` and per-request threads; added volume/mute, bounded latest-wins replacement, failure containment, screen-change/exit stop/shutdown, WAV/headroom/rest tests and source guard (8 new tests, 138 total). No new third-party dependency. Live OS listening/device latency and `beep_bgm` scene loading remain open.
7. **P4.5 (COMPLETED 2026-12-29):** added Core `IFmSynth`/`FmPatch`/`StubFmSynth`, USAGIFM patch retention/translation, sample-accurate `FmClipScheduler` (loops/voice reuse/raw-register capability checks), `FmClipAssetLoader` and `synth_bgm` scene playback/diagnostics; added modern-only `UsagiEngine.Fm.Nuked` adapter over pinned unmodified `NukedOPL3Sharp` 1.3.1 with separate DLL, plus legacy silent stub and host-aware FeatureSupport. Added runtime `synth_clip.fmclip`/manifest support, modern allowlist/packaging for Nuked + LGPL/source/build/relink, and 8 Core + 5 modern adapter tests (146 headless total). Live listening remains unverified.
8. **P4.6 (COMPLETED 2026-12-29):** added `UsagiEngine.Tools` shared ImGui panels/controller helpers (`SceneEditorController` in Core), per-host `UsagiEngine.MonoGame36`/`UsagiEngine.MonoGame38` renderer/input adapters, `UsagiTools=true` opt-in builds with separate `bin-tools/` outputs, F10 pause/input-isolated edit/preview overlay with all safe-schema fields, asset picker, dirty-close modal, validation-blocked atomic save/backup, transactional reload, dialogue/background preview and complete state/resource cleanup. Added ImGui.NET/Dear ImGui/cimgui MIT license texts/notices, tools allowlist profiles, tools archive packaging, `EditorToolsSmoke` on `net10.0` + `net48`/Mono, 2 headless tests (148 total) and docs; the 2026-12-30 follow-up adds the Runtime Debug panel replacing legacy sceneLoader debug fields, player/game-status overrides, validated map loading into the active game screen and 2 more tests (150 total). Interactive GPU/input/DPI and Windows/macOS tools runtime remain unverified.
9. **P4.7 (NEXT):** reduce architectural coupling after behavioral parity (constructor injection, remaining simulation/render separation, immutable DTO cleanup, centralized display/viewport state and dead-template removal).

P4.6 is complete; P4.7 remains planned. Unimplemented feature behavior remains as documented in [feature-support.md](feature-support.md).
