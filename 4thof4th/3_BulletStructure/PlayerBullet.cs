using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace _4thof4th.BulletStructure
{
    class PlayerBullet : BulletGeneric
    {
        internal const float Speed = 540f;

        public PlayerBullet(Texture2D e, Vector2 f) : base(e, f)
        {
        }

        public void Update(GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (float.IsNaN(dt) || dt < 0f) dt = 0f;
            pos.Y -= Speed * dt;
        }
    }
}
