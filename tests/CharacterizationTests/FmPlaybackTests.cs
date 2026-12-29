using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using _4thof4th;
using _4thof4th.Class;
using _4thof4th.GameStates;

namespace CharacterizationTests
{
    internal static class FmPlaybackTests
    {
        public static void Register(List<KeyValuePair<string, Action>> tests)
        {
            tests.AddTest("Fm_StubFmSynth_is_silent_safe_and_capabilityless", StubSynthIsSilentAndSafe);
            tests.AddTest("Fm_PatchTranslator_translates_reference_patch_and_rejects_invalid_registers", PatchTranslatorHandlesReferenceAndInvalid);
            tests.AddTest("Fm_Scheduler_events_timing_pitch_register_loop_and_voice_steal", SchedulerEventsTimingLoopAndSteal);
            tests.AddTest("Fm_Scheduler_skips_raw_registers_without_capability", SchedulerSkipsRawRegistersWithoutCapability);
            tests.AddTest("Fm_ClipAssetLoader_loads_and_rejects_missing_or_invalid_files", ClipAssetLoaderLoadsAndRejects);
            tests.AddTest("Fm_FeatureSupport_uses_host_capabilities", FeatureSupportUsesHostCapabilities);
            tests.AddTest("Fm_SharedRetroAudioService_mixes_with_beeper_and_honors_volume_mute_stub", ServiceMixesAndHonorsControls);
            tests.AddTest("Fm_SceneLoader_plays_loaded_clip_and_reports_missing_or_stubbed", SceneLoaderPlaysOrDiagnoses);
        }

        private sealed class FakeFmSynth : IFmSynth
        {
            public FakeFmSynth()
            {
                SampleRate = SharedAudioMixer.SampleRate;
                Capabilities = SynthCapabilities.Patches | SynthCapabilities.RawRegisters | SynthCapabilities.Panning;
                IsAvailable = true;
            }

            public int SampleRate { get; set; }
            public SynthCapabilities Capabilities { get; set; }
            public bool IsAvailable { get; set; }
            public bool Disposed;
            public float SampleValue = 0.5f;
            public int RenderCalls;
            public int LastRenderCount;
            public readonly List<string> Log = new List<string>();
            public readonly List<double> NoteOnFrequencies = new List<double>();
            public readonly List<int> NoteOnChannels = new List<int>();
            public readonly List<int> RegisterWrites = new List<int>();

            public void Reset()
            {
                Log.Add("reset");
            }

            public void SetPatch(int channel, FmPatch patch)
            {
                Log.Add("patch:" + channel);
            }

            public void NoteOn(int channel, double frequencyHz, byte velocity, int panPercent)
            {
                Log.Add("on:" + channel + ":" + velocity + ":" + panPercent);
                NoteOnChannels.Add(channel);
                NoteOnFrequencies.Add(frequencyHz);
            }

            public void NoteOff(int channel)
            {
                Log.Add("off:" + channel);
            }

            public void WriteRegister(int address, byte value)
            {
                Log.Add("reg:" + address + ":" + value);
                RegisterWrites.Add(address);
            }

            public void Render(float[] left, float[] right, int offset, int count)
            {
                RenderCalls++;
                LastRenderCount = count;
                for (int i = 0; i < count; i++)
                {
                    left[offset + i] = SampleValue;
                    right[offset + i] = SampleValue;
                }
            }

            public void Dispose()
            {
                Log.Add("dispose");
                Disposed = true;
            }
        }

        private sealed class FakeAudioOutput : IAudioOutput
        {
            public int StartCount;
            public int StopCount;
            public int SubmitCount;
            public int DisposeCount;
            public float[] LastLeft;
            public float[] LastRight;
            public int SampleRate { get { return SharedAudioMixer.SampleRate; } }
            public void Start() { StartCount++; }
            public void Submit(float[] left, float[] right, int offset, int count)
            {
                SubmitCount++;
                LastLeft = new float[count];
                LastRight = new float[count];
                Array.Copy(left, offset, LastLeft, 0, count);
                Array.Copy(right, offset, LastRight, 0, count);
            }
            public void Stop() { StopCount++; }
            public void Dispose() { DisposeCount++; }
        }

