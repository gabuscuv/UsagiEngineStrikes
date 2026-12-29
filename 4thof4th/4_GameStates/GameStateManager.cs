using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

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
            catch
            {
                Cleanup(entry);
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
                Cleanup(entry);
            }
        }

        // Clears all the screen from the list
        public void ClearScreens()
        {
            while (screens.Count > 0)
            {
                ScreenEntry entry = screens.Pop();
                Cleanup(entry);
            }
        }

        public void ChangeScreen(IGameState screen)
        {
            if (screen == null) throw new ArgumentNullException("screen");
            ScreenEntry entry = InitializeAndLoad(screen);
            try
            {
                ClearScreens();
            }
            catch
            {
                Cleanup(entry);
                throw;
            }
            screens.Push(entry);
        }

        private void Cleanup(ScreenEntry entry)
        {
            if (entry == null) return;
            try
            {
                if (!entry.Unloaded)
                {
                    entry.Unloaded = true;
                    entry.State.UnloadContent();
                }
            }
            finally
            {
                if (!entry.Disposed)
                {
                    entry.Disposed = true;
                    entry.State.Dispose();
                }
            }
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
