using System;
using System.Collections.Generic;
using System.Globalization;

namespace _4thof4th
{
    /// <summary>
    /// Converts the USAGIFM 1 channel-0 OPL3 register-pair template patch into
    /// the engine-owned FmPatch DTO. Operator offsets 0,3 (2-op) or 0,3,6,9
    /// (4-op pair) are supported; other chip-specific registers are rejected.
    /// </summary>
    public static class FmPatchTranslator
    {
        private sealed class OperatorBuilder
        {
            public FmOperatorPatch Operator = new FmOperatorPatch();
        }

        public static bool TryTranslate(FmClipPatch source, out FmPatch patch, out string error)
        {
            patch = null;
            error = null;
            if (source == null || source.Registers == null)
            {
                error = "Patch definition is missing.";
                return false;
            }
            if (source.Registers.Count == 0)
            {
                error = "Patch has no register values.";
                return false;
            }

            Dictionary<int, OperatorBuilder> byOffset = new Dictionary<int, OperatorBuilder>();
            List<int> offsets = new List<int>();
            bool hasC0 = false;
            int c0Value = 0;
            for (int i = 0; i < source.Registers.Count; i++)
            {
                FmPatchRegister entry = source.Registers[i];
                int address = entry.Register & 0xFF;
                int value = entry.Value & 0xFF;
                int group = address & 0xF0;
                if (group == 0x20 || group == 0x40 || group == 0x60 || group == 0x80 || group == 0xE0)
                {
                    int offset = address & 0x1F;
                    if (offset > 17)
                    {
                        error = "Unsupported operator offset in patch " + source.Name + ".";
                        return false;
                    }
                    OperatorBuilder builder;
                    if (!byOffset.TryGetValue(offset, out builder))
                    {
                        builder = new OperatorBuilder();
                        byOffset.Add(offset, builder);
                        offsets.Add(offset);
                    }
                    FmOperatorPatch op = builder.Operator;
                    if (group == 0x20)
                    {
                        op.Tremolo = (value & 0x80) != 0;
                        op.Vibrato = (value & 0x40) != 0;
                        op.Sustain = (value & 0x20) != 0;
                        op.KeyScaleRate = (value & 0x10) != 0;
                        op.Multiplier = value & 0x0F;
                    }
                    else if (group == 0x40)
                    {
                        op.KeyScaleLevel = (value >> 6) & 0x03;
                        op.TotalLevel = value & 0x3F;
                    }
                    else if (group == 0x60)
                    {
                        op.AttackRate = (value >> 4) & 0x0F;
                        op.DecayRate = value & 0x0F;
                    }
                    else if (group == 0x80)
                    {
                        op.SustainLevel = (value >> 4) & 0x0F;
                        op.ReleaseRate = value & 0x0F;
                    }
                    else
                    {
                        op.Waveform = value & 0x07;
                    }
                }
                else if (address == 0xC0)
                {
                    if (hasC0)
                    {
                        error = "Patch " + source.Name + " repeats register C0.";
                        return false;
                    }
                    hasC0 = true;
                    c0Value = value;
                }
                else
                {
                    error = "Unsupported patch register 0x" + address.ToString("X2", CultureInfo.InvariantCulture)
                        + " in patch " + source.Name + ".";
                    return false;
                }
            }

            if (offsets.Count == 0)
            {
                error = "Patch " + source.Name + " has no operator registers.";
                return false;
            }
            if (offsets.Count > FmPatch.MaxOperators)
            {
                error = "Patch " + source.Name + " has more than four operators.";
                return false;
            }
            offsets.Sort();

            FmPatch result = new FmPatch();
            result.OperatorCount = offsets.Count <= 2 ? 2 : 4;
            if (hasC0)
            {
                result.Algorithm = c0Value & 1;
                result.Feedback = (c0Value >> 1) & 7;
                bool left = (c0Value & 0x10) != 0;
                bool right = (c0Value & 0x20) != 0;
                result.OutputLeft = left || (!left && !right);
                result.OutputRight = right || (!left && !right);
            }
            else
            {
                result.Algorithm = 0;
                result.Feedback = 0;
                result.OutputLeft = true;
                result.OutputRight = true;
            }

            for (int i = 0; i < result.OperatorCount; i++)
            {
                result.Operators[i] = i < offsets.Count
                    ? byOffset[offsets[i]].Operator.Clone()
                    : new FmOperatorPatch();
            }
            patch = result;
            return true;
        }
    }

