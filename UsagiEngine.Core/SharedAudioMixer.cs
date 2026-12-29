using System;
using System.Collections.Generic;

namespace _4thof4th
{
    public struct PcSpeakerNote
    {
        public int FrequencyHz;
        public int DurationMs;

        public PcSpeakerNote(int frequencyHz, int durationMs)
        {
            FrequencyHz = frequencyHz;
            DurationMs = durationMs;
        }
    }

    /// <summary>
    /// Immutable, validated PC Speaker sequence with precomputed sample
    /// boundaries. Prepared on request threads so audio callbacks do not
    /// allocate or validate.
    /// </summary>
    public sealed class PcSpeakerSequence
    {
        internal readonly PcSpeakerNote[] Notes;
        internal readonly long[] EndSamples;

        public long TotalSamples { get; private set; }
        public int NoteCount { get { return Notes.Length; } }

        internal PcSpeakerSequence(PcSpeakerNote[] notes, long[] endSamples, long totalSamples)
        {
            Notes = notes;
            EndSamples = endSamples;
            TotalSamples = totalSamples;
        }
    }

    public interface IAudioSource
    {
        bool IsPlaying { get; }
        void Stop();
        void RenderAdd(float[] left, float[] right, int offset, int count, float gain);
    }

    /// <summary>
    /// Deterministic square-wave PC Speaker voice. Frequency 0 represents a
    /// rest. Waveform values are +1/-1; the shared mixer applies channel
    /// headroom before summing.
    /// </summary>
    public sealed class PcSpeakerSynth : IAudioSource
    {
        public const int SampleRate = SharedAudioMixer.SampleRate;

        private PcSpeakerSequence sequence;
        private int noteIndex;
        private int currentFrequency;
        private long currentSample;
        private double phase;
        private bool playing;

        public bool IsPlaying { get { return playing; } }
        public long SequenceSamples { get { return sequence == null ? 0 : sequence.TotalSamples; } }

        public static bool TryValidateSequence(IList<PcSpeakerNote> notes, out string error)
        {
            if (notes == null)
            {
                error = "PC Speaker sequence is null.";
                return false;
            }
            if (notes.Count > RetroAudioContract.MaxSheetRows)
            {
                error = "PC Speaker sequence exceeds maximum row count " + RetroAudioContract.MaxSheetRows + ".";
                return false;
            }

            long totalDurationMs = 0;
            for (int i = 0; i < notes.Count; i++)
            {
                PcSpeakerNote note = notes[i];
                if (note.FrequencyHz < 0 || note.FrequencyHz > RetroAudioContract.MaxFrequencyHz)
                {
                    error = "Invalid PC Speaker frequency at row " + i + ".";
                    return false;
                }
                if (note.DurationMs < RetroAudioContract.MinNoteDurationMs
                    || note.DurationMs > RetroAudioContract.MaxNoteDurationMs)
                {
                    error = "Invalid PC Speaker duration at row " + i + ".";
                    return false;
                }
                totalDurationMs += note.DurationMs;
                if (totalDurationMs > RetroAudioContract.MaxSheetDurationMs)
                {
                    error = "PC Speaker sequence exceeds maximum total duration "
                        + RetroAudioContract.MaxSheetDurationMs + " ms.";
                    return false;
                }
            }

            error = null;
            return true;
        }

        public static PcSpeakerSequence Prepare(IList<PcSpeakerNote> notes)
        {
            string error;
            if (!TryValidateSequence(notes, out error))
            {
                throw new ArgumentException(error, "notes");
            }

            PcSpeakerNote[] copy = new PcSpeakerNote[notes.Count];
            long[] endSamples = new long[notes.Count];
            long totalMs = 0;
            for (int i = 0; i < notes.Count; i++)
            {
                copy[i] = notes[i];
                totalMs += copy[i].DurationMs;
                endSamples[i] = totalMs * SampleRate / 1000L;
            }
            long totalSamples = notes.Count == 0 ? 0 : endSamples[notes.Count - 1];
            return new PcSpeakerSequence(copy, endSamples, totalSamples);
        }

        public void PlaySequence(IList<PcSpeakerNote> notes)
        {
            Play(Prepare(notes));
        }

