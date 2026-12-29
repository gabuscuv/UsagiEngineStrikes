# Retro Audio Content and Behavior Contract (P3.3 / KI-14)

**Status:** Contract/validators and PC Speaker playback implemented (P3.3/P4.4); modern `net10.0` Nuked OPL3-like FM playback implemented in P4.5. Legacy `net48` intentionally uses the silent `StubFmSynth` and reports `synth_bgm` unavailable.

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
- **Registration:** `patch`/`noteon`/`noteoff`/`reg` are scheduled by Core `FmClipScheduler` (events at exact output-frame boundaries scaled from clip `samplerate` to mixer 44.1 kHz). `Patch` events translate the channel-0 OPL3 register-pair template (2-op offsets 0/3 or 4-op pair offsets 0/3/6/9 plus C0 connection/feedback/panning) into `FmPatch` and call `IFmSynth.SetPatch`; `NoteOn` computes MIDI-note frequency and calls `NoteOn` (stopping an active voice first for deterministic voice reuse/steal); `NoteOff` releases; `reg` calls `WriteRegister` only when the synth reports `RawRegisters` capability (otherwise a diagnostic is recorded). Loops repeat events in `[loopStart,loopEnd)` and release active notes at wraps; `Reset`/Stop releases voices.
- **Host backend split:** modern `net10.0` uses the separate `UsagiEngine.Fm.Nuked` adapter over unmodified `NukedOPL3Sharp.dll` (OPL3 enabled via register `0x105`, stereo pan through C0 output bits, 4-op pairing via `0x104`); legacy `net48` uses silent `StubFmSynth` (`IsAvailable=false`, `Capabilities=None`, zero-fill Render), and host-aware `FeatureSupport` keeps `synth_bgm` diagnosed as unavailable there.
- **Reference fixture/asset:** `docs/audio/reference.fmclip` is a short project-authored clip exercising patch, note-on/off, raw register event, loop and end; `4thof4th/Content/audio/synth_clip.fmclip` (and modern mirror) copies it as the runtime `runtime-audio` asset loaded via `FmClipAssetLoader` for `synth_bgm`/`synth_path` scenes (extension optional; missing/invalid files append a visible diagnostic and skip playback safely).

## 3. Scene flags and channels

Channel names are fixed: `beeper`, `synth`, `pcm` (`RetroAudioContract.AudioChannels`).

| Scene flag/path | Contracted channel | Delivery status |
|---|---|---|
| `beep_bgm`, `beep_path` | `beeper` note sheet | Beeper engine is implemented, but the scene flag/path still has no runtime sheet loader/asset; flag remains explicitly diagnosed. |
| `synth_bgm`, `synth_path` | `synth` `USAGIFM 1` clip | Modern host: loaded/played through Nuked adapter/`FmClipScheduler`; missing/invalid clip appends diagnostic. Legacy host: explicitly diagnosed `StubFmSynth` silent/unavailable. |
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

`AudioContractTests` (4 tests) validate note ranges/boundaries/reference sheets, reference FM clip parsing, malformed/oversized/out-of-order/out-of-range clip rejection, and channel/command coverage. P4.4 `AudioPlaybackTests` (8 tests) cover deterministic PC Speaker PCM for the reference sheets and 32/80/98/130/146/155 Hz material, rests/exact boundaries/invalid/overflow rejection, shared mixer headroom/mute/volume/mixer slots, output failure containment, bounded retrigger/stop/shutdown, deterministic 16-bit WAV conversion with NaN/Infinity/clipping clamping, screen/exit audio hooks, and a no-`Console.Beep`/no-audio-thread source guard. P4.5 adds 8 Core `FmPlaybackTests` (146 total in the headless suite: stub safety/silence, patch translation/rejection, exact event timing/pitch/register/loop/voice-steal register log, raw-register capability skipping, clip loader missing/invalid/traversal cases, host-capability FeatureSupport, service beeper+FM mixing/volume/mute/stub fallback and scene-loader clip playback/diagnostics) plus 5 modern-only `tests/FmAdapterTests` (net10.0) covering deterministic Nuked golden PCM hashes (direct adapter and scheduler reference clip), stereo panning, reset/note-off/pitch/4-op, loop continuation, and bounded beeper+FM service mixing. Included audio contract fixtures are original project-authored text files; no third-party audio samples are included. Third-party font/native/Nuked LGPL provenance is tracked in [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md) (KI-17/P4.5). Live listening/per-device latency smoke remains unverified in this headless environment.