    /// <summary>
    /// Immutable playback schedule prepared from a validated USAGIFM clip:
    /// event sample positions are scaled to the mixer output rate, patches are
    /// translated once on the request thread and loop bounds are precomputed.
    /// </summary>
    public sealed class FmPreparedClip
    {
        public int OutputSampleRate { get; internal set; }
        public int TotalFrameCount { get; internal set; }
        public bool Loops { get; internal set; }
        public int LoopStartFrame { get; internal set; }
        public int LoopEndFrame { get; internal set; }
        public int EndFrame { get; internal set; }
        public int LoopEventStartIndex { get; internal set; }
        internal int[] EventFrames;
        internal FmClipEvent[] Events;
        internal FmPatch[] EventPatches;
        internal int EventCount;
    }

    /// <summary>
    /// Deterministic sample-based USAGIFM 1 scheduler/driver. Allocates only
    /// when preparing a clip; RenderAdd reuses fixed scratch buffers, processes
    /// events at exact output-frame boundaries, loops [loopStart,loopEnd), and
    /// drives an IFmSynth through patch/note/register operations.
    /// </summary>
    public sealed class FmClipScheduler : IAudioSource
    {
        public const int ScratchFrames = 512;

        private readonly IFmSynth synth;
        private readonly float[] scratchLeft = new float[ScratchFrames];
        private readonly float[] scratchRight = new float[ScratchFrames];
        private readonly bool[] activeVoices = new bool[RetroAudioContract.MaxFmVoices];
        private FmPreparedClip prepared;
        private int currentFrame;
        private int eventIndex;
        private bool playing;

        public FmClipScheduler(IFmSynth synth)
        {
            if (synth == null) throw new ArgumentNullException("synth");
            this.synth = synth;
        }

        public bool IsPlaying { get { return playing; } }
        public int CurrentFrame { get { return currentFrame; } }
        public string LastDiagnostic { get; private set; }
        public FmPreparedClip CurrentClip { get { return prepared; } }

        public static bool TryPrepare(
            FmClip clip,
            int outputSampleRate,
            out FmPreparedClip preparedClip,
            out string error)
        {
            preparedClip = null;
            error = null;
            if (clip == null)
            {
                error = "FM clip is null.";
                return false;
            }
            if (outputSampleRate <= 0)
            {
                error = "Output sample rate must be positive.";
                return false;
            }
            if (clip.SampleRate <= 0 || clip.TotalSamples <= 0 || clip.Events == null || clip.Events.Count == 0)
            {
                error = "FM clip is missing valid timing or events.";
                return false;
            }

            Dictionary<string, FmPatch> patches = new Dictionary<string, FmPatch>(StringComparer.Ordinal);
            if (clip.Patches != null)
            {
                for (int i = 0; i < clip.Patches.Count; i++)
                {
                    FmClipPatch rawPatch = clip.Patches[i];
                    FmPatch translated;
                    string patchError;
                    if (!FmPatchTranslator.TryTranslate(rawPatch, out translated, out patchError))
                    {
                        error = patchError;
                        return false;
                    }
                    patches[rawPatch.Name] = translated;
                }
            }

            int count = clip.Events.Count;
            int[] frames = new int[count];
            FmClipEvent[] events = new FmClipEvent[count];
            FmPatch[] eventPatches = new FmPatch[count];
            for (int i = 0; i < count; i++)
            {
                FmClipEvent ev = clip.Events[i];
                long scaled = (long)ev.Sample * outputSampleRate / clip.SampleRate;
                if (scaled < 0 || scaled > int.MaxValue)
                {
                    error = "FM event sample position is out of range after resampling.";
                    return false;
                }
                frames[i] = (int)scaled;
                events[i] = ev;
                if (ev.Kind == FmClipEventKind.Patch)
                {
                    FmPatch mapPatch;
                    if (ev.PatchName == null || !patches.TryGetValue(ev.PatchName, out mapPatch))
                    {
                        error = "FM event references unknown patch: " + ev.PatchName + ".";
                        return false;
                    }
                    eventPatches[i] = mapPatch;
                }
            }

            long totalFrameLong = (long)clip.TotalSamples * outputSampleRate / clip.SampleRate;
            if (totalFrameLong <= 0 || totalFrameLong > int.MaxValue)
            {
                error = "FM clip duration is out of range after resampling.";
                return false;
            }
            int totalFrame = (int)totalFrameLong;
            bool loops = clip.Loops;
            int loopStartFrame = 0;
            int loopEndFrame = 0;
            int endFrame = totalFrame;
            if (loops)
            {
                long loopStartLong = (long)clip.LoopStart * outputSampleRate / clip.SampleRate;
                long loopEndLong = (long)clip.LoopEnd * outputSampleRate / clip.SampleRate;
                if (loopStartLong < 0 || loopEndLong <= loopStartLong || loopEndLong > totalFrameLong)
                {
                    error = "FM loop range is out of range after resampling.";
                    return false;
                }
                loopStartFrame = (int)loopStartLong;
                loopEndFrame = (int)loopEndLong;
                endFrame = loopEndFrame;
            }

            int loopEventStartIndex = 0;
            if (loops)
            {
                while (loopEventStartIndex < count && frames[loopEventStartIndex] < loopStartFrame)
                {
                    loopEventStartIndex++;
                }
            }

            FmPreparedClip result = new FmPreparedClip();
            result.OutputSampleRate = outputSampleRate;
            result.TotalFrameCount = totalFrame;
            result.Loops = loops;
            result.LoopStartFrame = loopStartFrame;
            result.LoopEndFrame = loopEndFrame;
            result.EndFrame = endFrame;
            result.LoopEventStartIndex = loopEventStartIndex;
            result.EventFrames = frames;
            result.Events = events;
            result.EventPatches = eventPatches;
            result.EventCount = count;
            preparedClip = result;
            return true;
        }

