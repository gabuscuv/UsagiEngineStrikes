using System.Collections.Generic;
using Structures;

namespace _4thof4th.Class
{
    /// <summary>
    /// Runtime feature-support classification for scene fields. Accepted but
    /// unimplemented flags produce explicit diagnostics instead of silently
    /// pretending to work.
    /// </summary>
    public static class FeatureSupport
    {
        public static string[] GetUnsupportedMapDiagnostics(SceneMapDocument document)
        {
            List<string> diagnostics = new List<string>();
            if (document == null) return diagnostics.ToArray();

            scene scene = document.Scene;
            if (scene.FX1)
            {
                diagnostics.Add("FX/VHS flag is not implemented; the effect is disabled in this prototype.");
            }
            if (scene.Enemy)
            {
                diagnostics.Add("Enemy flag is not implemented; enemies are disabled in this prototype.");
            }
            if (scene.Enemylist != null && scene.Enemylist.Count > 0)
            {
                diagnostics.Add("Enemylist data is not supported at runtime; enemies are disabled in this prototype.");
            }
            if (scene.Beep_bgm)
            {
                diagnostics.Add("beep_bgm is not implemented; scene beeper music is disabled until roadmap 4.4.");
            }
            if (scene.Synth_bgm)
            {
                diagnostics.Add("synth_bgm is not implemented; scene synth music is disabled until roadmap 4.5.");
            }
            if (scene.Pcm_bgm)
            {
                diagnostics.Add("pcm_bgm is not implemented; PCM playback has no runtime implementation.");
            }

            return diagnostics.ToArray();
        }
    }
}
