using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace _4thof4th.GameStates
{
   public abstract class GameState : IGameState
    {
        protected GraphicsDevice graphicsDevice;
        protected GraphicsDeviceManager graphics;
        public NEIO neio = new NEIO();
        protected Rectangle mainFrame;

        public GameState(GraphicsDevice graphicsDevice, GraphicsDeviceManager graphics)
        {
            this.graphicsDevice = graphicsDevice;
            this.graphics = graphics;
            mainFrame = new Rectangle(0, 0, graphicsDevice.Viewport.Width, graphicsDevice.Viewport.Height);
        }

        public Rectangle MainFrame { get { return mainFrame; } }

        public abstract void Initialize();
        public abstract void LoadContent(ContentManager content);
        public abstract void UnloadContent();
        public abstract void Update(GameTime gameTime);
        public abstract void Draw(SpriteBatch spriteBatch);
        public void RefreshViewport() {
            if (graphicsDevice == null) return;
            Rectangle frame = new Rectangle(0, 0, graphicsDevice.Viewport.Width, graphicsDevice.Viewport.Height);
            if (frame.Width == mainFrame.Width && frame.Height == mainFrame.Height
                && frame.X == mainFrame.X && frame.Y == mainFrame.Y) return;
            mainFrame = frame;
            OnViewportChanged(mainFrame);
        }
        protected virtual void OnViewportChanged(Rectangle frame) { }
        public virtual void Dispose() { }
    }
}
