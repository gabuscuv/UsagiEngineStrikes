using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using _4thof4th;
using _4thof4th.GameStates;

namespace CharacterizationTests
{
    internal static class AudioPlaybackTests
    {
        public static void Register(List<KeyValuePair<string, Action>> tests)
        {
            tests.AddTest("AudioPcSpeaker_reference_sequences_render_exact_durations_and_frequencies", ReferenceSequencesRender);
            tests.AddTest("AudioPcSpeaker_supports_rests_boundaries_and_rejects_invalid_values", RestsBoundariesAndInvalidValues);
            tests.AddTest("AudioSharedMixer_mixes_channels_with_headroom_volume_mute_and_nan_safety", MixerMixesChannels);
            tests.AddTest("AudioSharedRetroAudioService_validates_and_contains_output_failures", ServiceValidatesAndContainsFailures);
            tests.AddTest("AudioSharedRetroAudioService_retrigger_is_bounded_and_shutdown_is_idempotent", RetriggerBoundedAndShutdown);
            tests.AddTest("AudioPcmConverter_renders_deterministic_wav_and_clamps_invalid_samples", PcmConverterWavAndClamping);
            tests.AddTest("AudioGameHooks_stop_audio_on_screen_transitions_and_shutdown", ScreenHooksStopAudio);
            tests.AddTest("AudioSource_has_no_ConsoleBeep_or_audio_threads", SourceHasNoConsoleBeepOrThreads);
        }

        private sealed class FakeAudioOutput : IAudioOutput
        {
            public int ConfiguredSampleRate = SharedAudioMixer.SampleRate;
            public int StartCount;
            public int StopCount;
            public int SubmitCount;
            public int DisposeCount;
            public bool FailStart;
            public bool FailSubmit;
            public float[] LastLeft;
            public float[] LastRight;

            public int SampleRate { get { return ConfiguredSampleRate; } }

            public void Start()
            {
                StartCount++;
                if (FailStart) throw new InvalidOperationException("no audio device");
            }

            public void Submit(float[] left, float[] right, int offset, int count)
            {
                SubmitCount++;
                if (FailSubmit) throw new InvalidOperationException("device write failed");
                LastLeft = new float[count];
                LastRight = new float[count];
                Array.Copy(left, offset, LastLeft, 0, count);
                Array.Copy(right, offset, LastRight, 0, count);
            }

            public void Stop()
            {
                StopCount++;
            }

            public void Dispose()
            {
                DisposeCount++;
            }
        }

        private sealed class ConstantAudioSource : IAudioSource
        {
            public float Value;
            public int StopCount;
            public bool IsPlaying { get { return true; } }

            public ConstantAudioSource(float value)
            {
                Value = value;
            }

            public void Stop()
            {
                StopCount++;
            }

            public void RenderAdd(float[] left, float[] right, int offset, int count, float gain)
            {
                for (int i = 0; i < count; i++)
                {
                    float sample = Value * gain;
                    left[offset + i] += sample;
                    right[offset + i] += sample;
                }
            }
        }

        private static string ReferenceAudioPath(string name)
        {
            return Path.Combine(RepositoryFixtures.FindRepoRoot(), "docs", "audio", name);
        }

        private static List<PcSpeakerNote> ParseReferenceSheet(string text)
        {
            string[] rows = text.Split(';');
            List<PcSpeakerNote> notes = new List<PcSpeakerNote>();
            for (int i = 0; i < rows.Length; i++)
            {
                string[] parts = rows[i].Split(',');
                notes.Add(new PcSpeakerNote(int.Parse(parts[0]), int.Parse(parts[1])));
            }
            return notes;
        }

        private static void RenderPrepared(
            PcSpeakerSequence sequence,
            out float[] left,
            out float[] right)
        {
            left = new float[checked((int)sequence.TotalSamples)];
            right = new float[left.Length];
            PcSpeakerSynth synth = new PcSpeakerSynth();
            synth.Play(sequence);
            synth.RenderAdd(left, right, 0, left.Length, SharedAudioMixer.ChannelHeadroomGain);
            Assert.False(synth.IsPlaying, "sequence should finish at its exact sample boundary");
        }

