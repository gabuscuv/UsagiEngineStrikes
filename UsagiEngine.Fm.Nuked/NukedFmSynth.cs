using System;
using _4thof4th;
using NukedOPL3Sharp;

namespace UsagiEngine.Fm.Nuked
{
    /// <summary>
    /// Apache-2.0 adapter over the unmodified, separately loaded
    /// NukedOPL3Sharp.dll chip core. It implements the engine-owned IFmSynth
    /// boundary and never exposes Nuked types to Core or game code.
    /// </summary>
    public sealed class NukedFmSynth : IFmSynth
    {
        private const int MaxChannels = RetroAudioContract.MaxFmVoices;
        private const byte KeyOnBit = 0x20;

        private readonly Opl3Chip chip;
        private readonly int sampleRate;
        private readonly FmPatch[] patches = new FmPatch[MaxChannels];
        private readonly byte[] a0Values = new byte[MaxChannels];
        private readonly byte[] b0BaseValues = new byte[MaxChannels];
        private readonly bool[] active = new bool[MaxChannels];
        private readonly bool[] fourOpVoice = new bool[MaxChannels];
        private short[] streamBuffer = new short[SharedRetroAudioService.DefaultBlockFrames * 2];
        private int fourOpMask;
        private bool disposed;

        public NukedFmSynth()
            : this(SharedAudioMixer.SampleRate)
        {
        }

        public NukedFmSynth(int sampleRate)
        {
            if (sampleRate < 8000 || sampleRate > 192000)
            {
                throw new ArgumentOutOfRangeException("sampleRate");
            }
            this.sampleRate = sampleRate;
            chip = new Opl3Chip();
            Reset();
        }

        public int SampleRate { get { return sampleRate; } }
        public SynthCapabilities Capabilities
        {
            get { return SynthCapabilities.Patches | SynthCapabilities.RawRegisters | SynthCapabilities.Panning; }
        }
        public bool IsAvailable { get { return !disposed; } }

        public void Reset()
        {
            if (disposed) return;
            chip.Reset((uint)sampleRate);
            chip.WriteRegister(0x105, 1);
            chip.WriteRegister(0x104, 0);
            fourOpMask = 0;
            for (int i = 0; i < MaxChannels; i++)
            {
                patches[i] = null;
                a0Values[i] = 0;
                b0BaseValues[i] = 0;
                active[i] = false;
                fourOpVoice[i] = false;
            }
        }

        public void SetPatch(int channel, FmPatch patch)
        {
            if (disposed || channel < 0 || channel >= MaxChannels || patch == null) return;
            if (active[channel]) NoteOffInternal(channel);

            FmPatch stored = patch.Clone();
            bool fourOp = stored.OperatorCount >= 4;
            if (fourOp)
            {
                int bit;
                if (!TryGetFourOpBit(channel, out bit))
                {
                    fourOp = false;
                }
                else
                {
                    fourOpMask |= 1 << bit;
                    chip.WriteRegister(0x104, (byte)fourOpMask);
                }
            }
            else
            {
                int bit;
                if (TryGetFourOpBit(channel, out bit))
                {
                    fourOpMask &= ~(1 << bit);
                    chip.WriteRegister(0x104, (byte)fourOpMask);
                }
            }

            patches[channel] = stored;
            fourOpVoice[channel] = fourOp;
            WritePatchRegisters(channel, stored, fourOp, 127, 50);
        }

        public void NoteOn(int channel, double frequencyHz, byte velocity, int panPercent)
        {
            if (disposed || channel < 0 || channel >= MaxChannels) return;
            FmPatch patch = patches[channel];
            if (patch == null || double.IsNaN(frequencyHz) || double.IsInfinity(frequencyHz) || frequencyHz <= 0.0)
            {
                return;
            }
            if (frequencyHz > 20000.0) frequencyHz = 20000.0;
            bool fourOp = fourOpVoice[channel];
            WritePatchRegisters(channel, patch, fourOp, velocity, panPercent);

            int block;
            int fnum = FrequencyToFnumBlock(frequencyHz, out block);
            byte a0 = (byte)(fnum & 0xFF);
            byte b0Base = (byte)(((block & 7) << 2) | ((fnum >> 8) & 3));
            a0Values[channel] = a0;
            b0BaseValues[channel] = b0Base;

            chip.WriteRegister((ushort)ChannelRegister(channel, 0xA0), a0);
            chip.WriteRegister((ushort)ChannelRegister(channel, 0xB0), (byte)(b0Base | KeyOnBit));
            active[channel] = true;
        }

        public void NoteOff(int channel)
        {
            if (disposed || channel < 0 || channel >= MaxChannels) return;
            NoteOffInternal(channel);
        }

        public void WriteRegister(int address, byte value)
        {
            if (disposed || address < 0 || address > 0x1FF) return;
            chip.WriteRegister((ushort)address, value);
        }

