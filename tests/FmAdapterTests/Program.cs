using System;
using System.Collections.Generic;
using System.IO;
using _4thof4th;
using UsagiEngine.Fm.Nuked;

namespace FmAdapterTests
{
    internal static class Program
    {
        private const ulong DirectGolden = 3757391022866808374UL;
        private const ulong SchedulerGolden = 3506527979708142285UL;

        private static int Main(string[] args)
        {
            int passed = 0;
            int failed = 0;
            Run("Nuked_render_is_deterministic_and_matches_golden", RenderDeterministicAndGolden, ref passed, ref failed);
            Run("Nuked_panning_and_stereo_controls", PanningAndStereo, ref passed, ref failed);
            Run("Nuked_reset_noteoff_pitch_and_4op", ResetNoteOffPitchAndFourOp, ref passed, ref failed);
            Run("Nuked_scheduler_reference_clip_and_loop", SchedulerReferenceClipAndLoop, ref passed, ref failed);
            Run("Nuked_shared_service_mixes_beeper_and_fm_bounded", SharedServiceMixBounded, ref passed, ref failed);
            Console.WriteLine();
            Console.WriteLine("FM adapter tests run: " + (passed + failed) + ", passed: " + passed + ", failed: " + failed);
            return failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test, ref int passed, ref int failed)
        {
            try
            {
                test();
                passed++;
                Console.WriteLine("PASS " + name);
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine("FAIL " + name);
                Console.WriteLine("     " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        private static FmOperatorPatch Op(int mult, int tl, int ar, int dr, int sl, int rr, int wave)
        {
            return new FmOperatorPatch
            {
                Multiplier = mult,
                TotalLevel = tl,
                AttackRate = ar,
                DecayRate = dr,
                SustainLevel = sl,
                ReleaseRate = rr,
                Waveform = wave
            };
        }

        private static FmPatch Patch2Op()
        {
            FmPatch patch = new FmPatch();
            patch.OperatorCount = 2;
            patch.Algorithm = 0;
            patch.Feedback = 0;
            patch.Operators[0] = Op(0, 16, 15, 0, 7, 7, 0);
            patch.Operators[0].Tremolo = true;
            patch.Operators[0].Vibrato = true;
            patch.Operators[1] = Op(1, 0, 15, 0, 7, 7, 0);
            return patch;
        }

        private static FmPatch Patch4Op()
        {
            FmPatch patch = new FmPatch();
            patch.OperatorCount = 4;
            patch.Algorithm = 0;
            patch.Feedback = 3;
            patch.Operators[0] = Op(1, 12, 15, 0, 4, 8, 0);
            patch.Operators[1] = Op(2, 14, 15, 0, 4, 8, 0);
            patch.Operators[2] = Op(1, 10, 15, 0, 4, 8, 0);
            patch.Operators[3] = Op(3, 0, 15, 0, 4, 8, 0);
            return patch;
        }

        private static byte[] RenderPcm(NukedFmSynth synth, int frames)
        {
            float[] left = new float[frames];
            float[] right = new float[frames];
            synth.Render(left, right, 0, frames);
            for (int i = 0; i < frames; i++)
            {
                Check(!float.IsNaN(left[i]) && !float.IsInfinity(left[i]), "left sample finite");
                Check(!float.IsNaN(right[i]) && !float.IsInfinity(right[i]), "right sample finite");
                Check(Math.Abs(left[i]) <= 1.0001f && Math.Abs(right[i]) <= 1.0001f, "sample not clipped");
            }
            byte[] pcm = new byte[frames * PcmAudioConverter.BytesPerStereoFrame16];
            PcmAudioConverter.WriteStereo16BitLittleEndian(left, right, 0, frames, pcm, 0);
            return pcm;
        }

        private static ulong HashBytes(byte[] data)
        {
            ulong hash = 14695981039346656037UL;
            for (int i = 0; i < data.Length; i++)
            {
                hash ^= data[i];
                hash *= 1099511628211UL;
            }
            return hash;
        }

        private static void SumAbs(float[] left, float[] right, out double leftSum, out double rightSum)
        {
            leftSum = 0;
            rightSum = 0;
            for (int i = 0; i < left.Length; i++)
            {
                leftSum += Math.Abs(left[i]);
                rightSum += Math.Abs(right[i]);
            }
        }

        private static void RenderDeterministicAndGolden()
        {
            NukedFmSynth first = new NukedFmSynth(44100);
            NukedFmSynth second = new NukedFmSynth(44100);
            first.SetPatch(0, Patch2Op());
            second.SetPatch(0, Patch2Op());
            first.NoteOn(0, 440.0, 100, 50);
            second.NoteOn(0, 440.0, 100, 50);
            byte[] pcmOne = RenderPcm(first, 4096);
            byte[] pcmTwo = RenderPcm(second, 4096);
            Check(pcmOne.Length == pcmTwo.Length, "same length");
            for (int i = 0; i < pcmOne.Length; i++)
            {
                Check(pcmOne[i] == pcmTwo[i], "deterministic PCM mismatch at byte " + i);
            }
            bool nonZero = false;
            for (int i = 0; i < pcmOne.Length; i++)
            {
                if (pcmOne[i] != 0) { nonZero = true; break; }
            }
            Check(nonZero, "Nuked render should be non-silent");
            ulong hash = HashBytes(pcmOne);
            Console.WriteLine("  direct-golden=" + hash);
            Check(DirectGolden == hash, "direct PCM golden changed: expected " + DirectGolden + ", got " + hash);
            first.Dispose();
            second.Dispose();
        }

        private static void PanningAndStereo()
        {
            FmPatch patch = Patch2Op();
            int[] pans = { 0, 50, 100 };
            for (int i = 0; i < pans.Length; i++)
            {
                NukedFmSynth synth = new NukedFmSynth(44100);
                synth.SetPatch(0, patch);
                synth.NoteOn(0, 440.0, 100, pans[i]);
                float[] left = new float[2048];
                float[] right = new float[2048];
                synth.Render(left, right, 0, left.Length);
                double leftSum;
                double rightSum;
                SumAbs(left, right, out leftSum, out rightSum);
                if (pans[i] == 0)
                {
                    Check(leftSum > 0, "pan 0 has left audio");
                    Check(rightSum < 1e-9, "pan 0 is silent on right");
                }
                else if (pans[i] == 50)
                {
                    Check(leftSum > 0 && rightSum > 0, "pan 50 has both channels");
                }
                else
                {
                    Check(leftSum < 1e-9, "pan 100 is silent on left");
                    Check(rightSum > 0, "pan 100 has right audio");
                }
                synth.Dispose();
            }
        }

        private static void ResetNoteOffPitchAndFourOp()
        {
            NukedFmSynth synth = new NukedFmSynth(44100);
            synth.SetPatch(0, Patch2Op());
            synth.NoteOn(0, 440.0, 100, 50);
            byte[] before = RenderPcm(synth, 2048);
            ulong beforeHash = HashBytes(before);
            synth.NoteOff(0);
            byte[] afterOff = RenderPcm(synth, 4096);
            Check(beforeHash != HashBytes(afterOff), "NoteOff changes release output");

            synth.Reset();
            byte[] silent = RenderPcm(synth, 1024);
            for (int i = 0; i < silent.Length; i++)
            {
                Check(silent[i] == 0, "Reset silences chip");
            }

            synth.SetPatch(0, Patch2Op());
            synth.NoteOn(0, 440.0, 100, 50);
            byte[] note69 = RenderPcm(synth, 2048);
            synth.Reset();
            synth.SetPatch(0, Patch2Op());
            synth.NoteOn(0, 880.0, 100, 50);
            byte[] note81 = RenderPcm(synth, 2048);
            Check(HashBytes(note69) != HashBytes(note81), "pitch changes PCM");

            synth.Reset();
            synth.SetPatch(0, Patch4Op());
            synth.NoteOn(0, 440.0, 100, 50);
            float[] left = new float[2048];
            float[] right = new float[2048];
            synth.Render(left, right, 0, left.Length);
            double leftSum;
            double rightSum;
            SumAbs(left, right, out leftSum, out rightSum);
            Check(leftSum > 0 && rightSum > 0 && leftSum < 1e9 && rightSum < 1e9, "4-op patch renders finite audio");
            synth.Dispose();
        }

        private static FmClip LoadReferenceClip()
        {
            string path = Path.Combine(
                FindRepoRoot(), "4thof4th", "Content", "audio", "synth_clip.fmclip");
            FmClip clip;
            string error;
            Check(FmClipAssetLoader.TryLoadFile(
                Path.Combine(FindRepoRoot(), "4thof4th", "Content"), "audio/synth_clip", out clip, out error), error);
            Check(File.Exists(path), "runtime synth clip exists");
            return clip;
        }

        private static string FindRepoRoot()
        {
            string dir = AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(dir))
            {
                if (File.Exists(Path.Combine(dir, "4thof4th.sln"))) return dir;
                dir = Path.GetDirectoryName(dir);
            }
            throw new InvalidOperationException("Could not locate repository root.");
        }

        private static void SchedulerReferenceClipAndLoop()
        {
            FmClip clip = LoadReferenceClip();
            NukedFmSynth synth = new NukedFmSynth(44100);
            FmClipScheduler scheduler = new FmClipScheduler(synth);
            string error;
            Check(scheduler.TryLoad(clip, 44100, out error), error);
            float[] left = new float[8192];
            float[] right = new float[8192];
            scheduler.RenderAdd(left, right, 0, left.Length, SharedAudioMixer.ChannelHeadroomGain);
            byte[] pcm = new byte[left.Length * PcmAudioConverter.BytesPerStereoFrame16];
            PcmAudioConverter.WriteStereo16BitLittleEndian(left, right, 0, left.Length, pcm, 0);
            bool nonZero = false;
            for (int i = 0; i < left.Length; i++)
            {
                Check(!float.IsNaN(left[i]) && !float.IsNaN(right[i]), "scheduler output finite");
                Check(Math.Abs(left[i]) <= SharedAudioMixer.ChannelHeadroomGain + 0.0001f,
                    "scheduler headroom bound");
                if (left[i] != 0f || right[i] != 0f) nonZero = true;
            }
            Check(nonZero, "scheduler reference clip renders audio");
            Check(scheduler.IsPlaying, "reference clip loops");
            ulong hash = HashBytes(pcm);
            Console.WriteLine("  scheduler-golden=" + hash);
            Check(SchedulerGolden == hash, "scheduler PCM golden changed: expected " + SchedulerGolden + ", got " + hash);

            // Render through the first loop boundary into a second iteration.
            float[] later = new float[44100];
            float[] laterR = new float[44100];
            scheduler.RenderAdd(later, laterR, 0, later.Length, SharedAudioMixer.ChannelHeadroomGain);
            bool laterNonZero = false;
            for (int i = 0; i < later.Length; i++)
            {
                if (later[i] != 0f || laterR[i] != 0f) laterNonZero = true;
                Check(!float.IsNaN(later[i]) && !float.IsNaN(laterR[i]), "looped output finite");
            }
            Check(laterNonZero, "looped playback continues after wrap");
            scheduler.Stop();
            Check(!scheduler.IsPlaying, "stop ends scheduler");
            synth.Dispose();
        }

        private sealed class FakeOutput : IAudioOutput
        {
            public int SampleRate { get { return SharedAudioMixer.SampleRate; } }
            public int Submits;
            public float[] LastLeft;
            public float[] LastRight;
            public void Start() { }
            public void Submit(float[] left, float[] right, int offset, int count)
            {
                Submits++;
                LastLeft = new float[count];
                LastRight = new float[count];
                Array.Copy(left, offset, LastLeft, 0, count);
                Array.Copy(right, offset, LastRight, 0, count);
            }
            public void Stop() { }
            public void Dispose() { }
        }

        private static void SharedServiceMixBounded()
        {
            FakeOutput output = new FakeOutput();
            NukedFmSynth synth = new NukedFmSynth(SharedAudioMixer.SampleRate);
            SharedRetroAudioService service = new SharedRetroAudioService(
                output, synth, null, SharedRetroAudioService.DefaultBlockFrames);
            Check(service.FmSynthAvailable, "modern Nuked FM should be available");
            service.PlayNotes(new int[,] { { 80, 500 } });
            service.PlayFmClip(LoadReferenceClip());
            for (int block = 0; block < 64; block++)
            {
                Check(service.Pump(), "pump should succeed");
                for (int i = 0; i < output.LastLeft.Length; i++)
                {
                    Check(!float.IsNaN(output.LastLeft[i]) && !float.IsNaN(output.LastRight[i]), "mixed finite");
                    Check(Math.Abs(output.LastLeft[i]) <= 1.0001f && Math.Abs(output.LastRight[i]) <= 1.0001f,
                        "mixed output clamped");
                }
            }
            Check(output.Submits == 64, "submitted every pump block");
            service.StopFm();
            Check(service.Pump(), "pump after StopFm");
            service.Dispose();
        }
    }
}
