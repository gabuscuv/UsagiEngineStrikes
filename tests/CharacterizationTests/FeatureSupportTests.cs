using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Structures;
using _4thof4th;
using _4thof4th.Class;
using _4thof4th.CharacterStructure;
using _4thof4th.GameStates;

namespace CharacterizationTests
{
    internal static class FeatureSupportTests
    {
        public static void Register(List<KeyValuePair<string, Action>> tests)
        {
            tests.AddTest("FeatureSupport_reports_unimplemented_flags_and_silent_for_supported_scene", ReportsUnimplementedFlags);
            tests.AddTest("FeatureSupport_scene_loader_exposes_repository_map_diagnostics", SceneLoaderExposesDiagnostics);
            tests.AddTest("FeatureSupport_gameover_draws_instructions_and_handles_z_and_x", GameOverPresentationAndRecovery);
        }

        private static GameTime Time(float seconds)
        {
            return new GameTime(TimeSpan.FromSeconds(seconds));
        }

        private static void ResetManager()
        {
            FieldInfo instanceField = typeof(GameStateManager).GetField(
                "instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(instanceField, "GameStateManager.instance field");
            instanceField.SetValue(null, null);
        }

        private static T GetPrivateField<T>(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(
                name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, "Expected private field " + name);
            return (T)field.GetValue(target);
        }

        private static void SetMode(sceneLoader loader, string mode)
        {
            FieldInfo field = typeof(sceneLoader).GetField("inputmode", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, "Expected inputmode field");
            field.SetValue(loader, Enum.Parse(field.FieldType, mode));
        }

        private static string RepositoryMapPath(string mapName)
        {
            return Path.Combine(RepositoryFixtures.FindRepoRoot(), "4thof4th", "maps", mapName + ".ubm");
        }

        private static sceneLoader CreateLoader(ContentManager content, string mapName)
        {
            sceneLoader loader = new sceneLoader(
                RepositoryMapPath(mapName), false, new GraphicsDevice(), new GraphicsDeviceManager());
            loader.Initialize();
            loader.LoadContent(content);
            return loader;
        }

        private static bool ContainsFragment(string[] messages, string fragment)
        {
            for (int i = 0; i < messages.Length; i++)
            {
                if (messages[i].IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }

        private static void ReportsUnimplementedFlags()
        {
            scene unsupported = new scene(
                true, "Background/background_battle", true, true,
                new ArrayList(new string[] { "enemy-a" }),
                true, "audio/beep", true, true,
                "text");
            string[] diagnostics = FeatureSupport.GetUnsupportedMapDiagnostics(
                new SceneMapDocument(unsupported, "audio/synth"));
            Assert.True(diagnostics.Length >= 6, "all unsupported flags should report diagnostics");
            Assert.True(ContainsFragment(diagnostics, "FX/VHS"));
            Assert.True(ContainsFragment(diagnostics, "Enemy flag"));
            Assert.True(ContainsFragment(diagnostics, "Enemylist"));
            Assert.True(ContainsFragment(diagnostics, "beep_bgm"));
            Assert.True(ContainsFragment(diagnostics, "synth_bgm"));
            Assert.True(ContainsFragment(diagnostics, "pcm_bgm"));

            scene supported = new scene(
                true, "Background/background_battle", false, false, null,
                false, "", false, false, "text");
            string[] none = FeatureSupport.GetUnsupportedMapDiagnostics(
                new SceneMapDocument(supported, ""));
            Assert.Equal(0, none.Length);
        }

        private static void SceneLoaderExposesDiagnostics()
        {
            TestEnvironment.Reset();
            ContentManager content = new ContentManager();
            sceneLoader supported = CreateLoader(content, "scenetest");
            Assert.Equal(0, supported.FeatureDiagnostics.Length);
            Assert.Equal("Talking", GetPrivateField<object>(supported, "inputmode").ToString());

            sceneLoader secondary = CreateLoader(content, "scenetest2");
            Assert.True(secondary.FeatureDiagnostics.Length > 0);
            Assert.True(ContainsFragment(secondary.FeatureDiagnostics, "Enemy"));
        }

        private static void GameOverPresentationAndRecovery()
        {
            TestEnvironment.Reset();
            Menu.Reset();
            ResetManager();
            ContentManager content = new ContentManager();
            GameStateManager.Instance.SetContent(content);
            sceneLoader loader = CreateLoader(content, "scenetest2");
            SetMode(loader, "GameOver");
            Player player = GetPrivateField<Player>(loader, "player");
            player.life = 0;

            SpriteBatch spriteBatch = new SpriteBatch();
            loader.Draw(spriteBatch);
            Assert.True(spriteBatch.DrawStringCallCount >= 2);
            bool sawGameOver = false;
            for (int i = 0; i < spriteBatch.DrawnTexts.Count; i++)
            {
                if (spriteBatch.DrawnTexts[i].IndexOf("GAME OVER", StringComparison.Ordinal) >= 0)
                {
                    sawGameOver = true;
                }
            }
            Assert.True(sawGameOver, "Game Over screen should draw a GAME OVER label");
            Assert.Contains("Reintentar", spriteBatch.LastText);

            Keyboard.Current = new KeyboardState(Keys.Z);
            loader.Update(Time(0.02f));
            Assert.Equal(4, player.life);
            Assert.Equal("Battle", GetPrivateField<object>(loader, "inputmode").ToString());

            Keyboard.Current = new KeyboardState();
            player.life = 0;
            SetMode(loader, "GameOver");
            Keyboard.Current = new KeyboardState(Keys.X);
            loader.Update(Time(0.02f));
            Assert.Equal(1, Menu.CreateCount);
            Assert.True(Menu.LastInstance.Initialized);
            Assert.True(Menu.LastInstance.ContentLoaded);
            Keyboard.Current = new KeyboardState();
        }
    }
}