        public bool TryLoad(FmClip clip, int outputSampleRate, out string error)
        {
            FmPreparedClip preparedClip;
            if (!TryPrepare(clip, outputSampleRate, out preparedClip, out error))
            {
                return false;
            }
            Start(preparedClip);
            return true;
        }

        public void Start(FmPreparedClip clip)
        {
            if (clip == null) throw new ArgumentNullException("clip");
            prepared = clip;
            currentFrame = 0;
            eventIndex = 0;
            playing = true;
            LastDiagnostic = null;
            Array.Clear(activeVoices, 0, activeVoices.Length);
            synth.Reset();
        }

        public void Stop()
        {
            if (!playing && prepared == null) return;
            StopActiveVoices();
            playing = false;
            prepared = null;
            currentFrame = 0;
            eventIndex = 0;
        }

        public void RenderAdd(float[] left, float[] right, int offset, int count, float gain)
        {
            if (!playing || prepared == null) return;
            if (left == null) throw new ArgumentNullException("left");
            if (right == null) throw new ArgumentNullException("right");
            if (offset < 0 || count < 0 || offset > left.Length - count || offset > right.Length - count)
            {
                throw new ArgumentOutOfRangeException("count");
            }

            int written = 0;
            while (written < count && playing)
            {
                ApplyDueEvents();
                if (!playing) break;

                int framesToEnd = prepared.EndFrame - currentFrame;
                if (framesToEnd <= 0)
                {
                    FinishClipOrLoop();
                    continue;
                }

                int framesToEvent = prepared.EventCount > eventIndex
                    ? prepared.EventFrames[eventIndex] - currentFrame
                    : int.MaxValue;
                if (framesToEvent <= 0)
                {
                    continue;
                }

                int chunk = count - written;
                if (chunk > ScratchFrames) chunk = ScratchFrames;
                if (framesToEnd < chunk) chunk = framesToEnd;
                if (framesToEvent < chunk) chunk = framesToEvent;
                if (chunk <= 0)
                {
                    FinishClipOrLoop();
                    continue;
                }

                synth.Render(scratchLeft, scratchRight, 0, chunk);
                for (int i = 0; i < chunk; i++)
                {
                    left[offset + written + i] += scratchLeft[i] * gain;
                    right[offset + written + i] += scratchRight[i] * gain;
                }
                currentFrame += chunk;
                written += chunk;
                if (currentFrame >= prepared.EndFrame)
                {
                    FinishClipOrLoop();
                }
            }
        }

        public static double MidiNoteToFrequency(int midiNote)
        {
            return 440.0 * Math.Pow(2.0, (midiNote - 69) / 12.0);
        }

        private void ApplyDueEvents()
        {
            while (eventIndex < prepared.EventCount && prepared.EventFrames[eventIndex] <= currentFrame)
            {
                ApplyEvent(prepared.Events[eventIndex], prepared.EventPatches[eventIndex]);
                eventIndex++;
            }
        }

