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
    internal static class EditorRuntimeDebugTests
    {
        public static void Register(List<KeyValuePair<string, Action>> tests)
        {
            tests.AddTest("SceneLoader_runtime_debug_overrides_and_status", RuntimeDebugOverridesAndStatus);
            tests.AddTest("SceneLoader_TryReplaceScreenWithMap_validates_and_replaces_screen", ReplaceScreenWithMap);
        }

        private static string RepositoryMapPath(string mapName)
        {
            return Path.Combine(RepositoryFixtures.FindRepoRoot(), "4thof4th", "maps", mapName + ".ubm");
        }

        private static void ResetRuntime()
        {
            TestEnvironment.Reset();
            Menu.Reset();
            FieldInfo instanceField = typeof(GameStateManager).GetField(
                "instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(instanceField, "GameStateManager.instance field");
            instanceField.SetValue(null, null);
        }

        private static sceneLoader StartScene(string mapName, GraphicsDevice graphicsDevice, GraphicsDeviceManager graphics)
        {
            ContentManager content = new ContentManager();
            sceneLoader loader = new sceneLoader(RepositoryMapPath(mapName), false, graphicsDevice, graphics);
            GameStateManager.Instance.SetContent(content);
            GameStateManager.Instance.AddScreen(loader);
            return loader;
        }

        private static void RuntimeDebugOverridesAndStatus()
        {
            ResetRuntime();
            GraphicsDevice graphicsDevice = new GraphicsDevice();
            GraphicsDeviceManager graphics = new GraphicsDeviceManager();
            sceneLoader loader = StartScene("scenetest", graphicsDevice, graphics);

            Assert.True(object.ReferenceEquals(loader, GameStateManager.Instance.CurrentScreen),
                "current screen exposes active sceneLoader");
            Assert.False(loader.DebugEnabled);
            Assert.Equal("Talking", loader.CurrentGameStatus);
            Assert.Equal(4, loader.PlayerLife);
            Assert.Equal(2, loader.EmitterCount);
            Assert.Equal(0, loader.EnemyBulletCount);
            Assert.Equal(0, loader.PlayerBulletCount);
            Assert.Equal("0, 0", loader.EmitterBulletCounts);

            loader.DebugEnabled = true;
            Assert.True(loader.DebugEnabled);
            string error;
            Assert.True(loader.SetPlayerOverrides(2, 321.5f, 200f, out error), error);
            Assert.Equal(2, loader.PlayerLife);
            Assert.True(Math.Abs(loader.PlayerPositionX - 321.5f) < 0.001f, "X override applied");
            Assert.True(Math.Abs(loader.PlayerPositionY - 200f) < 0.001f, "airborne Y override applied");

            Assert.True(loader.SetPlayerOverrides(1, -10f, 999f, out error), error);
            Assert.True(Math.Abs(loader.PlayerPositionX + 10f) < 0.001f, "negative X override applied");
            Assert.True(Math.Abs(loader.PlayerPositionY - 465f) < 0.001f, "Y override clamps to floor");

            Assert.True(loader.TryOverrideGameStatus("Battle", out error), error);
            Assert.Equal("Battle", loader.CurrentGameStatus);
            Assert.True(loader.TryOverrideGameStatus("GameOver", out error), error);
            Assert.Equal("GameOver", loader.CurrentGameStatus);
            Assert.True(loader.TryOverrideGameStatus("Talking", out error), error);
            Assert.Equal("Talking", loader.CurrentGameStatus);
            Assert.False(loader.TryOverrideGameStatus("Error", out error));
            Assert.False(string.IsNullOrEmpty(error));
            Assert.Equal("Talking", loader.CurrentGameStatus);
        }

        private static void ReplaceScreenWithMap()
        {
            ResetRuntime();
            GraphicsDevice graphicsDevice = new GraphicsDevice();
            GraphicsDeviceManager graphics = new GraphicsDeviceManager();
            sceneLoader first = StartScene("scenetest", graphicsDevice, graphics);
            string error;

            string missingMap = Path.Combine(RepositoryFixtures.FindRepoRoot(), "4thof4th", "maps", "missing-editor-map.ubm");
            Assert.False(sceneLoader.TryReplaceScreenWithMap(missingMap, true, graphicsDevice, graphics, out error));
            Assert.False(string.IsNullOrEmpty(error));
            Assert.True(object.ReferenceEquals(first, GameStateManager.Instance.CurrentScreen),
                "failed map load keeps current screen intact");

            Assert.True(sceneLoader.TryReplaceScreenWithMap(
                RepositoryMapPath("scenetest2"), true, graphicsDevice, graphics, out error), error);
            sceneLoader replacement = GameStateManager.Instance.CurrentScreen as sceneLoader;
            Assert.NotNull(replacement);
            Assert.False(object.ReferenceEquals(first, replacement), "successful map load replaces screen");
            Assert.True(replacement.DebugEnabled, "debug flag carries into replacement screen");
            Assert.Equal(RepositoryMapPath("scenetest2"), replacement.CurrentMapPath);
            Assert.Equal("Talking", replacement.CurrentGameStatus);
        }
    }
}