        private static int CountTransitions(float[] samples)
        {
            bool previousPositive = samples[0] > 0f;
            int transitions = 0;
            for (int i = 1; i < samples.Length; i++)
            {
                bool positive = samples[i] > 0f;
                if (positive != previousPositive)
                {
                    transitions++;
                    previousPositive = positive;
                }
            }
            return transitions;
        }

        private static void AssertFiniteAndBounded(float[] samples, float limit)
        {
            for (int i = 0; i < samples.Length; i++)
            {
                float value = samples[i];
                Assert.False(float.IsNaN(value), "audio sample must not be NaN");
                Assert.False(float.IsInfinity(value), "audio sample must be finite");
                Assert.True(Math.Abs(value) <= limit + 0.0001f, "audio sample must stay within headroom");
            }
        }

        private static void ReferenceSequencesRender()
        {
            string[] lines = File.ReadAllLines(ReferenceAudioPath("reference-notes.txt"));
            int sheets = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                string[] parts = line.Split(new char[] { '|' }, 2);
                List<PcSpeakerNote> notes = ParseReferenceSheet(parts[1]);
                PcSpeakerSequence sequence = PcSpeakerSynth.Prepare(notes);
                float[] left;
                float[] right;
                RenderPrepared(sequence, out left, out right);
                long expectedSamples = 0;
                for (int note = 0; note < notes.Count; note++) expectedSamples += notes[note].DurationMs;
                expectedSamples = expectedSamples * SharedAudioMixer.SampleRate / 1000L;
                Assert.Equal(expectedSamples, (long)left.Length, parts[0] + " exact duration");
                AssertFiniteAndBounded(left, SharedAudioMixer.ChannelHeadroomGain);
                bool sawPositive = false;
                bool sawNegative = false;
                for (int s = 0; s < left.Length; s++)
                {
                    if (left[s] > 0f) sawPositive = true;
                    if (left[s] < 0f) sawNegative = true;
                }
                Assert.True(sawPositive && sawNegative, parts[0] + " square wave has both levels");
                sheets++;
            }
            Assert.Equal(3, sheets, "all reference note sheets rendered");

            int[] frequencies = { 32, 80, 98, 130, 146, 155 };
            for (int i = 0; i < frequencies.Length; i++)
            {
                PcSpeakerSequence sequence = PcSpeakerSynth.Prepare(
                    new PcSpeakerNote[] { new PcSpeakerNote(frequencies[i], 1000) });
                float[] left;
                float[] right;
                RenderPrepared(sequence, out left, out right);
                int expectedTransitions = frequencies[i] * 2;
                int actualTransitions = CountTransitions(left);
                Assert.True(
                    Math.Abs(actualTransitions - expectedTransitions) <= 2,
                    frequencies[i] + " Hz transitions: expected ~" + expectedTransitions + ", got " + actualTransitions);
                Assert.Equal(SharedAudioMixer.SampleRate, left.Length);
            }
        }

