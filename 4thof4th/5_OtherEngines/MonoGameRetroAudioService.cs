using System;

namespace _4thof4th
{
    /// <summary>
    /// Host audio service backed by the shared Core mixer and a
    /// DynamicSoundEffectInstance. Device-open failures are contained and
    /// reported through IsSupported/LastError instead of failing startup.
    /// Modern builds load the separate Nuked FM adapter; legacy builds use the
    /// silent StubFmSynth only.
    /// </summary>
    internal sealed class MonoGameRetroAudioService : IRetroAudioService
    {
        private readonly SharedRetroAudioService core;
        private readonly string fmDiagnostic;
        private string initializationError;

        public MonoGameRetroAudioService()
        {
            IFmSynth fmSynth = CreateFmSynth(out fmDiagnostic);
            try
            {
                SharedRetroAudioService service = null;
                MonoGameAudioOutput output = new MonoGameAudioOutput(
                    SharedRetroAudioService.DefaultBlockFrames,
                    delegate
                    {
                        if (service != null) service.Pump();
                    });
                service = new SharedRetroAudioService(output, fmSynth, fmDiagnostic);
                core = service;
            }
            catch (Exception ex)
            {
                initializationError = "Audio device initialization failed: " + ex.Message;
                if (fmSynth != null)
                {
                    try { fmSynth.Dispose(); }
                    catch (Exception) { }
                }
            }
        }

        private static IFmSynth CreateFmSynth(out string diagnostic)
        {
            diagnostic = null;
#if MODERN_HOST
            try
            {
                return new UsagiEngine.Fm.Nuked.NukedFmSynth(SharedAudioMixer.SampleRate);
            }
            catch (Exception ex)
            {
                diagnostic = "synth_bgm unavailable: Nuked FM adapter failed to load (" + ex.Message + ").";
                return new StubFmSynth(SharedAudioMixer.SampleRate);
            }
#else
            diagnostic = "synth_bgm unavailable on legacy MonoGame 3.6 host: FM synthesis stubbed (silent) for parity/rollback host.";
            return new StubFmSynth(SharedAudioMixer.SampleRate);
#endif
        }

        public bool IsSupported
        {
            get { return core != null && core.IsSupported; }
        }

        public string LastError
        {
            get { return core != null ? core.LastError : initializationError; }
        }

        public float Volume
        {
            get { return core != null ? core.Volume : 0f; }
            set { if (core != null) core.Volume = value; }
        }

        public bool IsMuted
        {
            get { return core != null ? core.IsMuted : false; }
            set { if (core != null) core.IsMuted = value; }
        }

        public bool FmSynthAvailable
        {
            get { return core != null && core.FmSynthAvailable; }
        }

        public string FmSynthDiagnostic
        {
            get { return core != null ? core.FmSynthDiagnostic : fmDiagnostic; }
        }

        public float FmVolume
        {
            get { return core != null ? core.FmVolume : 0f; }
            set { if (core != null) core.FmVolume = value; }
        }

        public bool FmMuted
        {
            get { return core != null ? core.FmMuted : false; }
            set { if (core != null) core.FmMuted = value; }
        }

        public void PlayNotes(int[,] sheet)
        {
            if (core != null)
            {
                core.PlayNotes(sheet);
                return;
            }
            string validationError;
            if (!NoteSheetValidator.TryValidate(sheet, out validationError))
            {
                initializationError = validationError;
            }
        }

        public void PlayFmClip(FmClip clip)
        {
            if (core != null)
            {
                core.PlayFmClip(clip);
                return;
            }
            if (clip == null) initializationError = "FM clip is null.";
        }

        public void StopFm()
        {
            if (core != null) core.StopFm();
        }

        public void Stop()
        {
            if (core != null) core.Stop();
        }

        public void Dispose()
        {
            if (core != null) core.Dispose();
        }
    }
}