        private static string RepoRoot()
        {
            return RepositoryFixtures.FindRepoRoot();
        }

        private static FmClip ParseClip(string text)
        {
            FmClip clip;
            string error;
            Assert.True(RetroAudioContract.TryParseFmClip(text, out clip, out error), error);
            return clip;
        }

        private static FmClip SimpleClip()
        {
            return ParseClip(
                "USAGIFM 1\nsamplerate 8000\ntempo 120\n" +
                "patch lead 20:C0 23:01 40:10 43:00 60:F0 63:F0 80:77 83:77\n" +
                "event 0 patch 0 lead\n" +
                "event 0 noteon 0 69 100\n" +
                "event 160 noteoff 0\n" +
                "end 320\n");
        }

        private static void StubSynthIsSilentAndSafe()
        {
            StubFmSynth synth = new StubFmSynth();
            Assert.False(synth.IsAvailable);
            Assert.Equal(SynthCapabilities.None, synth.Capabilities);
            Assert.True(synth.SampleRate > 0);
            synth.Reset();
            synth.SetPatch(0, null);
            synth.SetPatch(0, new FmPatch());
            synth.NoteOn(0, 440.0, 100, 50);
            synth.NoteOff(0);
            synth.WriteRegister(0x20, 0xC0);
            synth.NoteOn(-1, double.NaN, 255, -10);
            float[] left = { 1f, 2f, 3f, 4f };
            float[] right = { 1f, 2f, 3f, 4f };
            synth.Render(left, right, 1, 2);
            Assert.Equal(1f, left[0]);
            Assert.Equal(0f, left[1]);
            Assert.Equal(0f, left[2]);
            Assert.Equal(4f, left[3]);
            Assert.Equal(0f, right[1]);
            Assert.Equal(0f, right[2]);
            synth.Render(null, null, 0, 5);
            synth.Render(left, right, -1, 99);
            synth.Dispose();
            synth.Dispose();
            left[0] = 1f;
            synth.Render(left, right, 0, 1);
            Assert.Equal(0f, left[0]);
        }

        private static void PatchTranslatorHandlesReferenceAndInvalid()
        {
            FmClip clip;
            string error;
            string reference = File.ReadAllText(Path.Combine(RepoRoot(), "docs", "audio", "reference.fmclip"));
            Assert.True(RetroAudioContract.TryParseFmClip(reference, out clip, out error), error);
            Assert.Equal(1, clip.Patches.Count);
            Assert.Equal(8, clip.Patches[0].Registers.Count);

            FmPatch patch;
            Assert.True(FmPatchTranslator.TryTranslate(clip.Patches[0], out patch, out error), error);
            Assert.Equal(2, patch.OperatorCount);
            Assert.Equal(0, patch.Algorithm);
            Assert.Equal(0, patch.Feedback);
            Assert.True(patch.OutputLeft && patch.OutputRight);
            Assert.True(patch.Operators[0].Tremolo);
            Assert.True(patch.Operators[0].Vibrato);
            Assert.False(patch.Operators[0].Sustain);
            Assert.Equal(0, patch.Operators[0].Multiplier);
            Assert.Equal(16, patch.Operators[0].TotalLevel);
            Assert.Equal(15, patch.Operators[0].AttackRate);
            Assert.Equal(7, patch.Operators[0].SustainLevel);
            Assert.Equal(7, patch.Operators[0].ReleaseRate);
            Assert.Equal(1, patch.Operators[1].Multiplier);
            Assert.Equal(0, patch.Operators[1].TotalLevel);

            FmClipPatch invalid = new FmClipPatch();
            invalid.Name = "bad";
            invalid.Registers = new List<FmPatchRegister> { new FmPatchRegister(0xA0, 0x12) };
            FmPatch ignored;
            Assert.False(FmPatchTranslator.TryTranslate(invalid, out ignored, out error));
            Assert.NotNull(error);
            Assert.Null(ignored);

            FmClipPatch tooMany = new FmClipPatch();
            tooMany.Name = "many";
            tooMany.Registers = new List<FmPatchRegister>();
            for (int i = 0; i < 5; i++)
            {
                tooMany.Registers.Add(new FmPatchRegister(0x20 + i, 0x01));
            }
            Assert.False(FmPatchTranslator.TryTranslate(tooMany, out ignored, out error));
            Assert.NotNull(error);
        }

