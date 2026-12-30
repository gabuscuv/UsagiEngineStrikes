#if USAGI_TOOLS
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using _4thof4th.GameStates;
using UsagiEngine.Tools;

namespace _4thof4th
{
    /// <summary>
    /// Shared tools-build bridge between the MonoGame-free ImGui runtime panel
    /// and the active game screen. It can inspect/override the current
    /// sceneLoader debug state and replace the active screen with a validated
    /// map load.
    /// </summary>
    internal sealed class EditorRuntimeHost : ISceneRuntimeHost
    {
        private readonly GraphicsDevice graphicsDevice;
        private readonly GraphicsDeviceManager graphics;
        private readonly string contentRoot;
        private bool debugEnabled;

        public EditorRuntimeHost(
            GraphicsDevice graphicsDevice,
            GraphicsDeviceManager graphics,
            string contentRoot)
        {
            if (graphicsDevice == null) throw new ArgumentNullException("graphicsDevice");
            if (graphics == null) throw new ArgumentNullException("graphics");
            this.graphicsDevice = graphicsDevice;
            this.graphics = graphics;
            this.contentRoot = contentRoot ?? "";
        }

        public SceneRuntimeDebugSnapshot GetRuntimeDebugSnapshot()
        {
            SceneRuntimeDebugSnapshot snapshot = new SceneRuntimeDebugSnapshot();
            Viewport viewport = graphicsDevice.Viewport;
            snapshot.ViewportWidth = viewport.Width;
            snapshot.ViewportHeight = viewport.Height;

            IGameState current = GameStateManager.Instance.CurrentScreen;
            if (current == null)
            {
                snapshot.CurrentScreen = "(none)";
                snapshot.DebugEnabled = debugEnabled;
                return snapshot;
            }
            snapshot.CurrentScreen = current.GetType().Name;

            sceneLoader loader = current as sceneLoader;
            if (loader == null)
            {
                snapshot.DebugEnabled = debugEnabled;
                return snapshot;
            }

            snapshot.HasScene = true;
            snapshot.MapPath = loader.CurrentMapPath ?? "";
            snapshot.DebugEnabled = loader.DebugEnabled;
            snapshot.Life = loader.PlayerLife;
            snapshot.PositionX = loader.PlayerPositionX;
            snapshot.PositionY = loader.PlayerPositionY;
            snapshot.GameStatus = loader.CurrentGameStatus ?? "";
            snapshot.EmitterCount = loader.EmitterCount;
            snapshot.EnemyBulletCount = loader.EnemyBulletCount;
            snapshot.EmitterBulletCounts = loader.EmitterBulletCounts ?? "";
            snapshot.PlayerBulletCount = loader.PlayerBulletCount;
            string[] diagnostics = loader.FeatureDiagnostics;
            snapshot.FeatureDiagnostics = diagnostics == null
                ? new string[0]
                : (string[])diagnostics.Clone();
            debugEnabled = snapshot.DebugEnabled;
            return snapshot;
        }

        public string[] ListAvailableMaps()
        {
            List<string> maps = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            AddMapDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "maps"), maps, seen);
            AddMapDirectory(Path.Combine(Directory.GetCurrentDirectory(), "maps"), maps, seen);
            if (!string.IsNullOrEmpty(contentRoot))
            {
                string parent;
                try { parent = Path.GetDirectoryName(Path.GetFullPath(contentRoot)); }
                catch (Exception) { parent = null; }
                if (!string.IsNullOrEmpty(parent))
                {
                    AddMapDirectory(Path.Combine(parent, "maps"), maps, seen);
                }
            }
            IGameState current = GameStateManager.Instance.CurrentScreen;
            sceneLoader loader = current as sceneLoader;
            if (loader != null && !string.IsNullOrWhiteSpace(loader.CurrentMapPath))
            {
                string currentMap = loader.CurrentMapPath;
                if (seen.Add(FileKey(currentMap)))
                {
                    maps.Add(currentMap);
                }
            }
            maps.Sort(StringComparer.OrdinalIgnoreCase);
            return maps.ToArray();
        }

        public bool LoadMap(string path, out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(path))
            {
                error = "Enter a map path (.ubm).";
                return false;
            }
            bool ok = sceneLoader.TryReplaceScreenWithMap(
                path.Trim(),
                debugEnabled,
                graphicsDevice,
                graphics,
                out error);
            return ok;
        }

        public bool SetDebugEnabled(bool enabled, out string error)
        {
            error = null;
            sceneLoader loader = GameStateManager.Instance.CurrentScreen as sceneLoader;
            if (loader != null)
            {
                loader.DebugEnabled = enabled;
            }
            debugEnabled = enabled;
            return true;
        }

        public bool OverridePlayer(int life, float x, float y, out string error)
        {
            error = null;
            sceneLoader loader = GameStateManager.Instance.CurrentScreen as sceneLoader;
            if (loader == null)
            {
                error = "No active sceneLoader screen; load a map first.";
                return false;
            }
            return loader.SetPlayerOverrides(life, x, y, out error);
        }

        public bool OverrideGameStatus(string status, out string error)
        {
            error = null;
            sceneLoader loader = GameStateManager.Instance.CurrentScreen as sceneLoader;
            if (loader == null)
            {
                error = "No active sceneLoader screen; load a map first.";
                return false;
            }
            return loader.TryOverrideGameStatus(status, out error);
        }

        private void AddMapDirectory(string directory, List<string> maps, HashSet<string> seen)
        {
            if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory)) return;
            string[] files;
            try
            {
                files = Directory.GetFiles(directory, "*.ubm", SearchOption.TopDirectoryOnly);
            }
            catch (Exception)
            {
                return;
            }
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < files.Length; i++)
            {
                string full = files[i];
                string key = FileKey(full);
                if (!seen.Add(key)) continue;
                string relative = Path.Combine("maps", Path.GetFileName(full)).Replace('\\', '/');
                if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), relative)))
                {
                    maps.Add(relative);
                }
                else
                {
                    maps.Add(full);
                }
            }
        }

        private static string FileKey(string path)
        {
            try { return Path.GetFullPath(path); }
            catch (Exception) { return path ?? ""; }
        }
    }
}
#endif
