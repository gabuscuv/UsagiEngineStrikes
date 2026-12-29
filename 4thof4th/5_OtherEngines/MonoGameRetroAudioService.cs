using System;

namespace _4thof4th
{
    /// <summary>
    /// Host audio service backed by the shared Core mixer and a
    /// DynamicSoundEffectInstance. Device-open failures are contained and
    /// reported through IsSupported/LastError instead of failing startup.
    /// </summary>
    internal sealed class MonoGameRetroAudioService : IRetroAudioService
    {
        private readonly SharedRetroAudioService core;
        private string initializationError;

        public MonoGameRetroAudioService()
        {
            try
            {
                SharedRetroAudioService service = null;
                MonoGameAudioOutput output = new MonoGameAudioOutput(
                    SharedRetroAudioService.DefaultBlockFrames,
                    delegate
                    {
                        if (service != null) service.Pump();
                    });
                service = new SharedRetroAudioService(output);
                core = service;
            }
            catch (Exception ex)
            {
                initializationError = "Audio device initialization failed: " + ex.Message;
            }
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