        private static void SchedulerEventsTimingLoopAndSteal()
        {
            FakeFmSynth synth = new FakeFmSynth();
            FmClip clip = ParseClip(
                "USAGIFM 1\nsamplerate 8000\ntempo 120\n" +
                "patch lead 20:C0 23:01 40:10 43:00 60:F0 63:F0 80:77 83:77\n" +
                "event 0 patch 0 lead\nevent 0 patch 1 lead\n" +
                "event 0 noteon 0 69 100\nevent 80 reg 08 00\n" +
                "event 160 noteon 0 81 64\nevent 240 noteoff 0\n" +
                "event 320 noteon 1 60 127\nend 400\n");
            FmClipScheduler scheduler = new FmClipScheduler(synth);
            float[] left = new float[100];
            float[] right = new float[100];
            string error;
            Assert.True(scheduler.TryLoad(clip, 1000, out error), error);
            Assert.Equal("reset", synth.Log[0]);
            Assert.True(scheduler.IsPlaying);

            scheduler.RenderAdd(left, right, 0, 10, 1f);
            Assert.Equal(2, CountLogStarting(synth, "patch:"));
            Assert.Equal(1, synth.NoteOnChannels.Count);
            Assert.Equal(0, synth.NoteOnChannels[0]);
            Assert.True(Math.Abs(synth.NoteOnFrequencies[0] - 440.0) < 0.001);
            Assert.Equal(0, synth.RegisterWrites.Count);

            scheduler.RenderAdd(left, right, 10, 1, 1f);
            Assert.Equal(1, synth.RegisterWrites.Count);
            Assert.Equal(0x08, synth.RegisterWrites[0]);
            Assert.Equal(1, CountLog(synth, "reg:8:0"));

            scheduler.RenderAdd(left, right, 11, 9, 1f);
            Assert.Equal(1, synth.NoteOnChannels.Count, "event at 20 waits for the next rendered frame");
            scheduler.RenderAdd(left, right, 20, 1, 1f);
            Assert.Equal(2, synth.NoteOnChannels.Count);
            Assert.Equal(0, synth.NoteOnChannels[1]);
            Assert.True(Math.Abs(synth.NoteOnFrequencies[1] - 880.0) < 0.001);
            Assert.True(CountLogStarting(synth, "off:0") >= 1, "retriggering an active voice steals/stops it first");

            scheduler.RenderAdd(left, right, 21, 20, 1f);
            Assert.Equal(3, synth.NoteOnChannels.Count);
            Assert.Equal(1, synth.NoteOnChannels[2]);
            Assert.True(Math.Abs(synth.NoteOnFrequencies[2] - 261.625565) < 0.01);
            Assert.True(scheduler.IsPlaying);
            scheduler.RenderAdd(left, right, 41, 9, 1f);
            Assert.False(scheduler.IsPlaying);
            Assert.True(CountLogStarting(synth, "off:1") >= 1, "non-loop end releases active voices");
            for (int i = 0; i < 50; i++)
            {
                Assert.True(Math.Abs(left[i] - 0.5f) < 0.0001f, "scheduler adds rendered synth samples");
            }

            FakeFmSynth loopSynth = new FakeFmSynth();
            FmClip loopClip = ParseClip(
                "USAGIFM 1\nsamplerate 8000\ntempo 120\n" +
                "patch lead 20:C0 23:01\n" +
                "event 0 patch 0 lead\nevent 0 noteon 0 69 100\n" +
                "event 80 noteoff 0\nloop 0 160\nend 160\n");
            FmClipScheduler loopScheduler = new FmClipScheduler(loopSynth);
            Assert.True(loopScheduler.TryLoad(loopClip, 1000, out error), error);
            float[] loopLeft = new float[45];
            float[] loopRight = new float[45];
            loopScheduler.RenderAdd(loopLeft, loopRight, 0, loopLeft.Length, 0.5f);
            Assert.True(loopScheduler.IsPlaying, "looping clip keeps playing");
            Assert.Equal(3, loopSynth.NoteOnChannels.Count, "events repeat across loop wraps at 0,20,40");
            Assert.Equal(3, loopSynth.NoteOnFrequencies.Count);
            for (int i = 0; i < loopLeft.Length; i++)
            {
                Assert.True(Math.Abs(loopLeft[i] - 0.25f) < 0.0001f, "gain applies to looped output");
            }
            loopScheduler.Stop();
            Assert.False(loopScheduler.IsPlaying);
            Assert.True(CountLogStarting(loopSynth, "off:0") >= 2, "loop wrap/stop releases active notes");
        }

