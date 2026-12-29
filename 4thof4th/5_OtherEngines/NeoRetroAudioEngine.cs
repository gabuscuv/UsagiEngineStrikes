using _4thof4th.Class;

namespace _4thof4th
{
    class NeoRetroAudioEngine
    {
        public static void beeperengine(int[,] sheet)
        {
            PlatformHostServices.Current.Audio.PlayNotes(sheet);
        }

        public static void synthengine(FmClip clip)
        {
            PlatformHostServices.Current.Audio.PlayFmClip(clip);
        }

        public static HostFeatureCapabilities GetHostCapabilities()
        {
            IRetroAudioService audio = PlatformHostServices.Current.Audio;
            return new HostFeatureCapabilities(audio.FmSynthAvailable, audio.FmSynthDiagnostic);
        }

        public static void Stop()
        {
            PlatformHostServices.Current.Audio.Stop();
        }

        public static void Shutdown()
        {
            PlatformHostServices.Current.Audio.Dispose();
        }

        private static void PCMengine()
        {
        }
    }
}