        public void Play(PcSpeakerSequence prepared)
        {
            if (prepared == null) throw new ArgumentNullException("prepared");
            sequence = prepared;
            noteIndex = 0;
            currentSample = 0;
            phase = 0.0;
            currentFrequency = prepared.Notes.Length == 0 ? 0 : prepared.Notes[0].FrequencyHz;
            playing = prepared.Notes.Length > 0;
        }

        public void Stop()
        {
            playing = false;
            sequence = null;
            noteIndex = 0;
            currentSample = 0;
            phase = 0.0;
            currentFrequency = 0;
        }

        public void RenderAdd(float[] left, float[] right, int offset, int count, float gain)
        {
            if (!playing || sequence == null || gain == 0f) return;

            int i = 0;
            while (i < count && playing)
            {
                if (currentSample >= sequence.EndSamples[noteIndex])
                {
                    noteIndex++;
                    if (noteIndex >= sequence.Notes.Length)
                    {
                        playing = false;
                        break;
                    }
                    phase = 0.0;
                    currentFrequency = sequence.Notes[noteIndex].FrequencyHz;
                }

                float value = 0f;
                if (currentFrequency > 0)
                {
                    value = phase < 0.5 ? 1f : -1f;
                    phase += currentFrequency / (double)SampleRate;
                    if (phase >= 1.0)
                    {
                        phase -= Math.Floor(phase);
                    }
                }

                float scaled = value * gain;
                left[offset + i] += scaled;
                right[offset + i] += scaled;
                currentSample++;
                i++;
                if (currentSample >= sequence.TotalSamples)
                {
                    playing = false;
                    break;
                }
            }
        }
    }

    public enum RetroAudioChannel
    {
        Beeper = 0,
        Synth = 1,
        Pcm = 2
    }

    /// <summary>
    /// Shared fixed-channel PCM mixer for beeper, FM synth and future PCM
    /// playback. Each channel owns one source, channel volume and mute flag;
    /// a fixed per-channel headroom keeps summed output below clipping.
    /// Render performs no allocation.
    /// </summary>
    public sealed class SharedAudioMixer
    {
        public const int SampleRate = 44100;
        public const int ChannelCount = 3;
        public const float ChannelHeadroomGain = 0.25f;

        private readonly object sync = new object();
        private readonly IAudioSource[] sources = new IAudioSource[ChannelCount];
        private readonly float[] channelVolumes = new float[ChannelCount];
        private readonly bool[] channelMuted = new bool[ChannelCount];
        private float masterVolume = 1f;
        private bool masterMuted;

        public PcSpeakerSynth Beeper { get; private set; }

        public SharedAudioMixer()
        {
            Beeper = new PcSpeakerSynth();
            sources[(int)RetroAudioChannel.Beeper] = Beeper;
            for (int i = 0; i < ChannelCount; i++)
            {
                channelVolumes[i] = 1f;
            }
        }

        public float MasterVolume
        {
            get { lock (sync) { return masterVolume; } }
            set { lock (sync) { masterVolume = ClampVolume(value); } }
        }

        public bool IsMuted
        {
            get { lock (sync) { return masterMuted; } }
            set { lock (sync) { masterMuted = value; } }
        }

        public float GetChannelVolume(RetroAudioChannel channel)
        {
            lock (sync) { return channelVolumes[CheckChannel(channel)]; }
        }

        public void SetChannelVolume(RetroAudioChannel channel, float volume)
        {
            int index = CheckChannel(channel);
            lock (sync) { channelVolumes[index] = ClampVolume(volume); }
        }

        public bool IsChannelMuted(RetroAudioChannel channel)
        {
            lock (sync) { return channelMuted[CheckChannel(channel)]; }
        }

        public void SetChannelMuted(RetroAudioChannel channel, bool muted)
        {
            int index = CheckChannel(channel);
            lock (sync) { channelMuted[index] = muted; }
        }

        public void SetChannelSource(RetroAudioChannel channel, IAudioSource source)
        {
            int index = CheckChannel(channel);
            if (index == (int)RetroAudioChannel.Beeper)
            {
                throw new InvalidOperationException("The beeper channel is owned by PcSpeakerSynth.");
            }
            lock (sync)
            {
                sources[index] = source;
            }
        }