## 6. P4.5 FM backend implementation (owner decision 2026-12-29 — implemented modern only)

Full rationale, package TFM facts and licensing rules are in [p4-migration-plan.md](p4-migration-plan.md) (sections 2, 4.5, 5 and 6).

- **Backend split:** modern `net10.0` host references Apache-2.0 `UsagiEngine.Fm.Nuked` (`net10.0`) which composition-wraps the pinned **`NukedOPL3Sharp` 1.3.1** package; `NukedOPL3Sharp.dll` remains an unmodified, separately replaceable assembly loaded at runtime. `NukedOPL3Sharp` targets `netstandard2.1`/`net8.0`/`net10.0`, so it cannot run on legacy `net48`. Legacy `net48` uses **`StubFmSynth`** from Core, not a second FM synthesizer.
- **Core `IFmSynth` contract (`netstandard2.0`, no MonoGame or Nuked types):** `SampleRate`, `Capabilities` (`None`/`Patches`/`RawRegisters`/`Panning`), `IsAvailable`, `Reset()`, `SetPatch(int channel, FmPatch patch)` using an engine-owned 4-operator `FmPatch` DTO (`FmOperatorPatch[]`, algorithm, feedback, stereo flags), `NoteOn(int channel, double frequencyHz, byte velocity, int panPercent)`, `NoteOff(int channel)`, `WriteRegister(int address, byte value)` (`int` address for future OPNA bank offsets `>= 0x100`), `Render(float[] left, float[] right, int offset, int count)` (plain arrays, no `Span<T>` dependency on `netstandard2.0`) and `IDisposable`.
- **Legacy `StubFmSynth` behavior:** `IsAvailable=false`, `Capabilities=None`, all control methods are safe no-ops, `Render` zero-fills output even after disposal, `Dispose` is idempotent, no threads/timers/devices. Host-aware `FeatureSupport` receives `HostFeatureCapabilities` from the audio service: legacy reports `synth_bgm unavailable on legacy MonoGame 3.6 host: FM synthesis stubbed (silent) for parity/rollback host.`; modern reports `synth_bgm` supported only when the Nuked adapter is actually loaded/available (initialization failure falls back to StubFmSynth + explicit diagnostic).
- **Modern adapter details:** enables OPL3 mode (`0x105`), maps logical voices 0..17 to both OPL3 register banks, writes 2-op patches directly and 4-op patches onto paired channels via `0x104`, maps MIDI-note frequency to FNUM/block, applies velocity attenuation to carrier TL, maps panning (`0/50/100`) and patch output flags onto C0 bits 4/5, and renders Nuked's interleaved stereo stream into reusable float buffers at the mixer rate (44.1 kHz). Initialization/load errors degrade to the silent stub without crashing.
- **Future OPNA compatibility:** `IFmSynth` permits a future OPNA (YM2608) backend on both `net48`/`net10.0` via the shared 4-op patch model and `int` register addresses. `USAGIFM 1` v1 register-pair patches remain OPL3-specific and must not be blindly replayed into YM2608 registers; native OPNA compositions require a versioned chip-tagged format driving the same `IFmSynth`/mixer/output ports.
- **Licensing boundary (Apache-2.0 Usagi code + LGPL-2.1-only Nuked):** `UsagiEngine.Core` contains no Nuked source/binaries and never references the Nuked package. `NukedOPL3Sharp.dll` ships only in modern `net10.0` archives as unmodified separate DLL with `LICENSES/LGPL-2.1.txt`, notices, exact corresponding source archive (`third_party/NukedOPL3Sharp-c6171530c68403fa05ec659e155b8f382bb979d0-source.zip`), build instructions and `RELINKING.md`. Legacy archives exclude Nuked/LGPL/source/relink files. This is an engineering/packaging record, not legal advice.
