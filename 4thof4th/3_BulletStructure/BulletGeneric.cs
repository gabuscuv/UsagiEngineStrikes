using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using _4thof4th.Utils;
using _4thof4th.Simulation;

namespace _4thof4th.BulletStructure
{
    class BulletGeneric
    {
        internal const float OrbitDuration = OrbitingProjectileSimulation.OrbitDuration;
        internal const float OrbitRadius = OrbitingProjectileSimulation.OrbitRadius;
        internal const float OrbitCenterOffset = OrbitingProjectileSimulation.OrbitCenterOffset;
        internal const float OrbitAngularSpeedDegrees = OrbitingProjectileSimulation.OrbitAngularSpeedDegrees;
        internal const float FiredSpeed = OrbitingProjectileSimulation.FiredSpeed;

        private Texture2D sprite;
        protected Vector2 pos;
        private Color[] TextureData;
        private OrbitingProjectileSimulation simulation;

        public BulletGeneric(Texture2D e, Vector2 f)
        {
            sprite = e;
            pos = f;
            simulation = new OrbitingProjectileSimulation(f.X, f.Y);
            TextureData = new Color[sprite.Width * sprite.Height];
            sprite.GetData(TextureData);
        }

        public void Update(Vector2 player, Vector2 pos_bulletEmisor, GameTime gameTime)
        {
            simulation.SetPosition(pos.X, pos.Y);
            simulation.Update(
                (float)gameTime.ElapsedGameTime.TotalSeconds,
                new FloatPoint(player.X, player.Y),
                new FloatPoint(pos_bulletEmisor.X, pos_bulletEmisor.Y));
            pos = new Vector2(simulation.PosX, simulation.PosY);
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
