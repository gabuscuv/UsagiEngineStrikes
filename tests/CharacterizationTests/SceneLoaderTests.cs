using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Structures;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using _4thof4th;
using _4thof4th.Class;
using _4thof4th.GameStates;

namespace CharacterizationTests
{
    internal static class SceneLoaderTests
    {
        public static void Register(List<KeyValuePair<string, Action>> tests)
        {
            tests.AddTest("SceneLoader_valid_repository_maps_initialize_talking_state", ValidRepositoryMapsInitializeTalkingState);
            tests.AddTest("SceneLoader_load_returns_explicit_results_without_exposing_failed_scene", LoadReturnsExplicitResultsWithoutExposingFailedScene);
            tests.AddTest("SceneLoader_valid_map_with_empty_optional_values_initializes_safely", ValidMapWithEmptyOptionalValuesInitializesSafely);
            tests.AddTest("SceneLoader_loading_state_update_is_safe_before_load", LoadingStateUpdateIsSafeBeforeLoad);
            tests.AddTest("SceneLoader_missing_map_enters_error_state_and_returns_to_menu", MissingMapEntersErrorStateAndReturnsToMenu);
            tests.AddTest("SceneLoader_repeated_failures_return_menu_and_valid_map_loads_afterwards", RepeatedFailuresReturnMenuAndValidMapLoadsAfterwards);
            tests.AddTest("SceneLoader_content_load_failure_enters_error_state_and_recovers", ContentLoadFailureEntersErrorStateAndRecovers);
            tests.AddTest("SceneLoader_unexpected_content_exception_is_not_swallowed", UnexpectedContentExceptionIsNotSwallowed);
            tests.AddTest("SceneLoader_player_false_map_is_rejected_without_battle_and_recovers", PlayerFalseMapIsRejectedWithoutBattleAndRecovers);
            tests.AddTest("SceneLoader_update_handles_null_dialogue_state_without_crash", UpdateHandlesNullDialogueStateWithoutCrash);
        }

        private static string RepositoryMapPath(string mapName)
        {
            return Path.Combine(RepositoryFixtures.FindRepoRoot(), "4thof4th", "maps", mapName + ".ubm");
        }

        private static void ResetSceneRuntime()
        {
            TestEnvironment.Reset();
            Menu.Reset();
            FieldInfo instanceField = typeof(GameStateManager).GetField(
                "instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(instanceField, "GameStateManager.instance field");
            instanceField.SetValue(null, null);
        }

        private static sceneLoader CreateLoader(string mapPath)
        {
            return new sceneLoader(mapPath, false, new GraphicsDevice(), new GraphicsDeviceManager());
        }

        private static void StartLoader(sceneLoader loader, ContentManager content)
        {
            GameStateManager.Instance.SetContent(content);
            GameStateManager.Instance.AddScreen(loader);
        }

        private static T GetPrivateField<T>(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, "Expected private field " + name);
            return (T)field.GetValue(target);
        }

