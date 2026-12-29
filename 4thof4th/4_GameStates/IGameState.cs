using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace _4thof4th.GameStates
{
    interface IGameState : System.IDisposable
    {
        void Initialize();

        void LoadContent(ContentManager content);

        void RefreshViewport();

        void UnloadContent();

        void Update(GameTime gameTime);

        void Draw(SpriteBatch spriteBatch);
    }
}
