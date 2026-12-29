using System;
using System.Collections;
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
    internal sealed class LifecycleTestState : GameState
    {
        public int InitializeCount;
        public int LoadContentCount;
        public int UnloadContentCount;
        public int DisposeCount;
        public int UpdateCount;
        public int DrawCount;
        public bool FailInitialize;
        public bool FailLoadContent;
        public bool FailUnloadContent;
        public bool FailDispose;

        public LifecycleTestState()
            : base(new GraphicsDevice(), new GraphicsDeviceManager())
        {
        }

        public override void Initialize()
        {
            InitializeCount++;
            if (FailInitialize) throw new InvalidOperationException("initialize failure");
        }

        public override void LoadContent(ContentManager content)
        {
            LoadContentCount++;
            if (FailLoadContent) throw new InvalidOperationException("load failure");
        }

        public override void UnloadContent()
        {
            UnloadContentCount++;
            if (FailUnloadContent) throw new InvalidOperationException("unload failure");
        }

        public override void Dispose()
        {
            DisposeCount++;
            base.Dispose();
            if (FailDispose) throw new InvalidOperationException("dispose failure");
        }

        public override void Update(GameTime gameTime)
        {
            UpdateCount++;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            DrawCount++;
        }
    }

    internal static class LifecycleTests
    {
        public static void Register(List<KeyValuePair<string, Action>> tests)
        {
            tests.AddTest("Lifecycle_add_and_remove_screen_initialize_load_unload_dispose_once", AddAndRemoveScreenOnce);
            tests.AddTest("Lifecycle_change_screen_cleans_up_old_screen_once_after_new_is_ready", ChangeScreenCleansOldOnce);
            tests.AddTest("Lifecycle_failed_change_keeps_previous_screen_and_cleans_failed_screen", FailedChangeKeepsPrevious);
            tests.AddTest("Lifecycle_failed_add_screen_does_not_change_active_stack", FailedAddDoesNotChangeStack);
            tests.AddTest("Lifecycle_unload_content_cleans_entire_stack_exactly_once", UnloadContentCleansStackOnce);
            tests.AddTest("Lifecycle_dialog_dispose_releases_owned_texture_and_keyboard_once", DialogDisposeReleasesOwnedResources);
            tests.AddTest("Lifecycle_scene_loader_unload_disposes_dialog_and_clears_state", SceneLoaderUnloadDisposesDialog);
            tests.AddTest("Lifecycle_failed_init_or_load_preserves_original_error_when_cleanup_also_throws", FailedInitOrLoadPreservesOriginalError);
            tests.AddTest("Lifecycle_clear_screens_attempts_every_cleanup_and_empties_stack_on_failures", ClearScreensContinuesAfterCleanupFailure);
            tests.AddTest("Lifecycle_failed_change_cleans_new_screen_and_leaves_no_partial_stack", FailedChangeWithCleanupFailureIsStackSafe);
            tests.AddTest("Lifecycle_startup_unload_disposes_sprite_batch_even_if_screen_cleanup_throws", StartupUnloadDisposesSpriteBatch);
        }

        private static void ResetManager()
        {
            FieldInfo instanceField = typeof(GameStateManager).GetField(
                "instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(instanceField, "GameStateManager.instance field");
            instanceField.SetValue(null, null);
        }

        private static object GetPrivateField(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(
                name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, "Expected private field " + name);
            return field.GetValue(target);
        }

        private static string RepositoryMapPath(string mapName)
        {
            return Path.Combine(RepositoryFixtures.FindRepoRoot(), "4thof4th", "maps", mapName + ".ubm");
        }

        private static void AddAndRemoveScreenOnce()
        {
            ResetManager();
            GameStateManager manager = GameStateManager.Instance;
            manager.SetContent(new ContentManager());
            LifecycleTestState state = new LifecycleTestState();

            manager.AddScreen(state);
            Assert.Equal(1, state.InitializeCount);
            Assert.Equal(1, state.LoadContentCount);
            Assert.Equal(0, state.UnloadContentCount);
            Assert.Equal(0, state.DisposeCount);

            manager.Update(new GameTime(TimeSpan.FromSeconds(0.02)));
            manager.Draw(new SpriteBatch());
            Assert.Equal(1, state.UpdateCount);
            Assert.Equal(1, state.DrawCount);

            manager.RemoveScreen();
            Assert.Equal(1, state.UnloadContentCount);
            Assert.Equal(1, state.DisposeCount);

            manager.RemoveScreen();
            Assert.Equal(1, state.UnloadContentCount);
            Assert.Equal(1, state.DisposeCount);
        }

        private static void ChangeScreenCleansOldOnce()
        {
            ResetManager();
            GameStateManager manager = GameStateManager.Instance;
            manager.SetContent(new ContentManager());
            LifecycleTestState oldState = new LifecycleTestState();
            LifecycleTestState newState = new LifecycleTestState();

            manager.AddScreen(oldState);
            manager.ChangeScreen(newState);

            Assert.Equal(1, oldState.UnloadContentCount);
            Assert.Equal(1, oldState.DisposeCount);
            Assert.Equal(1, newState.InitializeCount);
            Assert.Equal(1, newState.LoadContentCount);
            Assert.Equal(0, newState.UnloadContentCount);
            Assert.Equal(0, newState.DisposeCount);

            manager.Update(new GameTime(TimeSpan.FromSeconds(0.02)));
            manager.Draw(new SpriteBatch());
            Assert.Equal(0, oldState.UpdateCount);
            Assert.Equal(0, oldState.DrawCount);
            Assert.Equal(1, newState.UpdateCount);
            Assert.Equal(1, newState.DrawCount);

            manager.RemoveScreen();
            Assert.Equal(1, newState.UnloadContentCount);
            Assert.Equal(1, newState.DisposeCount);
        }

        private static void FailedChangeKeepsPrevious()
        {
            ResetManager();
            GameStateManager manager = GameStateManager.Instance;
            manager.SetContent(new ContentManager());
            LifecycleTestState oldState = new LifecycleTestState();
            LifecycleTestState failing = new LifecycleTestState();
            failing.FailLoadContent = true;

            manager.AddScreen(oldState);
            Assert.Throws<InvalidOperationException>(delegate { manager.ChangeScreen(failing); });

            Assert.Equal(1, failing.InitializeCount);
            Assert.Equal(1, failing.LoadContentCount);
            Assert.Equal(1, failing.UnloadContentCount);
            Assert.Equal(1, failing.DisposeCount);
            Assert.Equal(0, oldState.UnloadContentCount);
            Assert.Equal(0, oldState.DisposeCount);

            manager.Update(new GameTime(TimeSpan.FromSeconds(0.02)));
            manager.Draw(new SpriteBatch());
            Assert.Equal(1, oldState.UpdateCount);
            Assert.Equal(1, oldState.DrawCount);

            LifecycleTestState replacement = new LifecycleTestState();
            manager.ChangeScreen(replacement);
            Assert.Equal(1, oldState.UnloadContentCount);
            Assert.Equal(1, oldState.DisposeCount);
            Assert.Equal(1, replacement.InitializeCount);
            Assert.Equal(1, replacement.LoadContentCount);
        }

        private static void FailedAddDoesNotChangeStack()
        {
            ResetManager();
            GameStateManager manager = GameStateManager.Instance;
            manager.SetContent(new ContentManager());
            LifecycleTestState oldState = new LifecycleTestState();
            manager.AddScreen(oldState);

            LifecycleTestState failingLoad = new LifecycleTestState();
            failingLoad.FailLoadContent = true;
            Assert.Throws<InvalidOperationException>(delegate { manager.AddScreen(failingLoad); });
            Assert.Equal(1, failingLoad.InitializeCount);
            Assert.Equal(1, failingLoad.LoadContentCount);
            Assert.Equal(1, failingLoad.UnloadContentCount);
            Assert.Equal(1, failingLoad.DisposeCount);

            LifecycleTestState failingInit = new LifecycleTestState();
            failingInit.FailInitialize = true;
            Assert.Throws<InvalidOperationException>(delegate { manager.AddScreen(failingInit); });
            Assert.Equal(1, failingInit.InitializeCount);
            Assert.Equal(0, failingInit.LoadContentCount);
            Assert.Equal(1, failingInit.UnloadContentCount);
            Assert.Equal(1, failingInit.DisposeCount);

            manager.Update(new GameTime(TimeSpan.FromSeconds(0.02)));
            Assert.Equal(1, oldState.UpdateCount);
            Assert.Equal(0, oldState.UnloadContentCount);
            Assert.Equal(0, oldState.DisposeCount);
        }

        private static void UnloadContentCleansStackOnce()
        {
            ResetManager();
            GameStateManager manager = GameStateManager.Instance;
            manager.SetContent(new ContentManager());
            LifecycleTestState lower = new LifecycleTestState();
            LifecycleTestState upper = new LifecycleTestState();
            manager.AddScreen(lower);
            manager.AddScreen(upper);

            manager.UnloadContent();
            Assert.Equal(1, lower.UnloadContentCount);
            Assert.Equal(1, lower.DisposeCount);
            Assert.Equal(1, upper.UnloadContentCount);
            Assert.Equal(1, upper.DisposeCount);

            manager.UnloadContent();
            manager.Update(new GameTime(TimeSpan.FromSeconds(0.02)));
            manager.Draw(new SpriteBatch());
            manager.RemoveScreen();
            Assert.Equal(1, lower.UnloadContentCount);
            Assert.Equal(1, lower.DisposeCount);
            Assert.Equal(1, upper.UnloadContentCount);
            Assert.Equal(1, upper.DisposeCount);
        }

        private static void DialogDisposeReleasesOwnedResources()
        {
            TestEnvironment.Reset();
            NEIO.KeyboardLedRestoreCount = 0;
            Dialog dialog = new Dialog(new GraphicsDevice(), "hello");
            dialog.usagiscript("_us_kbr_en");
            Texture2D texture = (Texture2D)GetPrivateField(dialog, "dialog");
            Assert.NotNull(texture);
            Assert.False(texture.IsDisposed);

            dialog.Dispose();
            Assert.True(texture.IsDisposed);
            Assert.Equal(1, NEIO.KeyboardLedRestoreCount);
            Assert.Null(GetPrivateField(dialog, "dialog"));

            dialog.Dispose();
            Assert.Equal(1, NEIO.KeyboardLedRestoreCount);
        }

        private static void FailedInitOrLoadPreservesOriginalError()
        {
            ResetManager();
            GameStateManager manager = GameStateManager.Instance;
            manager.SetContent(new ContentManager());

            LifecycleTestState failingLoad = new LifecycleTestState();
            failingLoad.FailLoadContent = true;
            failingLoad.FailUnloadContent = true;
            failingLoad.FailDispose = true;
            Exception loadError = null;
            try
            {
                manager.AddScreen(failingLoad);
            }
            catch (Exception exception)
            {
                loadError = exception;
            }
            Assert.NotNull(loadError, "load failure must propagate");
            Assert.Equal(typeof(InvalidOperationException), loadError.GetType());
            Assert.Equal("load failure", loadError.Message);
            Assert.Equal(1, failingLoad.UnloadContentCount);
            Assert.Equal(1, failingLoad.DisposeCount);
            Exception[] loadCleanup = loadError.Data["CleanupExceptions"] as Exception[];
            Assert.NotNull(loadCleanup, "both cleanup failures attached");
            Assert.Equal(2, loadCleanup.Length);
            Assert.Equal("unload failure", loadCleanup[0].Message);
            Assert.Equal("dispose failure", loadCleanup[1].Message);

            LifecycleTestState failingInit = new LifecycleTestState();
            failingInit.FailInitialize = true;
            failingInit.FailUnloadContent = true;
            Exception initError = null;
            try
            {
                manager.AddScreen(failingInit);
            }
            catch (Exception exception)
            {
                initError = exception;
            }
            Assert.NotNull(initError, "initialize failure must propagate");
            Assert.Equal(typeof(InvalidOperationException), initError.GetType());
            Assert.Equal("initialize failure", initError.Message);
            Assert.Equal(1, failingInit.UnloadContentCount);
            Assert.Equal(1, failingInit.DisposeCount);
            Exception initCleanup = initError.Data["CleanupException"] as Exception;
            Assert.NotNull(initCleanup, "cleanup failure attached");
            Assert.Equal("unload failure", initCleanup.Message);
        }

        private static void ClearScreensContinuesAfterCleanupFailure()
        {
            ResetManager();
            GameStateManager manager = GameStateManager.Instance;
            manager.SetContent(new ContentManager());
            LifecycleTestState lower = new LifecycleTestState();
            LifecycleTestState middle = new LifecycleTestState();
            LifecycleTestState upper = new LifecycleTestState();
            middle.FailUnloadContent = true;
            manager.AddScreen(lower);
            manager.AddScreen(middle);
            manager.AddScreen(upper);

            Assert.Throws<InvalidOperationException>(delegate { manager.UnloadContent(); });
            Assert.Equal(1, lower.UnloadContentCount);
            Assert.Equal(1, lower.DisposeCount);
            Assert.Equal(1, middle.UnloadContentCount);
            Assert.Equal(1, middle.DisposeCount);
            Assert.Equal(1, upper.UnloadContentCount);
            Assert.Equal(1, upper.DisposeCount);

            manager.Update(new GameTime(TimeSpan.FromSeconds(0.02)));
            manager.Draw(new SpriteBatch());
            manager.UnloadContent();
            Assert.Equal(1, lower.UnloadContentCount);
            Assert.Equal(1, middle.DisposeCount);
            Assert.Equal(1, upper.DisposeCount);
        }

        private static void FailedChangeWithCleanupFailureIsStackSafe()
        {
            ResetManager();
            GameStateManager manager = GameStateManager.Instance;
            manager.SetContent(new ContentManager());
            LifecycleTestState oldState = new LifecycleTestState();
            LifecycleTestState newState = new LifecycleTestState();
            oldState.FailUnloadContent = true;
            manager.AddScreen(oldState);

            Assert.Throws<InvalidOperationException>(delegate { manager.ChangeScreen(newState); });
            Assert.Equal(1, oldState.UnloadContentCount);
            Assert.Equal(1, oldState.DisposeCount);
            Assert.Equal(1, newState.InitializeCount);
            Assert.Equal(1, newState.LoadContentCount);
            Assert.Equal(1, newState.UnloadContentCount);
            Assert.Equal(1, newState.DisposeCount);

            manager.Update(new GameTime(TimeSpan.FromSeconds(0.02)));
            manager.Draw(new SpriteBatch());
            Assert.Equal(0, oldState.UpdateCount);
            Assert.Equal(0, newState.UpdateCount);
            Assert.Equal(0, oldState.DrawCount);
            Assert.Equal(0, newState.DrawCount);
        }

        private static void InvokeLifecycleMethod(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(
                methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(method, "Expected lifecycle method " + methodName);
            try
            {
                method.Invoke(target, null);
            }
            catch (TargetInvocationException exception)
            {
                if (exception.InnerException != null) throw exception.InnerException;
                throw;
            }
        }

        private static void StartupUnloadDisposesSpriteBatch()
        {
            TestEnvironment.Reset();
            Menu.Reset();
            ResetManager();
            Startup startup = new Startup();
            InvokeLifecycleMethod(startup, "Initialize");
            InvokeLifecycleMethod(startup, "LoadContent");
            SpriteBatch batch = (SpriteBatch)GetPrivateField(startup, "spriteBatch");
            Assert.NotNull(batch);
            Assert.False(batch.IsDisposed);

            Menu.FailUnloadContent = true;
            Assert.Throws<InvalidOperationException>(delegate { InvokeLifecycleMethod(startup, "UnloadContent"); });
            Assert.True(batch.IsDisposed, "Startup.UnloadContent must dispose SpriteBatch");
            Assert.Null(GetPrivateField(startup, "spriteBatch"));
            Assert.Equal(1, NeoRetroAudioEngine.ShutdownCount, "Startup.UnloadContent must shut down audio");
            Menu.Reset();
        }

        private static void SceneLoaderUnloadDisposesDialog()
        {
            TestEnvironment.Reset();
            Menu.Reset();
            ResetManager();
            GameStateManager manager = GameStateManager.Instance;
            manager.SetContent(new ContentManager());
            sceneLoader loader = new sceneLoader(
                RepositoryMapPath("scenetest2"), false, new GraphicsDevice(), new GraphicsDeviceManager());
            manager.AddScreen(loader);

            object dialogObject = GetPrivateField(loader, "s");
            Assert.NotNull(dialogObject);
            Texture2D dialogTexture = (Texture2D)GetPrivateField(dialogObject, "dialog");
            Assert.NotNull(dialogTexture);
            Assert.False(dialogTexture.IsDisposed);
            Assert.Equal(2, ((IList)GetPrivateField(loader, "bulletList")).Count);

            manager.RemoveScreen();
            Assert.True(dialogTexture.IsDisposed);
            Assert.Null(GetPrivateField(loader, "s"));
            Assert.Null(GetPrivateField(loader, "player"));
            Assert.Equal(0, ((IList)GetPrivateField(loader, "bulletList")).Count);

            manager.UnloadContent();
            Assert.True(dialogTexture.IsDisposed);
        }
    }
}
