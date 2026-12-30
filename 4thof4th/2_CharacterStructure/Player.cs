using System;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using System.Collections.Generic;
using _4thof4th.Utils;
using _4thof4th.Simulation;

namespace _4thof4th.CharacterStructure
{
    class Player : character
    {
        internal const float MoveSpeed = PlayerSimulation.MoveSpeed;
        internal const float JumpSpeed = PlayerSimulation.JumpSpeed;
        internal const float Gravity = PlayerSimulation.Gravity;
        internal const float FireCooldown = PlayerSimulation.FireCooldown;

        public int life = 4;
        public List<BulletStructure.PlayerBullet> bullets;
        private Texture2D bullet;
        private PlayerSimulation simulation;

        public Player(String spritefilename, Texture2D f, ContentManager s, Rectangle g) : base(spritefilename, s, g)
        {
            InitializePlayer(f, g);
        }

        public Player(String spritefilename, Texture2D f, Vector2 pos_custom, ContentManager s, Rectangle g) : base(spritefilename, pos_custom, s, g)
        {
            InitializePlayer(f, g);
        }

        private void InitializePlayer(Texture2D f, Rectangle frame)
        {
            bullet = f;
            bullets = new List<BulletStructure.PlayerBullet>();
            simulation = new PlayerSimulation(pos.X, pos.Y, frame.Width, posbase);
        }

        public override void Update(GameTime gameTime, bool debug)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (float.IsNaN(dt) || dt < 0f) dt = 0f;

            KeyboardState keyboard = Keyboard.GetState();
            GamePadState gamepad = GamePad.GetState(PlayerIndex.One);
            PlayerInputSnapshot input = new PlayerInputSnapshot
            {
                Right = gamepad.ThumbSticks.Left.X > 0 || keyboard.IsKeyDown(Keys.Right),
                Left = gamepad.ThumbSticks.Left.X < 0 || keyboard.IsKeyDown(Keys.Left),
                JumpDown = keyboard.IsKeyDown(Keys.Z) || gamepad.Buttons.A == ButtonState.Pressed,
                FireDown = keyboard.IsKeyDown(Keys.X)
            };

            bool fireRequested = simulation.Update(dt, input, bullets.Count);
            pos = new Vector2(simulation.PosX, simulation.PosY);
            effects = simulation.FacingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            if (fireRequested)
            {
                bullets.Add(new BulletStructure.PlayerBullet(bullet, pos));
            }

            for (int i = 0; i < bullets.Count; i++)
            {
                bullets[i].Update(gameTime);
            }
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            for (int i = 0; i < bullets.Count; i++)
            {
                bullets[i].Draw(spriteBatch);
            }
            base.Draw(spriteBatch);
        }

        public void UpdateViewport(Rectangle frame)
        {
            posbase = frame.Bottom - 255;
            simulation.UpdateViewport(frame.Width, posbase);
            pos = new Vector2(simulation.PosX, simulation.PosY);
        }

        internal void SetPosition(Vector2 newPosition)
        {
            simulation.SetPosition(newPosition.X, newPosition.Y, posbase);
            pos = new Vector2(simulation.PosX, simulation.PosY);
        }
    }
}
