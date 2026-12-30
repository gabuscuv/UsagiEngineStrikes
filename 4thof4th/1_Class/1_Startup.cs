using _4thof4th.Class;
using _4thof4th.GameStates;
using _4thof4th.Utils;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace _4thof4th
{
    /// <summary>
    ///  La clase Principal.
    /// </summary>
    public class Startup : Game
    {
        GraphicsDeviceManager graphics;
        SpriteBatch spriteBatch;
        private KeyboardState previousKeyboard;
        public static bool exit;
#if USAGI_TOOLS
        private ImGuiHostOverlay editorOverlay;
        private bool previousEditorToggle;
#endif
        public Startup()
        {
            graphics = new GraphicsDeviceManager(this)
            {
                // Resolucion por Defecto
                //PreferredBackBufferWidth = 800,PreferredBackBufferHeight = 600
                PreferredBackBufferWidth = 1280,PreferredBackBufferHeight = 720
                //PreferredBackBufferWidth = 1920,PreferredBackBufferHeight = 1080
            };
            Content.RootDirectory = "Content";
        }

        protected override void Initialize()
        {
            base.Initialize();
            spriteBatch = new SpriteBatch(GraphicsDevice);
            previousKeyboard = Keyboard.GetState();


        }

        protected override void LoadContent()
        {
            GameStateManager.Instance.SetContent(Content);
            GameStateManager.Instance.AddScreen(new Menu(GraphicsDevice,graphics));
            //GameStateManager.Instance.AddScreen(new sceneLoader(_4thof4th.Utils.GamePaths.MapPath("scenetest.ubm"), false, GraphicsDevice, graphics));
#if USAGI_TOOLS
            editorOverlay = new ImGuiHostOverlay(GraphicsDevice, Window, Services, Content.RootDirectory, this, graphics);
            previousEditorToggle = Keyboard.GetState().IsKeyDown(Keys.F10);
#endif
        }

        /// <summary>
        /// UnloadContent will be called once per game and is the place to unload
        /// game-specific content.
        /// </summary>
        protected override void UnloadContent()
        {
            try
            {
                GameStateManager.Instance.UnloadContent();
            }
            finally
            {
                try
                {
                    NeoRetroAudioEngine.Shutdown();
                }
                finally
                {
#if USAGI_TOOLS
                    try
                    {
                        if (editorOverlay != null)
                        {
                            editorOverlay.Dispose();
                            editorOverlay = null;
                        }
                    }
                    finally
                    {
#endif
                    if (spriteBatch != null)
                    {
                        spriteBatch.Dispose();
                        spriteBatch = null;
                    }
#if USAGI_TOOLS
                    }
#endif
                }
            }
        }

        protected override void Update(GameTime gameTime)
        {
            KeyboardState currentKeyboard = Keyboard.GetState();
#if USAGI_TOOLS
            if (editorOverlay != null)
            {
                bool editorToggleDown = currentKeyboard.IsKeyDown(Keys.F10);
                if (editorToggleDown && !previousEditorToggle)
                {
                    editorOverlay.Toggle();
                }
                previousEditorToggle = editorToggleDown;
                if (editorOverlay.IsOpen || editorOverlay.WantsKeyboardCapture || editorOverlay.WantsMouseCapture)
                {
                    float editorElapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;
                    editorOverlay.Update(editorElapsed);
                    previousKeyboard = currentKeyboard;
                    base.Update(gameTime);
                    return;
                }
            }
#endif
            GameStateManager.Instance.Update(gameTime);
            /// Global Input
          // Cerrar el Juego
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed 
                || currentKeyboard.IsKeyDown(Keys.Escape))Exit();
            if(exit) Exit();
            // Pantalla Completa
            if (InputEdges.FullscreenChordJustPressed(previousKeyboard, currentKeyboard))
            {
                graphics.ToggleFullScreen();
            }
            previousKeyboard = currentKeyboard;
            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime){
            GraphicsDevice.Clear(Color.CornflowerBlue);
            GameStateManager.Instance.Draw(spriteBatch);
#if USAGI_TOOLS
            if (editorOverlay != null)
            {
                editorOverlay.Draw();
            }
#endif
            base.Draw(gameTime);
        }
    }
}
