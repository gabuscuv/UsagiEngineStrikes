using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using _4thof4th.Utils;

namespace _4thof4th.BulletStructure
{
    class BulletGeneric
    {
        internal const float OrbitDuration = 4f;
        internal const float OrbitRadius = 30f;
        internal const float OrbitCenterOffset = 14f;
        internal const float OrbitAngularSpeedDegrees = 120f;
        internal const float FiredSpeed = 480f;

        private Texture2D sprite;
        protected Vector2 pos;
        private Color[] TextureData;
        private float orbitElapsed;
        private float orbitAngleDegrees;
        private bool fired;
        private float fireDirectionX;
        private float fireDirectionY;

        public BulletGeneric(Texture2D e, Vector2 f)
        {
            sprite = e;
            pos = f;
            TextureData = new Color[sprite.Width * sprite.Height];
            sprite.GetData(TextureData);
        }

        public void Update(Vector2 player, Vector2 pos_bulletEmisor, GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (float.IsNaN(dt) || dt < 0f) dt = 0f;

            if (fired)
            {
                MoveFired(dt);
                return;
            }

            float timeToFire = OrbitDuration - orbitElapsed;
            if (timeToFire < 0f) timeToFire = 0f;
            float orbitTime = Math.Min(dt, timeToFire);

            if (orbitTime > 0f)
            {
                orbitElapsed += orbitTime;
                orbitAngleDegrees = NormalizeDegrees(
                    orbitAngleDegrees + OrbitAngularSpeedDegrees * orbitTime);
                float radians = MathHelper.ToRadians(orbitAngleDegrees);
                pos.X = (pos_bulletEmisor.X + OrbitCenterOffset)
                    + (float)Math.Cos(radians) * OrbitRadius;
                pos.Y = (pos_bulletEmisor.Y + OrbitCenterOffset)
                    + (float)Math.Sin(radians) * OrbitRadius;
            }

            float remaining = dt - orbitTime;
            if (remaining > 0f || (orbitElapsed >= OrbitDuration && dt > 0f))
            {
                fired = true;
                fireDirectionX = player.X > pos.X ? 1f : -1f;
                fireDirectionY = player.Y > pos.Y ? 1f : -1f;
                if (remaining > 0f)
                {
                    MoveFired(remaining);
                }
            }
        }

        private void MoveFired(float dt)
        {
            pos.X += fireDirectionX * FiredSpeed * dt;
            pos.Y += fireDirectionY * FiredSpeed * dt;
        }

        private static float NormalizeDegrees(float degrees)
        {
            degrees = degrees % 360f;
            if (degrees < 0f) degrees += 360f;
            return degrees;
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            spriteBatch.Draw(sprite, pos, sprite.Bounds, Color.AliceBlue, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0f);
        }

        public Vector2 getpos() { return pos; }

        public Texture2D getBoxZone() { return sprite; }
        public Color[] getTextureData() { return TextureData; }
        public CollisionCircle getHitboxCircle()
        {
            return CollisionGeometry.GetCircle(new FloatPoint(pos.X, pos.Y), sprite.Width, sprite.Height, 1f);
        }
    }
}