        private static void RestsBoundariesAndInvalidValues()
        {
            List<PcSpeakerNote> notes = new List<PcSpeakerNote>
            {
                new PcSpeakerNote(0, 50),
                new PcSpeakerNote(100, 20),
                new PcSpeakerNote(0, 10)
            };
            PcSpeakerSynth synth = new PcSpeakerSynth();
            PcSpeakerSequence sequence = PcSpeakerSynth.Prepare(notes);
            synth.Play(sequence);
            float[] left = new float[(int)sequence.TotalSamples];
            float[] right = new float[left.Length];
            synth.RenderAdd(left, right, 0, left.Length, SharedAudioMixer.ChannelHeadroomGain);

            int restOne = 50 * SharedAudioMixer.SampleRate / 1000;
            int toneEnd = 70 * SharedAudioMixer.SampleRate / 1000;
            for (int i = 0; i < restOne; i++)
            {
                Assert.Equal(0f, left[i], "leading rest is silent");
                Assert.Equal(0f, right[i], "leading rest is silent");
            }
            bool toneNonZero = false;
            for (int i = restOne; i < toneEnd; i++)
            {
                if (left[i] != 0f) toneNonZero = true;
                AssertFiniteAndBounded(left, SharedAudioMixer.ChannelHeadroomGain);
            }
            Assert.True(toneNonZero, "tone after rest is audible");
            for (int i = toneEnd; i < left.Length; i++)
            {
                Assert.Equal(0f, left[i], "trailing rest is silent");
            }

            string error;
            Assert.False(PcSpeakerSynth.TryValidateSequence(null, out error));
            Assert.False(PcSpeakerSynth.TryValidateSequence(
                new PcSpeakerNote[] { new PcSpeakerNote(-1, 10) }, out error));
            Assert.False(PcSpeakerSynth.TryValidateSequence(
                new PcSpeakerNote[] { new PcSpeakerNote(32768, 10) }, out error));
            Assert.False(PcSpeakerSynth.TryValidateSequence(
                new PcSpeakerNote[] { new PcSpeakerNote(80, 0) }, out error));
            Assert.False(PcSpeakerSynth.TryValidateSequence(
                new PcSpeakerNote[] { new PcSpeakerNote(80, 60001) }, out error));

            List<PcSpeakerNote> tooMany = new List<PcSpeakerNote>();
            for (int i = 0; i <= RetroAudioContract.MaxSheetRows; i++)
            {
                tooMany.Add(new PcSpeakerNote(80, 1));
            }
            Assert.False(PcSpeakerSynth.TryValidateSequence(tooMany, out error));

            List<PcSpeakerNote> tooLong = new List<PcSpeakerNote>();
            for (int i = 0; i < 6; i++)
            {
                tooLong.Add(new PcSpeakerNote(80, 60000));
            }
            Assert.False(PcSpeakerSynth.TryValidateSequence(tooLong, out error));
            Assert.True(PcSpeakerSynth.TryValidateSequence(
                new PcSpeakerNote[] { new PcSpeakerNote(1, 60000), new PcSpeakerNote(32767, 1) }, out error),
                error);
        }

        private static void MixerMixesChannels()
        {
            SharedAudioMixer mixer = new SharedAudioMixer();
            ConstantAudioSource synth = new ConstantAudioSource(1f);
            ConstantAudioSource pcm = new ConstantAudioSource(1f);
            mixer.SetChannelSource(RetroAudioChannel.Synth, synth);
            mixer.SetChannelSource(RetroAudioChannel.Pcm, pcm);
            mixer.Beeper.PlaySequence(new PcSpeakerNote[] { new PcSpeakerNote(80, 1000) });

            float[] left = new float[256];
            float[] right = new float[256];
            mixer.Render(left, right, 0, left.Length);
            AssertFiniteAndBounded(left, 0.75f);
            AssertFiniteAndBounded(right, 0.75f);
            bool sawThreeChannelSum = false;
            for (int i = 0; i < left.Length; i++)
            {
                if (left[i] > 0.70f) sawThreeChannelSum = true;
            }
            Assert.True(sawThreeChannelSum, "three channels sum with headroom");

            mixer.SetChannelMuted(RetroAudioChannel.Synth, true);
            mixer.SetChannelVolume(RetroAudioChannel.Pcm, 0f);
            mixer.Render(left, right, 0, left.Length);
            AssertFiniteAndBounded(left, SharedAudioMixer.ChannelHeadroomGain);
            for (int i = 0; i < left.Length; i++)
            {
                Assert.True(Math.Abs(left[i]) <= SharedAudioMixer.ChannelHeadroomGain + 0.0001f,
                    "muted/zero-volume channels contribute nothing");
            }

            mixer.IsMuted = true;
            mixer.Render(left, right, 0, left.Length);
            for (int i = 0; i < left.Length; i++) Assert.Equal(0f, left[i]);
            mixer.IsMuted = false;
            mixer.MasterVolume = float.NaN;
            mixer.Render(left, right, 0, left.Length);
            for (int i = 0; i < left.Length; i++) Assert.Equal(0f, left[i]);
            mixer.MasterVolume = 2f;
            Assert.Equal(1f, mixer.MasterVolume);
            mixer.MasterVolume = -1f;
            Assert.Equal(0f, mixer.MasterVolume);

            mixer.MasterVolume = 1f;
            mixer.SetChannelMuted(RetroAudioChannel.Synth, false);
            mixer.SetChannelVolume(RetroAudioChannel.Pcm, 1f);
            mixer.StopAll();
            Assert.True(synth.StopCount >= 1, "StopAll stops non-beeper sources");
            Assert.True(pcm.StopCount >= 1, "StopAll stops non-beeper sources");
            Assert.Throws<InvalidOperationException>(delegate
            {
                mixer.SetChannelSource(RetroAudioChannel.Beeper, synth);
            });
        }