        private void ApplyEvent(FmClipEvent ev, FmPatch patch)
        {
            switch (ev.Kind)
            {
                case FmClipEventKind.Patch:
                    if (activeVoices[ev.Voice])
                    {
                        synth.NoteOff(ev.Voice);
                        activeVoices[ev.Voice] = false;
                    }
                    synth.SetPatch(ev.Voice, patch);
                    break;

                case FmClipEventKind.NoteOn:
                    if (activeVoices[ev.Voice])
                    {
                        synth.NoteOff(ev.Voice);
                    }
                    synth.NoteOn(ev.Voice, MidiNoteToFrequency(ev.Note), (byte)ev.Level, 50);
                    activeVoices[ev.Voice] = true;
                    break;

                case FmClipEventKind.NoteOff:
                    synth.NoteOff(ev.Voice);
                    activeVoices[ev.Voice] = false;
                    break;

                case FmClipEventKind.Register:
                    if ((synth.Capabilities & SynthCapabilities.RawRegisters) != 0)
                    {
                        synth.WriteRegister(ev.Register, (byte)ev.Value);
                    }
                    else
                    {
                        LastDiagnostic = "Raw register event skipped: backend does not support raw registers.";
                    }
                    break;
            }
        }

        private void FinishClipOrLoop()
        {
            if (prepared.Loops)
            {
                StopActiveVoices();
                currentFrame = prepared.LoopStartFrame;
                eventIndex = prepared.LoopEventStartIndex;
                return;
            }
            StopActiveVoices();
            playing = false;
        }

        private void StopActiveVoices()
        {
            for (int i = 0; i < activeVoices.Length; i++)
            {
                if (!activeVoices[i]) continue;
                activeVoices[i] = false;
                synth.NoteOff(i);
            }
        }
    }

    /// <summary>
    /// Loads a USAGIFM text clip from a relative path beneath the content root.
    /// Accepts an exact file or an extensionless asset key resolved to .fmclip.
    /// </summary>
    public static class FmClipAssetLoader
    {
        public static bool TryLoadFile(string contentRoot, string relativePath, out FmClip clip, out string error)
        {
            clip = null;
            error = null;
            if (string.IsNullOrEmpty(contentRoot))
            {
                error = "Content root is empty.";
                return false;
            }
            if (string.IsNullOrEmpty(relativePath))
            {
                error = "Synth clip path is empty.";
                return false;
            }
            if (relativePath[0] == '/' || relativePath[0] == '\\')
            {
                error = "Synth clip path must be relative to the content root.";
                return false;
            }

            string[] segments = relativePath.Split(new char[] { '/', '\\' });
            for (int i = 0; i < segments.Length; i++)
            {
                string segment = segments[i];
                if (segment.Length == 0 || segment == "." || segment == "..")
                {
                    error = "Synth clip path contains an invalid segment.";
                    return false;
                }
            }
            for (int i = 0; i < relativePath.Length; i++)
            {
                char c = relativePath[i];
                if (c == '\0' || char.IsControl(c) || c == ':')
                {
                    error = "Synth clip path contains an invalid character.";
                    return false;
                }
            }

            string normalized = relativePath.Replace('\\', System.IO.Path.DirectorySeparatorChar)
                .Replace('/', System.IO.Path.DirectorySeparatorChar);
            string candidate = System.IO.Path.Combine(contentRoot, normalized);
            try
            {
                if (!System.IO.File.Exists(candidate))
                {
                    if (!candidate.EndsWith(".fmclip", StringComparison.OrdinalIgnoreCase))
                    {
                        candidate += ".fmclip";
                    }
                    if (!System.IO.File.Exists(candidate))
                    {
                        error = "Synth clip file not found: " + relativePath;
                        return false;
                    }
                }

                System.IO.FileInfo info = new System.IO.FileInfo(candidate);
                if (info.Length > RetroAudioContract.MaxFmClipBytes)
                {
                    error = "Synth clip exceeds maximum size " + RetroAudioContract.MaxFmClipBytes + " bytes.";
                    return false;
                }
                byte[] bytes = System.IO.File.ReadAllBytes(candidate);
                string text;
                try
                {
                    text = new System.Text.UTF8Encoding(false, true).GetString(bytes);
                }
                catch (ArgumentException)
                {
                    error = "Synth clip is not valid UTF-8 text.";
                    return false;
                }
                if (!RetroAudioContract.TryParseFmClip(text, out clip, out error))
                {
                    clip = null;
                    if (string.IsNullOrEmpty(error)) error = "Invalid synth clip.";
                    return false;
                }
                return true;
            }
            catch (System.IO.FileNotFoundException)
            {
                error = "Synth clip file not found: " + relativePath;
            }
            catch (System.IO.DirectoryNotFoundException)
            {
                error = "Synth clip directory not found: " + relativePath;
            }
            catch (UnauthorizedAccessException ex)
            {
                error = "Synth clip is not readable: " + ex.Message;
            }
            catch (System.IO.IOException ex)
            {
                error = "Synth clip could not be read: " + ex.Message;
            }
            catch (ArgumentException ex)
            {
                error = "Synth clip path is invalid: " + ex.Message;
            }
            clip = null;
            return false;
        }
    }
}
