using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;

namespace _4thof4th.GameStates
{
    class GameStateManager
    {
        private sealed class ScreenEntry
        {
            public IGameState State;
            public bool Unloaded;
            public bool Disposed;

            public ScreenEntry(IGameState state)
            {
                State = state;
            }
        }

        // Instance of the game state manager     
        private static GameStateManager instance;

        // Stack for the screens     
        private Stack<ScreenEntry> screens = new Stack<ScreenEntry>();
        private ContentManager content;

        public static GameStateManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = new GameStateManager();
                }
                return instance;
            }
        }

        public void SetContent(ContentManager content)
        {
            this.content = content;
        }

        public IGameState CurrentScreen
        {
            get { return screens.Count > 0 ? screens.Peek().State : null; }
        }

        public void AddScreen(IGameState screen)
        {
            if (screen == null) throw new ArgumentNullException("screen");
            ScreenEntry entry = InitializeAndLoad(screen);
            screens.Push(entry);
        }

        private ScreenEntry InitializeAndLoad(IGameState screen)
        {
            ScreenEntry entry = new ScreenEntry(screen);
            try
            {
                screen.Initialize();
                screen.RefreshViewport();
                if (content != null)
                {
                    screen.LoadContent(content);
                }
            }
            catch (Exception original)
            {
                List<Exception> cleanupFailures = new List<Exception>();
                CleanupEntry(entry, cleanupFailures);
                AttachCleanupFailures(original, cleanupFailures);
                throw;
            }
            return entry;
        }

        // Removes the top screen from the stack
        public void RemoveScreen()
        {
            if (screens.Count > 0)
            {
                ScreenEntry entry = screens.Pop();
                List<Exception> failures = new List<Exception>();
                CleanupEntry(entry, failures);
                StopActiveAudio(failures);
                ThrowCleanupFailures(failures);
            }
        }

        // Clears all the screen from the list
        public void ClearScreens()
        {
            if (screens.Count == 0) return;
            List<Exception> failures = new List<Exception>();
            while (screens.Count > 0)
            {
                ScreenEntry entry = screens.Pop();
                CleanupEntry(entry, failures);
            }
            StopActiveAudio(failures);
            ThrowCleanupFailures(failures);
        }

        public void ChangeScreen(IGameState screen)
        {
            if (screen == null) throw new ArgumentNullException("screen");
            ScreenEntry entry = InitializeAndLoad(screen);
            List<Exception> failures = new List<Exception>();
            StopActiveAudio(failures);
            while (screens.Count > 0)
            {
                ScreenEntry oldEntry = screens.Pop();
                CleanupEntry(oldEntry, failures);
            }
            if (failures.Count > 0)
            {
                CleanupEntry(entry, failures);
                ThrowCleanupFailures(failures);
            }
            screens.Push(entry);
        }

        private static void StopActiveAudio(List<Exception> failures)
        {
            try
            {
                _4thof4th.NeoRetroAudioEngine.Stop();
            }
            catch (Exception exception)
            {
                failures.Add(exception);
            }
        }

        private static void CleanupEntry(ScreenEntry entry, List<Exception> failures)
        {
            if (entry == null) return;
            if (!entry.Unloaded)
            {
                entry.Unloaded = true;
                try
                {
                    entry.State.UnloadContent();
                }
                catch (Exception exception)
                {
                    failures.Add(exception);
                }
            }
            if (!entry.Disposed)
            {
                entry.Disposed = true;
                try
                {
                    entry.State.Dispose();
                }
                catch (Exception exception)
                {
                    failures.Add(exception);
                }
            }
        }

        private static void AttachCleanupFailures(Exception original, List<Exception> cleanupFailures)
        {
            if (original == null || cleanupFailures == null || cleanupFailures.Count == 0) return;
            if (cleanupFailures.Count == 1)
            {
                original.Data["CleanupException"] = cleanupFailures[0];
            }
            else
            {
                original.Data["CleanupExceptions"] = cleanupFailures.ToArray();
            }
        }

        private static void ThrowCleanupFailures(List<Exception> failures)
        {
            if (failures == null || failures.Count == 0) return;
            if (failures.Count == 1)
            {
                ExceptionDispatchInfo.Capture(failures[0]).Throw();
                throw failures[0];
            }
            throw new AggregateException("One or more screens failed during cleanup.", failures);
        }

        // Updates the top screen.
        public void Update(GameTime gameTime)
        {
            if (screens.Count > 0)
            {
                screens.Peek().State.RefreshViewport();
                screens.Peek().State.Update(gameTime);
            }
        }

        // Renders the top screen.
        public void Draw(SpriteBatch spriteBatch)
        {
            if (screens.Count > 0)
            {
                screens.Peek().State.RefreshViewport();
                screens.Peek().State.Draw(spriteBatch);
            }
        }

        public void UnloadContent()
        {
            ClearScreens();
        }
    }
}