        private static void ServiceValidatesAndContainsFailures()
        {
            FakeAudioOutput output = new FakeAudioOutput();
            SharedRetroAudioService service = new SharedRetroAudioService(output, 64);
            Assert.True(service.IsSupported);
            Assert.Null(service.LastError);

            service.PlayNotes(null);
            Assert.NotNull(service.LastError);
            service.PlayNotes(new int[1, 3]);
            Assert.NotNull(service.LastError);
            service.PlayNotes(new int[,] { { 0, 10 } });
            Assert.NotNull(service.LastError);
            service.PlayNotes(new int[,] { { 80, 0 } });
            Assert.NotNull(service.LastError);
            service.PlayNotes(new int[,] { { 32768, 10 } });
            Assert.NotNull(service.LastError);
            Assert.Equal(0, output.StartCount);
            Assert.Equal(0, output.SubmitCount);

            service.PlayNotes(new int[,] { { 32, 32 } });
            Assert.Null(service.LastError);
            Assert.Equal(1, output.StartCount);
            Assert.Equal(1, service.PendingRequestCount);
            Assert.Equal(0, output.SubmitCount, "no playback happens until the host pumps a block");
            Assert.True(service.Pump());
            Assert.Equal(1, output.SubmitCount);
            Assert.Equal(64, output.LastLeft.Length);
            AssertFiniteAndBounded(output.LastLeft, SharedAudioMixer.ChannelHeadroomGain);
            bool nonZero = false;
            for (int i = 0; i < output.LastLeft.Length; i++)
            {
                if (output.LastLeft[i] != 0f) nonZero = true;
            }
            Assert.True(nonZero, "valid note renders audio after pump");
            Assert.Equal(0, service.PendingRequestCount);

            service.Stop();
            Assert.Equal(1, output.StopCount);
            Assert.True(service.Pump());
            for (int i = 0; i < output.LastLeft.Length; i++)
            {
                Assert.Equal(0f, output.LastLeft[i], "stopped voice renders silence");
            }
            service.Dispose();
            service.Dispose();
            Assert.Equal(1, output.DisposeCount);
            Assert.False(service.IsSupported);
            Assert.False(service.Pump());

            FakeAudioOutput failingSubmit = new FakeAudioOutput();
            failingSubmit.FailSubmit = true;
            SharedRetroAudioService submitFailure = new SharedRetroAudioService(failingSubmit, 32);
            submitFailure.PlayNotes(new int[,] { { 80, 100 } });
            Assert.False(submitFailure.Pump());
            Assert.False(submitFailure.IsSupported);
            Assert.Contains("output failed", submitFailure.LastError);
            Assert.False(submitFailure.Pump());

            FakeAudioOutput failingStart = new FakeAudioOutput();
            failingStart.FailStart = true;
            SharedRetroAudioService startFailure = new SharedRetroAudioService(failingStart, 32);
            startFailure.PlayNotes(new int[,] { { 80, 100 } });
            Assert.False(startFailure.IsSupported);
            Assert.Contains("playback failed", startFailure.LastError);
            Assert.Equal(0, startFailure.PendingRequestCount);
            startFailure.Dispose();

            SharedRetroAudioService noOutput = new SharedRetroAudioService(null, 32);
            Assert.False(noOutput.IsSupported);
            Assert.NotNull(noOutput.LastError);
            noOutput.PlayNotes(new int[,] { { 80, 100 } });
            Assert.NotNull(noOutput.LastError);
            noOutput.Dispose();

            FakeAudioOutput wrongRate = new FakeAudioOutput();
            wrongRate.ConfiguredSampleRate = 8000;
            SharedRetroAudioService rateMismatch = new SharedRetroAudioService(wrongRate, 32);
            Assert.False(rateMismatch.IsSupported);
            Assert.Contains("sample rate", rateMismatch.LastError);
            rateMismatch.Dispose();
        }