        public void StopChannel(RetroAudioChannel channel)
        {
            int index = CheckChannel(channel);
            lock (sync)
            {
                IAudioSource source = sources[index];
                if (source != null) source.Stop();
            }
        }

        public void StopAll()
        {
            lock (sync)
            {
                for (int i = 0; i < sources.Length; i++)
                {
                    if (sources[i] != null) sources[i].Stop();
                }
            }
        }

        public void Render(float[] left, float[] right, int offset, int count)
        {
            if (left == null) throw new ArgumentNullException("left");
            if (right == null) throw new ArgumentNullException("right");
            if (offset < 0 || count < 0 || offset > left.Length - count || offset > right.Length - count)
            {
                throw new ArgumentOutOfRangeException("count");
            }

            lock (sync)
            {
                for (int i = 0; i < count; i++)
                {
                    left[offset + i] = 0f;
                    right[offset + i] = 0f;
                }
                if (count == 0 || masterMuted || masterVolume <= 0f) return;

                for (int channel = 0; channel < ChannelCount; channel++)
                {
                    IAudioSource source = sources[channel];
                    if (source == null || channelMuted[channel] || channelVolumes[channel] <= 0f)
                    {
                        continue;
                    }
                    float gain = masterVolume * channelVolumes[channel] * ChannelHeadroomGain;
                    source.RenderAdd(left, right, offset, count, gain);
                }

                for (int i = 0; i < count; i++)
                {
                    left[offset + i] = ConstrainSample(left[offset + i]);
                    right[offset + i] = ConstrainSample(right[offset + i]);
                }
            }
        }

        private static int CheckChannel(RetroAudioChannel channel)
        {
            int index = (int)channel;
            if (index < 0 || index >= ChannelCount)
            {
                throw new ArgumentOutOfRangeException("channel");
            }
            return index;
        }

        private static float ClampVolume(float value)
        {
            if (float.IsNaN(value) || value <= 0f) return 0f;
            if (value >= 1f) return 1f;
            return value;
        }

        private static float ConstrainSample(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return 0f;
            if (value > 1f) return 1f;
            if (value < -1f) return -1f;
            return value;
        }
    }

    /// <summary>
    /// Deterministic float-to-PCM16 conversion and in-memory WAV writer used by
    /// host audio output and tests.
    /// </summary>
    public static class PcmAudioConverter
    {
        public const int BytesPerStereoFrame16 = 4;
        public const int WavHeaderBytes = 44;

        public static void WriteStereo16BitLittleEndian(
            float[] left,
            float[] right,
            int offset,
            int count,
            byte[] destination,
            int destinationOffset)
        {
            if (left == null) throw new ArgumentNullException("left");
            if (right == null) throw new ArgumentNullException("right");
            if (destination == null) throw new ArgumentNullException("destination");
            if (offset < 0 || count < 0 || offset > left.Length - count || offset > right.Length - count)
            {
                throw new ArgumentOutOfRangeException("count");
            }
            long required = (long)destinationOffset + (long)count * BytesPerStereoFrame16;
            if (destinationOffset < 0 || required > destination.Length)
            {
                throw new ArgumentOutOfRangeException("destinationOffset");
            }

            int write = destinationOffset;
            for (int i = 0; i < count; i++)
            {
                short leftSample = ToPcm16(left[offset + i]);
                short rightSample = ToPcm16(right[offset + i]);
                destination[write++] = (byte)(leftSample & 0xFF);
                destination[write++] = (byte)((leftSample >> 8) & 0xFF);
                destination[write++] = (byte)(rightSample & 0xFF);
                destination[write++] = (byte)((rightSample >> 8) & 0xFF);
            }
        }

