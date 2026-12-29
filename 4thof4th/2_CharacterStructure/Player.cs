using System;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using System.Collections.Generic;
using _4thof4th.Utils;

namespace _4thof4th.CharacterStructure
{
    class Player : character
    {
        internal const float MoveSpeed = 300f;
        internal const float JumpSpeed = 900f;
        internal const float Gravity = 2000f;
        internal const float FireCooldown = 0.2f;

        public int life = 4;
        public List<BulletStructure.PlayerBullet> bullets;
        private Texture2D bullet;
        private int screen_width;
        private bool grounded;
        private float verticalVelocity;
        private float fireCooldownRemaining;
        private bool previousJumpDown;
        private bool previousFireDown;

        public Player(String spritefilename, Texture2D f, ContentManager s, Rectangle g) : base(spritefilename, s, g)
        {
            InitializePlayer(f, g, pos.Y >= posbase);
        }

        public Player(String spritefilename, Texture2D f, Vector2 pos_custom, ContentManager s, Rectangle g) : base(spritefilename, pos_custom, s, g)
        {
            InitializePlayer(f, g, pos.Y >= posbase);
        }

        private void InitializePlayer(Texture2D f, Rectangle frame, bool startsGrounded)
        {
            screen_width = frame.Width;
            bullet = f;
            bullets = new List<BulletStructure.PlayerBullet>();
            grounded = startsGrounded;
            verticalVelocity = 0f;
            fireCooldownRemaining = 0f;
            previousJumpDown = false;
            previousFireDown = false;
        }

        public override void Update(GameTime gameTime, bool debug)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (float.IsNaN(dt) || dt < 0f) dt = 0f;

            KeyboardState keyboard = Keyboard.GetState();
            GamePadState gamepad = GamePad.GetState(PlayerIndex.One);
            bool jumpDown = keyboard.IsKeyDown(Keys.Z) || gamepad.Buttons.A == ButtonState.Pressed;
            bool fireDown = keyboard.IsKeyDown(Keys.X);
            bool jumpPressed = InputEdges.JustPressed(previousJumpDown, jumpDown);
            bool firePressed = InputEdges.JustPressed(previousFireDown, fireDown);
            previousJumpDown = jumpDown;
            previousFireDown = fireDown;

            UpdateHorizontal(keyboard, gamepad, dt);
            UpdateVertical(jumpPressed, dt);
            UpdateFiring(firePressed, dt);

            for (int i = 0; i < bullets.Count; i++)
            {
                bullets[i].Update(gameTime);
            }
        }

        private void UpdateHorizontal(KeyboardState keyboard, GamePadState gamepad, float dt)
        {
            float direction = 0f;
            if (gamepad.ThumbSticks.Left.X > 0 || keyboard.IsKeyDown(Keys.Right))
            {
                direction = 1f;
                effects = SpriteEffects.None;
            }
            else if (gamepad.ThumbSticks.Left.X < 0 || keyboard.IsKeyDown(Keys.Left))
            {
                direction = -1f;
                effects = SpriteEffects.FlipHorizontally;
            }

            if (direction != 0f)
            {
                pos.X += direction * MoveSpeed * dt;
            }

            if (pos.X > (screen_width - 50)) pos.X = -200;
            else if (pos.X < -200) pos.X = screen_width - 50;
        }

        private void UpdateVertical(bool jumpPressed, float dt)
        {
            if (jumpPressed && grounded)
            {
                verticalVelocity = -JumpSpeed;
                grounded = false;
            }

            if (!grounded)
            {
                pos.Y = pos.Y + verticalVelocity * dt + 0.5f * Gravity * dt * dt;
                verticalVelocity += Gravity * dt;
                if (pos.Y >= posbase)
                {
                    pos.Y = posbase;
                    verticalVelocity = 0f;
                    grounded = true;
                }
            }
        }

        private void UpdateFiring(bool firePressed, float dt)
        {
            if (fireCooldownRemaining > 0f)
            {
                fireCooldownRemaining -= dt;
                if (fireCooldownRemaining < 0f) fireCooldownRemaining = 0f;
            }

            if (firePressed && fireCooldownRemaining <= 0f && bullets.Count < 4)
            {
                bullets.Add(new BulletStructure.PlayerBullet(bullet, pos));
                fireCooldownRemaining = FireCooldown;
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
            screen_width = frame.Width;
            posbase = frame.Bottom - 255;
            if (grounded)
            {
                pos.Y = posbase;
            }
            else if (pos.Y > posbase)
            {
                pos.Y = posbase;
                verticalVelocity = 0f;
                grounded = true;
            }
        }
    }
}