        private static int CountLog(FakeFmSynth synth, string exact)
        {
            int count = 0;
            for (int i = 0; i < synth.Log.Count; i++)
            {
                if (synth.Log[i] == exact) count++;
            }
            return count;
        }

        private static int CountLogStarting(FakeFmSynth synth, string prefix)
        {
            int count = 0;
            for (int i = 0; i < synth.Log.Count; i++)
            {
                if (synth.Log[i].StartsWith(prefix, StringComparison.Ordinal)) count++;
            }
            return count;
        }

        private static void SchedulerSkipsRawRegistersWithoutCapability()
        {
            FakeFmSynth synth = new FakeFmSynth();
            synth.Capabilities = SynthCapabilities.Patches;
            FmClip clip = ParseClip(
                "USAGIFM 1\nsamplerate 8000\ntempo 120\npatch lead 20:C0 23:01\n" +
                "event 0 patch 0 lead\nevent 0 noteon 0 60 100\nevent 0 reg 08 01\nend 80\n");
            FmClipScheduler scheduler = new FmClipScheduler(synth);
            string error;
            Assert.True(scheduler.TryLoad(clip, 1000, out error), error);
            float[] left = new float[10];
            float[] right = new float[10];
            scheduler.RenderAdd(left, right, 0, 10, 1f);
            Assert.Equal(0, synth.RegisterWrites.Count);
            Assert.NotNull(scheduler.LastDiagnostic);
            Assert.Contains("Raw register", scheduler.LastDiagnostic);
            Assert.Equal(1, synth.NoteOnChannels.Count);
        }