        public static byte[] WriteStereo16BitWav(
            float[] left,
            float[] right,
            int offset,
            int count,
            int sampleRate)
        {
            if (sampleRate <= 0) throw new ArgumentOutOfRangeException("sampleRate");
            if (left == null) throw new ArgumentNullException("left");
            if (right == null) throw new ArgumentNullException("right");
            if (offset < 0 || count < 0 || offset > left.Length - count || offset > right.Length - count)
            {
                throw new ArgumentOutOfRangeException("count");
            }

            int dataBytes = checked(count * BytesPerStereoFrame16);
            byte[] wav = new byte[WavHeaderBytes + dataBytes];
            WriteAscii(wav, 0, "RIFF");
            WriteInt32(wav, 4, 36 + dataBytes);
            WriteAscii(wav, 8, "WAVE");
            WriteAscii(wav, 12, "fmt ");
            WriteInt32(wav, 16, 16);
            WriteInt16(wav, 20, 1);
            WriteInt16(wav, 22, 2);
            WriteInt32(wav, 24, sampleRate);
            WriteInt32(wav, 28, sampleRate * BytesPerStereoFrame16);
            WriteInt16(wav, 32, BytesPerStereoFrame16);
            WriteInt16(wav, 34, 16);
            WriteAscii(wav, 36, "data");
            WriteInt32(wav, 40, dataBytes);
            WriteStereo16BitLittleEndian(left, right, offset, count, wav, WavHeaderBytes);
            return wav;
        }

        private static short ToPcm16(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return 0;
            if (value > 1f) value = 1f;
            else if (value < -1f) value = -1f;
            double scaled = Math.Round(value * 32767.0);
            if (scaled > 32767.0) return short.MaxValue;
            if (scaled < -32767.0) return -short.MaxValue;
            return (short)scaled;
        }

        private static void WriteAscii(byte[] buffer, int offset, string value)
        {
            for (int i = 0; i < value.Length; i++)
            {
                buffer[offset + i] = (byte)value[i];
            }
        }

        private static void WriteInt16(byte[] buffer, int offset, int value)
        {
            buffer[offset] = (byte)(value & 0xFF);
            buffer[offset + 1] = (byte)((value >> 8) & 0xFF);
        }

        private static void WriteInt32(byte[] buffer, int offset, int value)
        {
            buffer[offset] = (byte)(value & 0xFF);
            buffer[offset + 1] = (byte)((value >> 8) & 0xFF);
            buffer[offset + 2] = (byte)((value >> 16) & 0xFF);
            buffer[offset + 3] = (byte)((value >> 24) & 0xFF);
        }
    }

    /// <summary>
    /// Shared pull-driven retro audio service. It validates/prepares note
    /// sequences on request threads, keeps at most one pending replacement
    /// (latest request wins), renders fixed blocks into preallocated buffers and
    /// pushes them to the host output. No background threads are created.
    /// </summary>
    public sealed class SharedRetroAudioService : IRetroAudioService
    {
        public const int DefaultBlockFrames = 512;
        public const int MaxPendingRequests = 1;

        private readonly object sync = new object();
        private readonly SharedAudioMixer mixer = new SharedAudioMixer();
        private readonly IAudioOutput output;
        private readonly IFmSynth fmSynth;
        private readonly FmClipScheduler fmScheduler;
        private readonly string fmUnavailableDiagnostic;
        private readonly float[] left;
        private readonly float[] right;
        private readonly int blockFrames;
        private PcSpeakerSequence pendingSequence;
        private FmPreparedClip pendingFmClip;
        private bool disposed;
        private bool supported;
        private string lastError;

        public SharedRetroAudioService(IAudioOutput output)
            : this(output, new StubFmSynth(), null, DefaultBlockFrames)
        {
        }

        public SharedRetroAudioService(IAudioOutput output, int blockFrames)
            : this(output, new StubFmSynth(), null, blockFrames)
        {
        }

        public SharedRetroAudioService(IAudioOutput output, IFmSynth fmSynth)
            : this(output, fmSynth, null, DefaultBlockFrames)
        {
        }

        public SharedRetroAudioService(IAudioOutput output, IFmSynth fmSynth, string fmUnavailableDiagnostic)
            : this(output, fmSynth, fmUnavailableDiagnostic, DefaultBlockFrames)
        {
        }

