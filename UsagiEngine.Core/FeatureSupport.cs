using System.Collections.Generic;
using Structures;

namespace _4thof4th.Class
{
    /// <summary>
    /// Host-supplied runtime capability description used by FeatureSupport.
    /// Legacy and modern hosts report FM availability separately instead of
    /// relying on one static global feature list.
    /// </summary>
    public sealed class HostFeatureCapabilities
    {
        public bool FmSynthAvailable { get; private set; }
        public string FmSynthUnavailableDiagnostic { get; private set; }

        public HostFeatureCapabilities(bool fmSynthAvailable, string fmSynthUnavailableDiagnostic)
        {
            FmSynthAvailable = fmSynthAvailable;
            FmSynthUnavailableDiagnostic = fmSynthUnavailableDiagnostic;
        }

        public static HostFeatureCapabilities LegacyStub
        {
            get
            {
                return new HostFeatureCapabilities(
                    false,
                    "synth_bgm unavailable on legacy host: FM synthesis stubbed (silent) for parity/rollback host.");
            }
        }

        public static HostFeatureCapabilities ModernNuked
        {
            get { return new HostFeatureCapabilities(true, null); }
        }
    }

    /// <summary>
    /// Runtime feature-support classification for scene fields. Accepted but
    /// unimplemented flags produce explicit diagnostics instead of silently
    /// pretending to work.
    /// </summary>
    public static class FeatureSupport
    {
        public static string[] GetUnsupportedMapDiagnostics(SceneMapDocument document)
        {
            return GetUnsupportedMapDiagnostics(document, HostFeatureCapabilities.LegacyStub);
        }

        public static string[] GetUnsupportedMapDiagnostics(
            SceneMapDocument document,
            HostFeatureCapabilities capabilities)
        {
            List<string> diagnostics = new List<string>();
            if (document == null) return diagnostics.ToArray();
            if (capabilities == null) capabilities = HostFeatureCapabilities.LegacyStub;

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
                diagnostics.Add("beep_bgm is not implemented; scene beeper music has no runtime loader.");
            }
            if (scene.Synth_bgm && !capabilities.FmSynthAvailable)
            {
                diagnostics.Add(
                    string.IsNullOrEmpty(capabilities.FmSynthUnavailableDiagnostic)
                        ? "synth_bgm unavailable: FM synthesis stubbed (silent) on this host."
                        : capabilities.FmSynthUnavailableDiagnostic);
            }
            if (scene.Pcm_bgm)
            {
                diagnostics.Add("pcm_bgm is not implemented; PCM playback has no runtime implementation.");
            }

            return diagnostics.ToArray();
        }
    }
}