        private static void ClipAssetLoaderLoadsAndRejects()
        {
            string contentRoot = Path.Combine(RepoRoot(), "4thof4th", "Content");
            FmClip clip;
            string error;
            Assert.True(FmClipAssetLoader.TryLoadFile(contentRoot, "audio/synth_clip", out clip, out error), error);
            Assert.Equal(48000, clip.SampleRate);
            FmClip explicitClip;
            Assert.True(FmClipAssetLoader.TryLoadFile(contentRoot, "audio/synth_clip.fmclip", out explicitClip, out error), error);
            Assert.Equal(48000, explicitClip.SampleRate);
            Assert.False(FmClipAssetLoader.TryLoadFile(contentRoot, "audio/missing", out clip, out error));
            Assert.NotNull(error);
            Assert.Null(clip);
            Assert.False(FmClipAssetLoader.TryLoadFile(contentRoot, "../maps/scenetest.ubm", out clip, out error));
            Assert.NotNull(error);
            Assert.False(FmClipAssetLoader.TryLoadFile(contentRoot, "/absolute/path", out clip, out error));
            Assert.False(FmClipAssetLoader.TryLoadFile(null, "audio/synth_clip", out clip, out error));
            Assert.False(FmClipAssetLoader.TryLoadFile(contentRoot, "", out clip, out error));

            string temp = Path.Combine(Path.GetTempPath(), "usagi-fm-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            try
            {
                File.WriteAllText(Path.Combine(temp, "bad.fmclip"), "NOT A CLIP");
                Assert.False(FmClipAssetLoader.TryLoadFile(temp, "bad.fmclip", out clip, out error));
                Assert.NotNull(error);
                Assert.Null(clip);
            }
            finally
            {
                if (Directory.Exists(temp)) Directory.Delete(temp, true);
            }
        }

        private static void FeatureSupportUsesHostCapabilities()
        {
            scene scene = new scene(
                true, "", false, false, null, false, "", true, false, "");
            Structures.SceneMapDocument document = new Structures.SceneMapDocument(scene, "audio/synth_clip");
            string[] modern = FeatureSupport.GetUnsupportedMapDiagnostics(document, HostFeatureCapabilities.ModernNuked);
            Assert.Equal(0, modern.Length);
            string[] legacy = FeatureSupport.GetUnsupportedMapDiagnostics(document, HostFeatureCapabilities.LegacyStub);
            Assert.Equal(1, legacy.Length);
            Assert.Contains("synth_bgm", legacy[0]);
            Assert.Contains("stubbed", legacy[0]);
            string[] defaultCaps = FeatureSupport.GetUnsupportedMapDiagnostics(document);
            Assert.Equal(1, defaultCaps.Length);
            Assert.Contains("synth_bgm", defaultCaps[0]);
        }

        private static void ServiceMixesAndHonorsControls()
        {
            FakeAudioOutput output = new FakeAudioOutput();
            FakeFmSynth synth = new FakeFmSynth();
            synth.SampleValue = 0.5f;
            SharedRetroAudioService service = new SharedRetroAudioService(output, synth, "stub diagnostic", 16);
            Assert.True(service.FmSynthAvailable);
            Assert.Null(service.FmSynthDiagnostic);

            service.PlayFmClip(SimpleClip());
            Assert.Equal(1, service.PendingFmRequestCount);
            Assert.True(service.Pump());
            Assert.Equal(0, service.PendingFmRequestCount);
            Assert.True(Math.Abs(output.LastLeft[0] - 0.125f) < 0.0001f, "FM channel gets 0.25 headroom");
            Assert.True(Math.Abs(output.LastRight[0] - 0.125f) < 0.0001f);

            service.FmMuted = true;
            Assert.True(service.Pump());
            Assert.Equal(0f, output.LastLeft[0]);
            service.FmMuted = false;
            service.FmVolume = 0.5f;
            Assert.True(service.Pump());
            Assert.True(Math.Abs(output.LastLeft[0] - 0.0625f) < 0.0001f);
            service.FmVolume = 1f;

            service.PlayNotes(new int[,] { { 100, 1000 } });
            service.PlayFmClip(SimpleClip());
            Assert.True(service.Pump());
            bool sawMixed = false;
            for (int i = 0; i < output.LastLeft.Length; i++)
            {
                Assert.False(float.IsNaN(output.LastLeft[i]));
                Assert.True(Math.Abs(output.LastLeft[i]) <= 1f + 0.0001f);
                if (Math.Abs(output.LastLeft[i]) > 0.25f) sawMixed = true;
            }
            Assert.True(sawMixed, "beeper and FM sum through the shared mixer");
            service.StopFm();
            Assert.True(service.Pump());
            for (int i = 0; i < output.LastLeft.Length; i++)
            {
                Assert.True(Math.Abs(output.LastLeft[i]) <= 0.2501f, "FM stopped while beeper remains bounded");
            }
            service.Dispose();

            FakeAudioOutput stubOutput = new FakeAudioOutput();
            SharedRetroAudioService stubService = new SharedRetroAudioService(
                stubOutput, new StubFmSynth(), "legacy stub diagnostic", 16);
            Assert.False(stubService.FmSynthAvailable);
            Assert.Contains("legacy stub", stubService.FmSynthDiagnostic);
            stubService.PlayFmClip(SimpleClip());
            Assert.Contains("legacy stub", stubService.LastError);
            Assert.True(stubService.Pump());
            Assert.Equal(0f, stubOutput.LastLeft[0]);
            stubService.Dispose();
        }

        private static void SceneLoaderPlaysOrDiagnoses()
        {
            string temp = Path.Combine(Path.GetTempPath(), "usagi-fmscene-" + Guid.NewGuid().ToString("N"));
            string contentRoot = Path.Combine(temp, "Content");
            Directory.CreateDirectory(Path.Combine(contentRoot, "audio"));
            File.Copy(
                Path.Combine(RepoRoot(), "4thof4th", "Content", "audio", "synth_clip.fmclip"),
                Path.Combine(contentRoot, "audio", "synth_clip.fmclip"));
            try
            {
                string validMap = WriteSynthMap(temp, "valid.ubm", "audio/synth_clip");
                TestEnvironment.Reset();
                NeoRetroAudioEngine.HostCapabilities = HostFeatureCapabilities.ModernNuked;
                ContentManager content = new ContentManager();
                content.RootDirectory = contentRoot;
                sceneLoader loader = new sceneLoader(validMap, false, new GraphicsDevice(), new GraphicsDeviceManager());
                loader.Initialize();
                loader.LoadContent(content);
                Assert.Equal(0, loader.FeatureDiagnostics.Length);
                Assert.Equal(1, NeoRetroAudioEngine.SynthClips.Count);

                TestEnvironment.Reset();
                NeoRetroAudioEngine.HostCapabilities = HostFeatureCapabilities.ModernNuked;
                string missingMap = WriteSynthMap(temp, "missing.ubm", "audio/missing");
                sceneLoader missing = new sceneLoader(missingMap, false, new GraphicsDevice(), new GraphicsDeviceManager());
                missing.Initialize();
                missing.LoadContent(content);
                Assert.Equal(0, NeoRetroAudioEngine.SynthClips.Count);
                Assert.True(missing.FeatureDiagnostics.Length >= 1);
                Assert.Contains("synth_bgm clip unavailable", missing.FeatureDiagnostics[0]);

                TestEnvironment.Reset();
                NeoRetroAudioEngine.HostCapabilities = HostFeatureCapabilities.LegacyStub;
                sceneLoader legacy = new sceneLoader(validMap, false, new GraphicsDevice(), new GraphicsDeviceManager());
                legacy.Initialize();
                legacy.LoadContent(content);
                Assert.Equal(0, NeoRetroAudioEngine.SynthClips.Count);
                Assert.True(legacy.FeatureDiagnostics.Length >= 1);
                Assert.Contains("synth_bgm", legacy.FeatureDiagnostics[0]);
                Assert.Contains("stubbed", legacy.FeatureDiagnostics[0]);
            }
            finally
            {
                if (Directory.Exists(temp)) Directory.Delete(temp, true);
            }
        }

        private static string WriteSynthMap(string root, string fileName, string synthPath)
        {
            scene scene = new scene(
                true, "", false, false, null, false, "", true, false, "");
            Structures.SceneMapDocument document = new Structures.SceneMapDocument(scene, synthPath);
            string path = Path.Combine(root, fileName);
            File.WriteAllBytes(path, Structures.SceneMapWriter.Write(document));
            return path;
        }
    }
}