        public SharedRetroAudioService(
            IAudioOutput output,
            IFmSynth fmSynth,
            string fmUnavailableDiagnostic,
            int blockFrames)
        {
            if (blockFrames <= 0)
            {
                throw new ArgumentOutOfRangeException("blockFrames");
            }
            if (blockFrames > 8192)
            {
                throw new ArgumentOutOfRangeException("blockFrames");
            }

            this.output = output;
            this.blockFrames = blockFrames;
            this.fmSynth = fmSynth ?? new StubFmSynth();
            this.fmUnavailableDiagnostic = string.IsNullOrEmpty(fmUnavailableDiagnostic)
                ? "synth_bgm unavailable: FM synthesis stubbed (silent) on this host."
                : fmUnavailableDiagnostic;
            fmScheduler = new FmClipScheduler(this.fmSynth);
            mixer.SetChannelSource(RetroAudioChannel.Synth, fmScheduler);

            if (output == null)
            {
                lastError = "No audio output is available.";
            }
            else if (output.SampleRate != SharedAudioMixer.SampleRate)
            {
                lastError = "Audio output sample rate " + output.SampleRate
                    + " does not match the shared mixer sample rate " + SharedAudioMixer.SampleRate + ".";
            }
            else
            {
                supported = true;
                left = new float[blockFrames];
                right = new float[blockFrames];
            }
        }

        public bool IsSupported
        {
            get { lock (sync) { return supported && !disposed; } }
        }

        public string LastError
        {
            get { lock (sync) { return lastError; } }
        }

        public float Volume
        {
            get { lock (sync) { return mixer.MasterVolume; } }
            set { lock (sync) { mixer.MasterVolume = value; } }
        }

        public bool IsMuted
        {
            get { lock (sync) { return mixer.IsMuted; } }
            set { lock (sync) { mixer.IsMuted = value; } }
        }

        public bool FmSynthAvailable
        {
            get
            {
                lock (sync)
                {
                    return !disposed && supported && fmSynth != null && fmSynth.IsAvailable;
                }
            }
        }

        public string FmSynthDiagnostic
        {
            get
            {
                lock (sync)
                {
                    if (fmSynth == null || !fmSynth.IsAvailable) return fmUnavailableDiagnostic;
                    if (!supported) return lastError ?? "Audio output is not available.";
                    return null;
                }
            }
        }

        public float FmVolume
        {
            get { lock (sync) { return mixer.GetChannelVolume(RetroAudioChannel.Synth); } }
            set { lock (sync) { mixer.SetChannelVolume(RetroAudioChannel.Synth, value); } }
        }

        public bool FmMuted
        {
            get { lock (sync) { return mixer.IsChannelMuted(RetroAudioChannel.Synth); } }
            set { lock (sync) { mixer.SetChannelMuted(RetroAudioChannel.Synth, value); } }
        }

        public int PendingRequestCount
        {
            get { lock (sync) { return pendingSequence == null ? 0 : 1; } }
        }

        public int PendingFmRequestCount
        {
            get { lock (sync) { return pendingFmClip == null ? 0 : 1; } }
        }

        public int BlockFrames { get { return blockFrames; } }
        public SharedAudioMixer Mixer { get { return mixer; } }

        public void PlayNotes(int[,] sheet)
        {
            lock (sync)
            {
                if (disposed)
                {
                    lastError = "Audio service is disposed.";
                    return;
                }
                string validationError;
                if (!NoteSheetValidator.TryValidate(sheet, out validationError))
                {
                    lastError = validationError;
                    return;
                }
                if (!supported || output == null)
                {
                    lastError = lastError ?? "Audio output is not available.";
                    return;
                }

                int rows = sheet.GetLength(0);
                if (rows == 0)
                {
                    pendingSequence = null;
                    lastError = null;
                    return;
                }

                PcSpeakerNote[] notes = new PcSpeakerNote[rows];
                for (int i = 0; i < rows; i++)
                {
                    notes[i] = new PcSpeakerNote(sheet[i, 0], sheet[i, 1]);
                }
                PlayPreparedLocked(PcSpeakerSynth.Prepare(notes));
            }
        }

        public void PlaySequence(PcSpeakerNote[] notes)
        {
            lock (sync)
            {
                if (disposed)
                {
                    lastError = "Audio service is disposed.";
                    return;
                }
                string validationError;
                if (!PcSpeakerSynth.TryValidateSequence(notes, out validationError))
                {
                    lastError = validationError;
                    return;
                }
                if (!supported || output == null)
                {
                    lastError = lastError ?? "Audio output is not available.";
                    return;
                }
                if (notes.Length == 0)
                {
                    pendingSequence = null;
                    lastError = null;
                    return;
                }
                PlayPreparedLocked(PcSpeakerSynth.Prepare(notes));
            }
        }