        private static void SetPrivateField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, "Expected private field " + name);
            field.SetValue(target, value);
        }

        private static string Mode(sceneLoader loader)
        {
            return GetPrivateField<object>(loader, "inputmode").ToString();
        }

        private static int BulletListCount(sceneLoader loader)
        {
            return ((IList)GetPrivateField<object>(loader, "bulletList")).Count;
        }

        private static string ErrorDialogText(sceneLoader loader)
        {
            object dialog = GetPrivateField<object>(loader, "s");
            Assert.NotNull(dialog, "Error dialog");
            string[] segments = GetPrivateField<string[]>(dialog, "text");
            return string.Join(";", segments);
        }

        private static void AssertErrorState(sceneLoader loader)
        {
            Assert.Equal("Error", Mode(loader));
            Assert.Null(GetPrivateField<object>(loader, "Scene"));
            Assert.Null(GetPrivateField<object>(loader, "player"));
            Assert.Null(GetPrivateField<object>(loader, "background"));
            Assert.Equal(0, BulletListCount(loader));
            Assert.NotNull(GetPrivateField<object>(loader, "s"));
            Assert.NotNull(GetPrivateField<object>(loader, "font"));
            Assert.Contains("pulsa Z para volver", ErrorDialogText(loader));
        }

        private static void TickManager(float seconds)
        {
            GameStateManager.Instance.Update(new GameTime(TimeSpan.FromSeconds(seconds)));
        }

        private static void PumpUntilMenu(int expectedMenuCount)
        {
            Keyboard.Current = new KeyboardState(Keys.Z);
            for (int update = 0; update < 5000; update++)
            {
                if (Menu.CreateCount >= expectedMenuCount) return;
                TickManager(1f);
            }
            Assert.True(Menu.CreateCount >= expectedMenuCount,
                "Expected return to menu; menu count=" + Menu.CreateCount + ", expected=" + expectedMenuCount);
        }

        private static void ValidRepositoryMapsInitializeTalkingState()
        {
            string[] names = { "scenetest", "scenetest2" };
            for (int i = 0; i < names.Length; i++)
            {
                ResetSceneRuntime();
                ContentManager content = new ContentManager();
                sceneLoader loader = CreateLoader(RepositoryMapPath(names[i]));
                StartLoader(loader, content);

                Assert.Equal("Talking", Mode(loader), names[i]);
                Assert.NotNull(GetPrivateField<object>(loader, "Scene"), names[i]);
                Assert.NotNull(GetPrivateField<object>(loader, "player"), names[i]);
                Assert.NotNull(GetPrivateField<object>(loader, "s"), names[i]);
                Assert.NotNull(GetPrivateField<object>(loader, "background"), names[i]);
                Assert.NotNull(GetPrivateField<object>(loader, "font"), names[i]);
                Assert.NotNull(GetPrivateField<object>(loader, "fontDOS"), names[i]);
                Assert.Equal(2, BulletListCount(loader), names[i]);

                TickManager(0.02f);
                Assert.Equal("Talking", Mode(loader), names[i]);
            }
        }

        private static void LoadReturnsExplicitResultsWithoutExposingFailedScene()
        {
            using (SceneMapLoadingTests.TempDirectory temp = new SceneMapLoadingTests.TempDirectory())
            {
                ResetSceneRuntime();
                sceneLoader loader = CreateLoader(RepositoryMapPath("scenetest"));

                SceneMapLoadResult success = loader.load(RepositoryMapPath("scenetest"));
                Assert.Equal(SceneMapLoadStatus.Success, success.Status);
                Assert.True(success.Succeeded);
                Assert.NotNull(success.Document);
                Assert.NotNull(GetPrivateField<object>(loader, "Scene"));

                SceneMapLoadResult missing = loader.load(temp.MissingPath("missing.ubm"));
                Assert.Equal(SceneMapLoadStatus.MissingMap, missing.Status);
                Assert.False(missing.Succeeded);
                Assert.Null(missing.Document);
                Assert.False(string.IsNullOrEmpty(missing.ErrorMessage));
                Assert.Null(GetPrivateField<object>(loader, "Scene"));

                string malformedPath = temp.WriteFile("malformed.ubm", Encoding.ASCII.GetBytes("NOTAMAP_0000000"));
                SceneMapLoadResult malformed = loader.load(malformedPath);
                Assert.Equal(SceneMapLoadStatus.InvalidMap, malformed.Status);
                Assert.Null(GetPrivateField<object>(loader, "Scene"));

                byte[] wrongVersionBytes = File.ReadAllBytes(RepositoryMapPath("scenetest"));
                wrongVersionBytes[8] = 2;
                string wrongVersionPath = temp.WriteFile("wrong-version.ubm", wrongVersionBytes);
                SceneMapLoadResult wrongVersion = loader.load(wrongVersionPath);
                Assert.Equal(SceneMapLoadStatus.UnsupportedMapVersion, wrongVersion.Status);
                Assert.Null(GetPrivateField<object>(loader, "Scene"));

                SceneMapLoadResult unreadable = loader.load(temp.Root);
                Assert.Equal(SceneMapLoadStatus.UnreadableMap, unreadable.Status);
                Assert.Null(GetPrivateField<object>(loader, "Scene"));
            }
        }

        private static void ValidMapWithEmptyOptionalValuesInitializesSafely()
        {
            using (SceneMapLoadingTests.TempDirectory temp = new SceneMapLoadingTests.TempDirectory())
            {
                ResetSceneRuntime();
                scene emptyOptionals = new scene(
                    true, "", false, false, null, false, "", false, false, "");
                string path = temp.WriteFile(
                    "empty-optionals.ubm",
                    SceneMapWriter.Write(new SceneMapDocument(emptyOptionals, "")));
                ContentManager content = new ContentManager();
                sceneLoader loader = CreateLoader(path);
                StartLoader(loader, content);

                Assert.Equal("Talking", Mode(loader));
                Assert.NotNull(GetPrivateField<object>(loader, "Scene"));
                Assert.NotNull(GetPrivateField<object>(loader, "player"));
                Assert.Null(GetPrivateField<object>(loader, "background"));
                Assert.NotNull(GetPrivateField<object>(loader, "s"));
                Assert.Equal(2, BulletListCount(loader));

                Keyboard.Current = new KeyboardState();
                TickManager(1f);
                Assert.Equal("Talking", Mode(loader));

                Keyboard.Current = new KeyboardState(Keys.Z);
                TickManager(1f);
                Assert.Equal("Battle", Mode(loader));
                TickManager(0.02f);
                Assert.Equal("Battle", Mode(loader));
            }
        }

        private static void LoadingStateUpdateIsSafeBeforeLoad()
        {
            ResetSceneRuntime();
            sceneLoader loader = CreateLoader(RepositoryMapPath("scenetest"));
            loader.Initialize();

            Assert.Equal("Loading", Mode(loader));
            Assert.Null(GetPrivateField<object>(loader, "Scene"));
            Assert.Null(GetPrivateField<object>(loader, "player"));
            Assert.Null(GetPrivateField<object>(loader, "s"));
            Assert.Equal(0, BulletListCount(loader));

            Keyboard.Current = new KeyboardState(Keys.Z);
            loader.Update(new GameTime(TimeSpan.FromSeconds(1)));
            Assert.Equal("Loading", Mode(loader));
            Assert.Null(GetPrivateField<object>(loader, "player"));
            Assert.Null(GetPrivateField<object>(loader, "s"));
            Assert.Equal(0, BulletListCount(loader));
        }

        private static void MissingMapEntersErrorStateAndReturnsToMenu()
        {
            using (SceneMapLoadingTests.TempDirectory temp = new SceneMapLoadingTests.TempDirectory())
            {
                ResetSceneRuntime();
                ContentManager content = new ContentManager();
                sceneLoader loader = CreateLoader(temp.MissingPath("missing.ubm"));
                StartLoader(loader, content);

                AssertErrorState(loader);
                SceneMapLoadResult lastResult = GetPrivateField<SceneMapLoadResult>(loader, "lastLoadResult");
                Assert.NotNull(lastResult);
                Assert.Equal(SceneMapLoadStatus.MissingMap, lastResult.Status);
                Assert.False(string.IsNullOrEmpty(lastResult.ErrorMessage));

                Keyboard.Current = new KeyboardState();
                TickManager(1f);
                Assert.Equal("Error", Mode(loader));
                Assert.Equal(0, Menu.CreateCount);

                PumpUntilMenu(1);
                Assert.NotNull(Menu.LastInstance);
                Assert.True(Menu.LastInstance.Initialized);
                Assert.True(Menu.LastInstance.ContentLoaded);
                Assert.Null(GetPrivateField<object>(loader, "Scene"));
                Assert.Null(GetPrivateField<object>(loader, "player"));
                Assert.Null(GetPrivateField<object>(loader, "s"));
                Assert.Equal(0, BulletListCount(loader));
            }
        }

        private static void RepeatedFailuresReturnMenuAndValidMapLoadsAfterwards()
        {
            using (SceneMapLoadingTests.TempDirectory temp = new SceneMapLoadingTests.TempDirectory())
            {
                ResetSceneRuntime();
                ContentManager content = new ContentManager();
                GameStateManager.Instance.SetContent(content);

                sceneLoader firstFailure = CreateLoader(temp.MissingPath("missing.ubm"));
                StartLoader(firstFailure, content);
                AssertErrorState(firstFailure);
                PumpUntilMenu(1);
                Assert.Equal(1, Menu.CreateCount);
                Assert.True(Menu.LastInstance.Initialized);
                Assert.True(Menu.LastInstance.ContentLoaded);

                string malformedPath = temp.WriteFile("malformed.ubm", Encoding.ASCII.GetBytes("NOTAMAP_0000000"));
                sceneLoader secondFailure = CreateLoader(malformedPath);
                GameStateManager.Instance.ChangeScreen(secondFailure);
                AssertErrorState(secondFailure);
                PumpUntilMenu(2);
                Assert.Equal(2, Menu.CreateCount);
                Assert.True(Menu.LastInstance.Initialized);
                Assert.True(Menu.LastInstance.ContentLoaded);

                Keyboard.Current = new KeyboardState();
                sceneLoader valid = CreateLoader(RepositoryMapPath("scenetest"));
                GameStateManager.Instance.ChangeScreen(valid);
                Assert.Equal("Talking", Mode(valid));
                Assert.NotNull(GetPrivateField<object>(valid, "Scene"));
                Assert.NotNull(GetPrivateField<object>(valid, "player"));
                Assert.NotNull(GetPrivateField<object>(valid, "s"));
                Assert.Equal(2, BulletListCount(valid));
                Assert.Equal(2, Menu.CreateCount);

                TickManager(0.02f);
                Assert.Equal("Talking", Mode(valid));
            }
        }

        private static void ContentLoadFailureEntersErrorStateAndRecovers()
        {
            using (SceneMapLoadingTests.TempDirectory temp = new SceneMapLoadingTests.TempDirectory())
            {
                ResetSceneRuntime();
                scene map = new scene(
                    true, "Background/missing_asset", false, false, null,
                    false, "", false, false, "hello");
                string path = temp.WriteFile(
                    "missing-background.ubm",
                    SceneMapWriter.Write(new SceneMapDocument(map, "")));

                ContentManager content = new ContentManager();
                content.FailAssetName = "Background/missing_asset";
                content.FailException = new ContentLoadException("missing background");
                sceneLoader loader = CreateLoader(path);
                StartLoader(loader, content);

                AssertErrorState(loader);
                Assert.Null(GetPrivateField<object>(loader, "player"));
                Assert.Equal(0, BulletListCount(loader));

                PumpUntilMenu(1);
                Assert.Equal(1, Menu.CreateCount);
                Assert.True(Menu.LastInstance.Initialized);
                Assert.True(Menu.LastInstance.ContentLoaded);
            }
        }

        private static void UnexpectedContentExceptionIsNotSwallowed()
        {
            ResetSceneRuntime();
            sceneLoader loader = CreateLoader(RepositoryMapPath("scenetest"));
            loader.Initialize();
            ContentManager content = new ContentManager();
            content.FailAssetName = "Fonts/debug";
            content.FailException = new InvalidOperationException("programming error");

            Assert.Throws<InvalidOperationException>(delegate { loader.LoadContent(content); });
            Assert.Equal("Loading", Mode(loader));
        }

        private static void PlayerFalseMapIsRejectedWithoutBattleAndRecovers()
        {
            using (SceneMapLoadingTests.TempDirectory temp = new SceneMapLoadingTests.TempDirectory())
            {
                ResetSceneRuntime();
                scene noPlayer = new scene(
                    false, "Background/background_battle", false, false, null,
                    false, "", false, false, "text");
                string path = temp.WriteFile(
                    "no-player.ubm",
                    SceneMapWriter.Write(new SceneMapDocument(noPlayer, "")));
                ContentManager content = new ContentManager();
                sceneLoader loader = CreateLoader(path);
                StartLoader(loader, content);

                AssertErrorState(loader);
                Assert.Null(GetPrivateField<object>(loader, "player"));

                PumpUntilMenu(1);
                Assert.Equal(1, Menu.CreateCount);
                Assert.True(Menu.LastInstance.Initialized);
                Assert.True(Menu.LastInstance.ContentLoaded);
            }
        }

        private static void UpdateHandlesNullDialogueStateWithoutCrash()
        {
            ResetSceneRuntime();
            ContentManager content = new ContentManager();
            sceneLoader loader = CreateLoader(RepositoryMapPath("scenetest"));
            StartLoader(loader, content);
            Assert.Equal("Talking", Mode(loader));
            Assert.NotNull(GetPrivateField<object>(loader, "player"));
            Assert.NotNull(GetPrivateField<object>(loader, "s"));

            SetPrivateField(loader, "s", null);
            Keyboard.Current = new KeyboardState();
            TickManager(0.02f);
            Assert.Equal("Battle", Mode(loader));

            TickManager(0.02f);
            Assert.Equal("Battle", Mode(loader));
        }
    }
}