        private static void RetriggerBoundedAndShutdown()
        {
            FakeAudioOutput outputA = new FakeAudioOutput();
            FakeAudioOutput outputB = new FakeAudioOutput();
            SharedRetroAudioService serviceA = new SharedRetroAudioService(outputA, 512);
            SharedRetroAudioService serviceB = new SharedRetroAudioService(outputB, 512);

            serviceA.PlayNotes(new int[,] { { 80, 1000 } });
            int[] frequencies = { 32, 98, 130, 146, 155, 80, 130, 155, 146, 98, 32, 130, 146, 155, 80 };
            for (int i = 0; i < frequencies.Length; i++)
            {
                serviceA.PlayNotes(new int[,] { { frequencies[i], 200 } });
                Assert.True(serviceA.PendingRequestCount <= SharedRetroAudioService.MaxPendingRequests,
                    "pending replacement slot stays bounded");
            }
            serviceA.PlayNotes(new int[,] { { 155, 200 } });
            serviceB.PlayNotes(new int[,] { { 155, 200 } });

            Assert.True(serviceA.Pump());
            Assert.True(serviceB.Pump());
            Assert.Equal(outputA.SubmitCount, 1);
            Assert.Equal(outputB.SubmitCount, 1);
            for (int i = 0; i < outputA.LastLeft.Length; i++)
            {
                Assert.Equal(outputB.LastLeft[i], outputA.LastLeft[i], "latest request wins");
                Assert.Equal(outputB.LastRight[i], outputA.LastRight[i], "latest request wins");
            }

            serviceA.PlayNotes(new int[,] { { 80, 1000 } });
            serviceA.Stop();
            Assert.Equal(0, serviceA.PendingRequestCount);
            Assert.True(serviceA.Pump());
            for (int i = 0; i < outputA.LastLeft.Length; i++)
            {
                Assert.Equal(0f, outputA.LastLeft[i], "stop clears pending and active voice");
            }

            serviceA.Dispose();
            serviceA.Dispose();
            Assert.Equal(1, outputA.DisposeCount);
            Assert.False(serviceA.IsSupported);
            Assert.False(serviceA.Pump());
            serviceA.PlayNotes(new int[,] { { 80, 100 } });
            Assert.Contains("disposed", serviceA.LastError);
            serviceB.Dispose();
        }

        private static short ReadInt16(byte[] data, int offset)
        {
            return (short)(data[offset] | (data[offset + 1] << 8));
        }

        private static int ReadInt32(byte[] data, int offset)
        {
            return data[offset]
                | (data[offset + 1] << 8)
                | (data[offset + 2] << 16)
                | (data[offset + 3] << 24);
        }

        private static void PcmConverterWavAndClamping()
        {
            float[] left = { 0.5f, -0.5f, 2f, -2f, float.NaN, float.PositiveInfinity, 0f };
            float[] right = { 0f, 1f, -1f, 0.25f, float.NegativeInfinity, -0.25f, 0f };
            byte[] wav = PcmAudioConverter.WriteStereo16BitWav(
                left, right, 0, left.Length, SharedAudioMixer.SampleRate);
            byte[] second = PcmAudioConverter.WriteStereo16BitWav(
                left, right, 0, left.Length, SharedAudioMixer.SampleRate);

            Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(wav, 0, 4));
            Assert.Equal("WAVE", System.Text.Encoding.ASCII.GetString(wav, 8, 4));
            Assert.Equal("fmt ", System.Text.Encoding.ASCII.GetString(wav, 12, 4));
            Assert.Equal("data", System.Text.Encoding.ASCII.GetString(wav, 36, 4));
            Assert.Equal(1, ReadInt16(wav, 20), "PCM format");
            Assert.Equal(2, ReadInt16(wav, 22), "stereo channels");
            Assert.Equal(SharedAudioMixer.SampleRate, ReadInt32(wav, 24));
            Assert.Equal(16, ReadInt16(wav, 34), "16-bit samples");
            Assert.Equal(left.Length * 4, ReadInt32(wav, 40), "data byte count");
            Assert.Equal(PcmAudioConverter.WavHeaderBytes + left.Length * 4, wav.Length);

