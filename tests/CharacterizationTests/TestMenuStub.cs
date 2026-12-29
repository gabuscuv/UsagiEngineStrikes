using System;
using _4thof4th.GameStates;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace _4thof4th.Class
{
    // Headless test stand-in for the production Menu class. It records that
    // sceneLoader's recovery path constructs, initializes and loads a menu
    // screen through GameStateManager without requiring graphics content.
    internal sealed class Menu : GameState
    {
        public static Menu LastInstance;
        public static int CreateCount;
        public static bool FailUnloadContent;

        public bool Initialized { get; private set; }
        public bool ContentLoaded { get; private set; }

        public Menu(GraphicsDevice graphicsDevice, GraphicsDeviceManager graphics)
            : base(graphicsDevice, graphics)
        {
            LastInstance = this;
            CreateCount++;
        }

        public static void Reset()
        {
            LastInstance = null;
            CreateCount = 0;
            FailUnloadContent = false;
        }

        public override void Initialize()
        {
            Initialized = true;
        }

        public override void LoadContent(ContentManager content)
        {
            ContentLoaded = true;
        }

        public override void UnloadContent()
        {
            if (FailUnloadContent) throw new InvalidOperationException("menu unload failure");
        }

        public override void Update(GameTime gameTime)
        {
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
        }
    }
}
