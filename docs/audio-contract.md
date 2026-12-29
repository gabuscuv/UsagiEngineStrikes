# Retro Audio Content and Behavior Contract (P3.3 / KI-14)

**Status:** Contract and validators implemented on 2026-12-29 (`4thof4th/5_OtherEngines/AudioContract.cs`). Playback engines remain roadmap 4.4/4.5 work.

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

`IRetroAudioService.PlayNotes` validates via `RetroAudioContract.TryValidateNoteSheet`, copies the sheet, contains worker failures and treats unsupported platforms as silence. Until 4.4, `LegacyConsoleBeepAudioService` remains the contained temporary Windows adapter.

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
- **Registration:** `patch`/`noteon`/`noteoff`/`reg` map to OPL3-style register state or equivalent FM synthesis; the chip core is supplied by 4.5 (`NukedOPL3Sharp` preferred).
- **Reference fixture:** `docs/audio/reference.fmclip` is a short project-authored clip exercising patch, note-on/off, raw register event, loop and end; it is original project content cleared for inclusion with the prototype.

## 3. Scene flags and channels

Channel names are fixed: `beeper`, `synth`, `pcm` (`RetroAudioContract.AudioChannels`).

| Scene flag/path | Contracted channel | Delivery status |
|---|---|---|
| `beep_bgm`, `beep_path` | `beeper` note sheet | Runtime playback scheduled 4.4; flag emits diagnostic today. |
| `synth_bgm`, `synth_path` | `synth` `USAGIFM 1` clip | Runtime playback scheduled 4.5; flag emits diagnostic today. |
| `pcm_bgm` | future `pcm` sample channel | No runtime implementation; flag emits diagnostic today. |

Scene flags remain accepted in the safe map schema and explicitly diagnosed by `FeatureSupport` until their tracks are implemented.

## 4. Script/command behavior and queueing policy

- Existing supported tokens: `_us_beep` and `_us_beep2` (legacy sheets above; handled synchronously through the audio service).
- Reserved command families (`RetroAudioContract.PlannedAudioCommands`): `_us_audio_play`, `_us_audio_stop`, `_us_audio_loop`, `_us_audio_volume`, `_us_audio_channel`.
- Argument contract for future command handlers:
  - `play(channel, asset)` — validates channel/asset and starts it; **retrigger semantics:** a new play on the same channel stops/replaces the active playback, latest request wins.
  - `stop(channel)` — stops the channel immediately; stopping an idle channel is a safe no-op.
  - `loop(channel, on/off)` — toggles loop for the current clip (uses clip loop points when available).
  - `volume(channel, 0..100)` — clamps/rejects out-of-range values; 0 is mute, 100 is full channel level.
  - `channel(from, to, optional fade ms <= 5000)` — transition stops source and starts target; invalid channels/assets produce a diagnostic.
- **Bounded playback:** at most one active voice per channel and one pending replacement request per channel; no unbounded queue/playback backlog. Over-capacity requests replace pending/latest or are rejected with a diagnostic; stop/cancel cancels pending work on screen changes/exit.

## 5. Validation and provenance

`AudioContractTests` (4 tests, 119 total) validate note ranges/boundaries/reference sheets, reference FM clip parsing, malformed/oversized/out-of-order/out-of-range clip rejection, and channel/command coverage. Included audio contract fixtures are original project-authored text files; no third-party audio samples are included. Third-party font/native provenance remains tracked in [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md) (KI-17).