            int pcm = PcmAudioConverter.WavHeaderBytes;
            Assert.Equal((short)16384, ReadInt16(wav, pcm));
            Assert.Equal(0, ReadInt16(wav, pcm + 2));
            Assert.Equal((short)-16384, ReadInt16(wav, pcm + 4));
            Assert.Equal(32767, ReadInt16(wav, pcm + 6));
            Assert.Equal(32767, ReadInt16(wav, pcm + 8), "positive clipping");
            Assert.Equal(-32767, ReadInt16(wav, pcm + 10), "negative clipping");
            Assert.Equal(-32767, ReadInt16(wav, pcm + 12), "negative clipping");
            Assert.Equal(8192, ReadInt16(wav, pcm + 14));
            Assert.Equal(0, ReadInt16(wav, pcm + 16), "NaN becomes silence");
            Assert.Equal(0, ReadInt16(wav, pcm + 18), "negative infinity becomes silence");
            Assert.Equal(0, ReadInt16(wav, pcm + 20), "positive infinity becomes silence");
            Assert.Equal(-8192, ReadInt16(wav, pcm + 22));
            Assert.Equal(wav.Length, second.Length);
            for (int i = 0; i < wav.Length; i++)
            {
                Assert.Equal(wav[i], second[i], "WAV output is deterministic");
            }

            Assert.Throws<ArgumentNullException>(delegate
            {
                PcmAudioConverter.WriteStereo16BitLittleEndian(null, right, 0, 1, new byte[4], 0);
            });
            Assert.Throws<ArgumentOutOfRangeException>(delegate
            {
                PcmAudioConverter.WriteStereo16BitLittleEndian(left, right, 0, 2, new byte[4], 0);
            });
        }

        private static void ScreenHooksStopAudio()
        {
            FieldInfo instanceField = typeof(GameStateManager).GetField(
                "instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(instanceField);
            instanceField.SetValue(null, null);
            TestEnvironment.Reset();

            GameStateManager manager = GameStateManager.Instance;
            manager.SetContent(new ContentManager());
            LifecycleTestState first = new LifecycleTestState();
            manager.AddScreen(first);
            Assert.Equal(0, NeoRetroAudioEngine.StopCount, "adding the first screen does not need a stop");

            LifecycleTestState second = new LifecycleTestState();
            manager.ChangeScreen(second);
            Assert.Equal(1, NeoRetroAudioEngine.StopCount, "screen change cancels audio");
            manager.RemoveScreen();
            Assert.Equal(2, NeoRetroAudioEngine.StopCount, "screen removal cancels audio");
            manager.AddScreen(first);
            manager.ClearScreens();
            Assert.Equal(3, NeoRetroAudioEngine.StopCount, "clearing screens cancels audio");
        }

        private static void SourceHasNoConsoleBeepOrThreads()
        {
            string root = RepositoryFixtures.FindRepoRoot();
            string[] paths =
            {
                Path.Combine(root, "UsagiEngine.Core", "HostServices.cs"),
                Path.Combine(root, "UsagiEngine.Core", "SharedAudioMixer.cs"),
                Path.Combine(root, "4thof4th", "5_OtherEngines", "PlatformHostServices.cs"),
                Path.Combine(root, "4thof4th", "5_OtherEngines", "NeoRetroAudioEngine.cs"),
                Path.Combine(root, "4thof4th", "5_OtherEngines", "MonoGameAudioOutput.cs"),
                Path.Combine(root, "4thof4th", "5_OtherEngines", "MonoGameRetroAudioService.cs")
            };
            string[] banned = { "Console.Beep", "new Thread", "Thread.Sleep", "LegacyConsoleBeepAudioService" };
            for (int i = 0; i < paths.Length; i++)
            {
                string text = File.ReadAllText(paths[i]);
                for (int j = 0; j < banned.Length; j++)
                {
                    Assert.False(
                        text.IndexOf(banned[j], StringComparison.Ordinal) >= 0,
                        banned[j] + " must not appear in " + Path.GetFileName(paths[i]));
                }
            }
            string output = File.ReadAllText(paths[4]);
            Assert.Contains("DynamicSoundEffectInstance", output);
            Assert.Contains("BufferNeeded", output);
            string mixer = File.ReadAllText(paths[1]);
            Assert.Contains("PcSpeakerSynth", mixer);
            Assert.Contains("SharedRetroAudioService", mixer);
        }
    }
}
