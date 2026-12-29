# Retro Audio Content and Behavior Contract (P3.3 / KI-14)

**Status:** Contract and validators implemented on 2026-12-29 (`UsagiEngine.Core/AudioContract.cs`); software PC Speaker playback/mixer implemented in P4.4. FM synthesis remains roadmap 4.5 work.

## 1. Legacy note-sheet semantics (`int[,]`)

The existing `int[,]` sheets use two columns: **frequency in Hz**, **duration in milliseconds**.

| Rule | Value / behavior |
|---|---|
| Frequency range | `1..32767 Hz` inclusive (KHz boundaries rejected) |
| Duration range | `1..60000 ms` inclusive per row |
| Maximum rows | `1024` |
| Maximum total sheet duration | `300000 ms` |
| Rests | Not representable in the legacy `int[,]` format; `0 Hz` is invalid. Future clips represent silence via note-off / sample-timed events. |
| Legacy 32 Hz beep | **Preserved** as valid contract input (`_us_beep` = `{32, 32}`); software PC Speaker synthesis (4.4) must render it rather than inheriting `Console.Beep`'s 37 Hz minimum. |
| Existing reference sheets | `docs/audio/reference-notes.txt`: Intro melody, `_us_beep`, `_us_beep2` (all validated). |

`IRetroAudioService.PlayNotes` validates via `RetroAudioContract.TryValidateNoteSheet`, prepares a bounded sample-accurate `PcSpeakerSequence` and swaps it into the single Beeper voice on the shared mixer (at most one pending replacement, latest request wins). `SharedRetroAudioService` renders fixed 512-frame blocks into the host `IAudioOutput` (`MonoGameAudioOutput` wraps `DynamicSoundEffectInstance` on both hosts), applies volume/mute/headroom, records failures and degrades to silence on device errors. No `Console.Beep` call or per-request thread remains.

## 2. Deterministic FM clip/event format v1 (`USAGIFM 1`)

The first synth format is a versioned, line-oriented text event format. It is deliberately not General MIDI/PMD/FMP.

```text
USAGIFM 1
samplerate <8000..192000>
tempo <20..400 BPM>
patch <name> <regHex:valueHex> [<regHex:valueHex> ...]
event <sample> patch <voice 0..17> <patchName>
event <sample> noteon <voice> <note 0..127> <level 0..127>
event <sample> noteoff <voice>
event <sample> reg <regHex> <valueHex>
loop <startSample> <endSample>          # optional, once
end <totalSamples>                      # required, last directive
```

- **Timing:** events are scheduled at sample-frame offsets (`0 <= sample <= totalSamples`), ordered by non-decreasing sample position. `tempo` is metadata for musical editing/reference; playback timing is deterministic sample frames at `samplerate`.
- **Patches:** `patch` names are unique ASCII `[A-Za-z0-9_-]`, max 32 chars; each patch has at most 64 unique register/value pairs. A voice must select a patch before `noteon`.
- **Limits:** max 262144 UTF-8 bytes, 10000 events, 256 patches, 18 voices, clip duration <= 600 seconds. Invalid clips are rejected without partial output/playback.
- **Looping:** without `loop`, playback stops at `end` after rendering `[0,totalSamples)`. With `loop`, playback renders `[0,loopEnd)` then loops `[loopStart,loopEnd)` until stopped/replaced; `0 <= loopStart < loopEnd <= totalSamples`.
- **Registration:** `patch`/`noteon`/`noteoff`/`reg` map to OPL3-style register state or equivalent FM synthesis; per the 2026-12-29 P4 owner decision, the chip core on the modern `net10.0` host is `NukedOPL3Sharp` (see section 6 below). On the legacy `net48` time-boxed host, FM uses a silent stub and `synth_bgm` remains honestly reported as unavailable.
- **Reference fixture:** `docs/audio/reference.fmclip` is a short project-authored clip exercising patch, note-on/off, raw register event, loop and end; it is original project content cleared for inclusion with the prototype.

## 3. Scene flags and channels

Channel names are fixed: `beeper`, `synth`, `pcm` (`RetroAudioContract.AudioChannels`).

| Scene flag/path | Contracted channel | Delivery status |
|---|---|---|
| `beep_bgm`, `beep_path` | `beeper` note sheet | Beeper engine is implemented, but the scene flag/path still has no runtime sheet loader/asset; flag remains explicitly diagnosed. |
| `synth_bgm`, `synth_path` | `synth` `USAGIFM 1` clip | Runtime playback scheduled 4.5; flag emits diagnostic today. |
| `pcm_bgm` | future `pcm` sample channel | No runtime implementation; flag emits diagnostic today. |

Scene flags remain accepted in the safe map schema and explicitly diagnosed by `FeatureSupport` until their tracks are implemented.

## 4. Script/command behavior and queueing policy

