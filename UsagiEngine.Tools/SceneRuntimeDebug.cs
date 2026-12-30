namespace UsagiEngine.Tools
{
    /// <summary>
    /// Read-only runtime debug/diagnostic values exposed to the tools overlay.
    /// Populated by the host adapter; shared UI never references MonoGame.
    /// </summary>
    public sealed class SceneRuntimeDebugSnapshot
    {
        public bool HasScene { get; set; }
        public string CurrentScreen { get; set; }
        public string MapPath { get; set; }
        public bool DebugEnabled { get; set; }
        public int Life { get; set; }
        public float PositionX { get; set; }
        public float PositionY { get; set; }
        public int ViewportWidth { get; set; }
        public int ViewportHeight { get; set; }
        public string GameStatus { get; set; }
        public int EmitterCount { get; set; }
        public int EnemyBulletCount { get; set; }
        public string EmitterBulletCounts { get; set; }
        public int PlayerBulletCount { get; set; }
        public string[] FeatureDiagnostics { get; set; }

        public SceneRuntimeDebugSnapshot()
        {
            CurrentScreen = "";
            MapPath = "";
            GameStatus = "";
            EmitterBulletCounts = "";
            FeatureDiagnostics = new string[0];
        }
    }

    /// <summary>
    /// Host bridge used by the shared tools panel to inspect the active scene,
    /// override debug/runtime state and replace the current screen with a map.
    /// </summary>
    public interface ISceneRuntimeHost
    {
        SceneRuntimeDebugSnapshot GetRuntimeDebugSnapshot();
        string[] ListAvailableMaps();
        bool LoadMap(string path, out string error);
        bool SetDebugEnabled(bool enabled, out string error);
        bool OverridePlayer(int life, float x, float y, out string error);
        bool OverrideGameStatus(string status, out string error);
    }
}
