using Microsoft.Xna.Framework.Audio; // PCMengine
// Buscar libreria para hacer sonar el Midi Synth Integrado de Windows

namespace _4thof4th
{
    class NeoRetroAudioEngine
    {
        AudioEngine audioEngine;
        SoundBank soundBank;
        WaveBank waveBank;

        public static void beeperengine(int[,] sheet)
        {
            PlatformHostServices.Current.Audio.PlayNotes(sheet);
        }

        private static void PCMengine()
        {
        }

        private static void SynthEngine()
        {
        }
    }
}