        public void Render(float[] left, float[] right, int offset, int count)
        {
            if (left == null) throw new ArgumentNullException("left");
            if (right == null) throw new ArgumentNullException("right");
            if (offset < 0 || count < 0 || offset > left.Length - count || offset > right.Length - count)
            {
                throw new ArgumentOutOfRangeException("count");
            }
            if (disposed)
            {
                Array.Clear(left, offset, count);
                Array.Clear(right, offset, count);
                return;
            }
            if (count == 0) return;

            int samples = checked(count * 2);
            if (streamBuffer.Length < samples)
            {
                streamBuffer = new short[samples];
            }
            chip.GenerateStream(streamBuffer.AsSpan(0, samples));
            for (int i = 0; i < count; i++)
            {
                left[offset + i] = streamBuffer[i * 2] / 32768f;
                right[offset + i] = streamBuffer[i * 2 + 1] / 32768f;
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Array.Clear(patches, 0, patches.Length);
        }

        private void NoteOffInternal(int channel)
        {
            if (!active[channel]) return;
            active[channel] = false;
            byte b0 = (byte)(b0BaseValues[channel] & ~KeyOnBit);
            chip.WriteRegister((ushort)ChannelRegister(channel, 0xB0), b0);
        }

        private void WritePatchRegisters(int channel, FmPatch patch, bool fourOp, byte velocity, int panPercent)
        {
            int attenuation = (127 - ClampInt(velocity, 0, 127)) >> 2;
            int operatorCount = fourOp ? 4 : 2;
            int partner = 0;
            if (fourOp) TryGetFourOpPartner(channel, out partner);
            for (int opIndex = 0; opIndex < operatorCount; opIndex++)
            {
                int targetChannel = (fourOp && opIndex >= 2) ? partner : channel;
                int localOp = (fourOp && opIndex >= 2) ? opIndex - 2 : opIndex;
                FmOperatorPatch op = patch.Operators != null && opIndex < patch.Operators.Length && patch.Operators[opIndex] != null
                    ? patch.Operators[opIndex]
                    : new FmOperatorPatch();
                int totalLevel = ClampInt(op.TotalLevel, 0, 63);
                if (IsCarrier(opIndex, patch)) totalLevel = ClampInt(totalLevel + attenuation, 0, 63);
                byte reg20 = (byte)((op.Tremolo ? 0x80 : 0) | (op.Vibrato ? 0x40 : 0)
                    | (op.Sustain ? 0x20 : 0) | (op.KeyScaleRate ? 0x10 : 0) | (op.Multiplier & 0x0F));
                byte reg40 = (byte)(((op.KeyScaleLevel & 0x03) << 6) | totalLevel);
                byte reg60 = (byte)(((op.AttackRate & 0x0F) << 4) | (op.DecayRate & 0x0F));
                byte reg80 = (byte)(((op.SustainLevel & 0x0F) << 4) | (op.ReleaseRate & 0x0F));
                byte regE0 = (byte)(op.Waveform & 0x07);
                chip.WriteRegister((ushort)OperatorRegister(targetChannel, localOp, 0x20), reg20);
                chip.WriteRegister((ushort)OperatorRegister(targetChannel, localOp, 0x40), reg40);
                chip.WriteRegister((ushort)OperatorRegister(targetChannel, localOp, 0x60), reg60);
                chip.WriteRegister((ushort)OperatorRegister(targetChannel, localOp, 0x80), reg80);
                chip.WriteRegister((ushort)OperatorRegister(targetChannel, localOp, 0xE0), regE0);
            }

            bool left = patch.OutputLeft;
            bool right = patch.OutputRight;
            if (panPercent <= 10) right = false;
            else if (panPercent >= 90) left = false;
            if (!left && !right)
            {
                left = true;
                right = true;
            }
            byte c0 = (byte)(((ClampInt(patch.Feedback, 0, 7) & 7) << 1)
                | (patch.Algorithm != 0 ? 1 : 0)
                | (left ? 0x10 : 0) | (right ? 0x20 : 0));
            chip.WriteRegister((ushort)ChannelRegister(channel, 0xC0), c0);
            if (fourOp)
            {
                int partnerChannel;
                if (TryGetFourOpPartner(channel, out partnerChannel))
                {
                    chip.WriteRegister((ushort)ChannelRegister(partnerChannel, 0xC0), c0);
                }
            }
        }

        private static bool IsCarrier(int opIndex, FmPatch patch)
        {
            if (patch.OperatorCount >= 4)
            {
                return opIndex >= 2;
            }
            if ((patch.Algorithm & 1) != 0)
            {
                return true;
            }
            return opIndex == 1;
        }

        private static int FrequencyToFnumBlock(double frequencyHz, out int block)
        {
            double fnum = frequencyHz * 1048576.0 / 49716.0;
            block = 0;
            while (fnum > 1023.0 && block < 7)
            {
                fnum *= 0.5;
                block++;
            }
            if (fnum > 1023.0) fnum = 1023.0;
            int result = (int)Math.Round(fnum);
            if (result < 0) result = 0;
            if (result > 1023) result = 1023;
            return result;
        }

        private static int ChannelRegister(int channel, int baseRegister)
        {
            int bank = channel >= 9 ? 1 : 0;
            int index = channel - bank * 9;
            return (bank << 8) + baseRegister + index;
        }

        private static int OperatorRegister(int channel, int localOperator, int baseRegister)
        {
            int bank = channel >= 9 ? 1 : 0;
            int index = channel - bank * 9;
            int offset = (index / 3) * 6 + (index % 3) + localOperator * 3;
            return (bank << 8) + baseRegister + offset;
        }

        private static bool TryGetFourOpPartner(int channel, out int partner)
        {
            partner = 0;
            if (channel >= 0 && channel <= 2)
            {
                partner = channel + 3;
                return true;
            }
            if (channel >= 9 && channel <= 11)
            {
                partner = channel + 3;
                return true;
            }
            return false;
        }

        private static bool TryGetFourOpBit(int channel, out int bit)
        {
            bit = -1;
            if (channel >= 0 && channel <= 2)
            {
                bit = channel;
                return true;
            }
            if (channel >= 9 && channel <= 11)
            {
                bit = channel - 6;
                return true;
            }
            return false;
        }

        private static int ClampInt(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
