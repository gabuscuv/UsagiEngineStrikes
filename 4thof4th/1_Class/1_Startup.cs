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
                    if (spriteBatch != null)
                    {
                        spriteBatch.Dispose();
                        spriteBatch = null;
                    }
                }
            }
        }

        protected override void Update(GameTime gameTime)
        {   
            GameStateManager.Instance.Update(gameTime);
            /// Global Input
          // Cerrar el Juego
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed 
                || Keyboard.GetState().IsKeyDown(Keys.Escape))Exit();
            if(exit) Exit();
            // Pantalla Completa
            KeyboardState currentKeyboard = Keyboard.GetState();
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
            base.Draw(gameTime);
        }
    }
}
