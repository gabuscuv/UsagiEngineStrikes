namespace _4thof4th
{
    class NeoRetroAudioEngine
    {
        public static void beeperengine(int[,] sheet)
        {
            PlatformHostServices.Current.Audio.PlayNotes(sheet);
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

        private static void SynthEngine()
        {
        }
    }
}