        private void PlayPreparedLocked(PcSpeakerSequence prepared)
        {
            pendingSequence = prepared;
            lastError = null;
            try
            {
                output.Start();
            }
            catch (Exception ex)
            {
                pendingSequence = null;
                supported = false;
                mixer.StopAll();
                lastError = "Audio playback failed: " + ex.Message;
            }
        }

        public void PlayFmClip(FmClip clip)
        {
            lock (sync)
            {
                if (disposed)
                {
                    lastError = "Audio service is disposed.";
                    return;
                }
                if (clip == null)
                {
                    lastError = "FM clip is null.";
                    return;
                }
                if (fmSynth == null || !fmSynth.IsAvailable)
                {
                    lastError = fmUnavailableDiagnostic;
                    return;
                }
                if (!supported || output == null)
                {
                    lastError = lastError ?? "Audio output is not available.";
                    return;
                }

                FmPreparedClip prepared;
                string preparationError;
                if (!FmClipScheduler.TryPrepare(
                    clip, SharedAudioMixer.SampleRate, out prepared, out preparationError))
                {
                    lastError = preparationError;
                    return;
                }

                pendingFmClip = prepared;
                lastError = null;
                try
                {
                    output.Start();
                }
                catch (Exception ex)
                {
                    pendingFmClip = null;
                    supported = false;
                    mixer.StopAll();
                    lastError = "Audio playback failed: " + ex.Message;
                }
            }
        }

        public void StopFm()
        {
            lock (sync)
            {
                if (disposed) return;
                pendingFmClip = null;
                mixer.StopChannel(RetroAudioChannel.Synth);
            }
        }

        public void Stop()
        {
            lock (sync)
            {
                if (disposed) return;
                pendingSequence = null;
                pendingFmClip = null;
                mixer.StopAll();
                if (output == null) return;
                try
                {
                    output.Stop();
                }
                catch (Exception ex)
                {
                    lastError = "Audio stop failed: " + ex.Message;
                }
            }
        }

        /// <summary>
        /// Render and submit one fixed block to the host output. Called from the
        /// host's audio buffer-needed callback or deterministically from tests.
        /// </summary>
        public bool Pump()
        {
            lock (sync)
            {
                if (disposed || !supported || output == null)
                {
                    return false;
                }
                if (pendingSequence != null)
                {
                    mixer.Beeper.Play(pendingSequence);
                    pendingSequence = null;
                }
                if (pendingFmClip != null)
                {
                    try
                    {
                        fmScheduler.Start(pendingFmClip);
                    }
                    catch (Exception ex)
                    {
                        lastError = "FM synth failed: " + ex.Message;
                        fmScheduler.Stop();
                    }
                    pendingFmClip = null;
                }
                mixer.Render(left, right, 0, blockFrames);
                try
                {
                    output.Submit(left, right, 0, blockFrames);
                    return true;
                }
                catch (Exception ex)
                {
                    supported = false;
                    mixer.StopAll();
                    lastError = "Audio output failed: " + ex.Message;
                    return false;
                }
            }
        }

        public void Dispose()
        {
            lock (sync)
            {
                if (disposed) return;
                disposed = true;
                supported = false;
                pendingSequence = null;
                pendingFmClip = null;
                mixer.StopAll();
                if (output != null)
                {
                    try
                    {
                        output.Stop();
                    }
                    catch (Exception)
                    {
                        // Shutdown must continue to release the output.
                    }
                    try
                    {
                        output.Dispose();
                    }
                    catch (Exception ex)
                    {
                        lastError = "Audio shutdown failed: " + ex.Message;
                    }
                }
                if (fmSynth != null)
                {
                    try
                    {
                        fmSynth.Dispose();
                    }
                    catch (Exception ex)
                    {
                        lastError = "FM shutdown failed: " + ex.Message;
                    }
                }
            }
        }
    }
}