- Existing supported tokens: `_us_beep` and `_us_beep2` (legacy sheets above; validated/prepared synchronously through the audio service and rendered by the shared PC Speaker mixer).
- Reserved command families (`RetroAudioContract.PlannedAudioCommands`): `_us_audio_play`, `_us_audio_stop`, `_us_audio_loop`, `_us_audio_volume`, `_us_audio_channel`.
- Argument contract for future command handlers:
  - `play(channel, asset)` — validates channel/asset and starts it; **retrigger semantics:** a new play on the same channel stops/replaces the active playback, latest request wins.
  - `stop(channel)` — stops the channel immediately; stopping an idle channel is a safe no-op.
  - `loop(channel, on/off)` — toggles loop for the current clip (uses clip loop points when available).
  - `volume(channel, 0..100)` — clamps/rejects out-of-range values; 0 is mute, 100 is full channel level.
  - `channel(from, to, optional fade ms <= 5000)` — transition stops source and starts target; invalid channels/assets produce a diagnostic.
- **Bounded playback:** at most one active voice per channel and one pending replacement request per channel; no unbounded queue/playback backlog. Over-capacity requests replace pending/latest or are rejected with a diagnostic; stop/cancel cancels pending work on screen changes/exit.

## 5. Validation and provenance

`AudioContractTests` (4 tests) validate note ranges/boundaries/reference sheets, reference FM clip parsing, malformed/oversized/out-of-order/out-of-range clip rejection, and channel/command coverage. P4.4 `AudioPlaybackTests` (8 tests, suite total 138) cover deterministic PC Speaker PCM for the reference sheets and 32/80/98/130/146/155 Hz material, rests/exact boundaries/invalid/overflow rejection, shared mixer headroom/mute/volume/mixer slots, output failure containment, bounded retrigger/stop/shutdown, deterministic 16-bit WAV conversion with NaN/Infinity/clipping clamping, screen/exit audio hooks, and a no-`Console.Beep`/no-audio-thread source guard. Included audio contract fixtures are original project-authored text files; no third-party audio samples are included. Third-party font/native provenance remains tracked in [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md) (KI-17). Listening/per-device latency smoke remains unverified in this headless environment.

## 6. Planned P4.5 FM backend policy (owner decision 2026-12-29 — NOT implemented)

Full rationale, package TFM facts and licensing rules are in [p4-migration-plan.md](p4-migration-plan.md) (sections 2, 4.5, 5 and 6). Nothing in this section changes runtime playback today.

- **Backend split:** modern `net10.0` host uses `NukedOPL3Sharp` **1.3.1** through a separate adapter assembly (`UsagiEngine.Fm.Nuked` or modern-host integration layer) calling an unmodified, dynamically linked `NukedOPL3Sharp.dll`. `NukedOPL3Sharp` targets `netstandard2.1`/`net8.0`/`net10.0`, so it cannot run on legacy `net48`. Legacy `net48` uses a **simple silent stub** (`StubFmSynth`), not a second FM synthesizer.
- **Core `IFmSynth` contract (`netstandard2.0`, no MonoGame or Nuked types):** `SampleRate`, `Capabilities` (`None`/`Patches`/`RawRegisters`/`Panning`), `IsAvailable`, `Reset()`, `SetPatch(int channel, FmPatch patch)` using an engine-owned 4-operator `FmPatch` DTO, `NoteOn(int channel, double frequencyHz, byte velocity, int panPercent)`, `NoteOff(int channel)`, `WriteRegister(int address, byte value)` (`int` address so future OPNA bank addresses `>= 0x100` fit without signature changes), `Render(float[] left, float[] right, int offset, int count)` (plain arrays, avoiding `Span<T>` dependencies on `netstandard2.0`) and `IDisposable`.
- **Legacy `StubFmSynth` behavior:** `IsAvailable=false`, `Capabilities=None`, all control methods are safe no-ops, `Render` fills silence (or host skips buffer submission when unavailable), `Dispose` is idempotent. `FeatureSupport` becomes host-capability-aware: on legacy, `synth_bgm` remains **unavailable** and emits an explicit diagnostic (*"FM synthesis stubbed on legacy host (silent)"*) instead of claiming playback; on modern it becomes supported once Nuked adapter/scheduler verification passes.
- **Future OPNA compatibility:** `IFmSynth` is designed so a future OPNA (YM2608) backend can implement it on **both** `net48` and `net10.0` (shared 4-op patch model + `int` register addresses + optional `IOpnaSynth : IFmSynth` extension for SSG/rhythm/ADPCM features). Note that `USAGIFM 1` v1 register-pair patches and 18-voice numbering are **OPL3-specific** and must not be blindly replayed into YM2608 registers: cross-chip playback must translate via `FmPatch` semantics, while native OPNA compositions should use a future chip-tagged clip format version driving the same `IFmSynth`/mixer/output ports.
- **Licensing boundary (Apache-2.0 Usagi code + LGPL-2.1-only Nuked):** `UsagiEngine.Core` contains no Nuked source/binaries and never references the Nuked package. Nuked ships only as an unmodified separate DLL in modern archives carrying `LICENSES/LGPL-2.1.txt`, notices, corresponding source archive and relink instructions (KI-17 owner decisions recorded 2026-12-29; not legal advice; future P4 package review still required).
