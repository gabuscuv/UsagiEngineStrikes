using System;

namespace _4thof4th
{
    [Flags]
    public enum SynthCapabilities
    {
        None = 0,
        Patches = 1,
        RawRegisters = 2,
        Panning = 4
    }

    /// <summary>
    /// Engine-owned FM operator patch. The fields map to the common OPL/OPNA
    /// operator controls without exposing any chip-core types.
    /// </summary>
    public sealed class FmOperatorPatch
    {
        public int Multiplier;
        public bool Tremolo;
        public bool Vibrato;
        public bool Sustain;
        public bool KeyScaleRate;
        public int KeyScaleLevel;
        public int TotalLevel = 0x3F;
        public int AttackRate;
        public int DecayRate;
        public int SustainLevel;
        public int ReleaseRate;
        public int Waveform;

        public FmOperatorPatch Clone()
        {
            return new FmOperatorPatch
            {
                Multiplier = Multiplier,
                Tremolo = Tremolo,
                Vibrato = Vibrato,
                Sustain = Sustain,
                KeyScaleRate = KeyScaleRate,
                KeyScaleLevel = KeyScaleLevel,
                TotalLevel = TotalLevel,
                AttackRate = AttackRate,
                DecayRate = DecayRate,
                SustainLevel = SustainLevel,
                ReleaseRate = ReleaseRate,
                Waveform = Waveform
            };
        }
    }

    /// <summary>
    /// Engine-owned 4-operator FM patch DTO. Algorithm is 0 for FM or 1 for
    /// additive; feedback is 0..7; stereo flags are the channel output enables.
    /// </summary>
    public sealed class FmPatch
    {
        public const int MaxOperators = 4;

        public FmOperatorPatch[] Operators;
        public int OperatorCount = 2;
        public int Algorithm;
        public int Feedback;
        public bool OutputLeft = true;
        public bool OutputRight = true;

        public FmPatch()
        {
            Operators = new FmOperatorPatch[MaxOperators];
            for (int i = 0; i < Operators.Length; i++)
            {
                Operators[i] = new FmOperatorPatch();
            }
        }

        public FmPatch Clone()
        {
            FmPatch copy = new FmPatch();
            copy.OperatorCount = OperatorCount;
            copy.Algorithm = Algorithm;
            copy.Feedback = Feedback;
            copy.OutputLeft = OutputLeft;
            copy.OutputRight = OutputRight;
            for (int i = 0; i < MaxOperators; i++)
            {
                copy.Operators[i] = Operators != null && Operators[i] != null
                    ? Operators[i].Clone()
                    : new FmOperatorPatch();
            }
            return copy;
        }
    }

    /// <summary>
    /// OPNA-forward FM synthesizer boundary. Implementations may be OPL3
    /// adapters (modern host), a silent stub (legacy host) or a future YM2608
    /// backend. No MonoGame, Nuked or Span types appear in this contract.
    /// </summary>
    public interface IFmSynth : IDisposable
    {
        int SampleRate { get; }
        SynthCapabilities Capabilities { get; }
        bool IsAvailable { get; }

        void Reset();
        void SetPatch(int channel, FmPatch patch);
        void NoteOn(int channel, double frequencyHz, byte velocity, int panPercent);
        void NoteOff(int channel);
        void WriteRegister(int address, byte value);
        void Render(float[] left, float[] right, int offset, int count);
    }

    /// <summary>
    /// Legacy / unavailable silent FM backend. All control calls are safe
    /// no-ops and Render writes silence; no threads, timers or devices open.
    /// </summary>
    public sealed class StubFmSynth : IFmSynth
    {
        private readonly int sampleRate;

        public StubFmSynth()
            : this(SharedAudioMixer.SampleRate)
        {
        }

        public StubFmSynth(int sampleRate)
        {
            this.sampleRate = sampleRate > 0 ? sampleRate : SharedAudioMixer.SampleRate;
        }

        public int SampleRate { get { return sampleRate; } }
        public SynthCapabilities Capabilities { get { return SynthCapabilities.None; } }
        public bool IsAvailable { get { return false; } }

        public void Reset() { }

        public void SetPatch(int channel, FmPatch patch) { }

        public void NoteOn(int channel, double frequencyHz, byte velocity, int panPercent) { }

        public void NoteOff(int channel) { }

        public void WriteRegister(int address, byte value) { }

        public void Render(float[] left, float[] right, int offset, int count)
        {
            if (left != null && offset >= 0 && count > 0 && offset < left.Length)
            {
                Array.Clear(left, offset, Math.Min(count, left.Length - offset));
            }
            if (right != null && offset >= 0 && count > 0 && offset < right.Length)
            {
                Array.Clear(right, offset, Math.Min(count, right.Length - offset));
            }
        }

        public void Dispose()
        {
        }
    }
}
