using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using _4thof4th.Simulation;

namespace _4thof4th.BulletStructure
{
    class PlayerBullet : BulletGeneric
    {
        internal const float Speed = PlayerBulletSimulation.Speed;
        private PlayerBulletSimulation simulation;

        public PlayerBullet(Texture2D e, Vector2 f) : base(e, f)
        {
            simulation = new PlayerBulletSimulation(f.X, f.Y);
        }

        public void Update(GameTime gameTime)
        {
            simulation.SetPosition(pos.X, pos.Y);
            simulation.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
            pos = new Vector2(simulation.PosX, simulation.PosY);
        }
    }
}
