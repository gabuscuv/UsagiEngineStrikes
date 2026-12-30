using System;
using _4thof4th.Utils;

namespace _4thof4th.Simulation
{
    public struct PlayerInputSnapshot
    {
        public bool Left;
        public bool Right;
        public bool JumpDown;
        public bool FireDown;
    }

    /// <summary>
    /// Pure, MonoGame-free player movement/jump/firing state machine.
    /// Hosts translate input devices into a snapshot and consume the fire
    /// request; timing uses elapsed seconds so behavior is frame-rate independent.
    /// </summary>
    public sealed class PlayerSimulation
    {
        public const float MoveSpeed = 300f;
        public const float JumpSpeed = 900f;
        public const float Gravity = 2000f;
        public const float FireCooldown = 0.2f;

        public float PosX { get; private set; }
        public float PosY { get; private set; }
        public float VerticalVelocity { get; private set; }
        public float FireCooldownRemaining { get; private set; }
        public bool Grounded { get; private set; }
        public bool FacingLeft { get; private set; }
        public float PosBase { get; private set; }
        public int ScreenWidth { get; private set; }

        private bool previousJumpDown;
        private bool previousFireDown;

        public PlayerSimulation(float x, float y, int screenWidth, float posBase)
        {
            PosX = x;
            PosY = y;
            ScreenWidth = screenWidth;
            PosBase = posBase;
            Grounded = y >= posBase;
            VerticalVelocity = 0f;
            FireCooldownRemaining = 0f;
            FacingLeft = false;
            previousJumpDown = false;
            previousFireDown = false;
        }

        /// <summary>
        /// Advances the simulation and returns true on the frame a new bullet
        /// should be spawned. activeBulletCount enforces the four-bullet cap.
        /// </summary>
        public bool Update(float elapsedSeconds, PlayerInputSnapshot input, int activeBulletCount)
        {
            float dt = elapsedSeconds;
            if (float.IsNaN(dt) || dt < 0f) dt = 0f;

            bool jumpPressed = input.JumpDown && !previousJumpDown;
            bool firePressed = input.FireDown && !previousFireDown;
            previousJumpDown = input.JumpDown;
            previousFireDown = input.FireDown;

            float direction = 0f;
            if (input.Right)
            {
                direction = 1f;
                FacingLeft = false;
            }
            else if (input.Left)
            {
                direction = -1f;
                FacingLeft = true;
            }

            if (direction != 0f)
            {
                PosX += direction * MoveSpeed * dt;
            }
            if (PosX > (ScreenWidth - 50)) PosX = -200;
            else if (PosX < -200) PosX = ScreenWidth - 50;

            if (jumpPressed && Grounded)
            {
                VerticalVelocity = -JumpSpeed;
                Grounded = false;
            }
            if (!Grounded)
            {
                PosY = PosY + VerticalVelocity * dt + 0.5f * Gravity * dt * dt;
                VerticalVelocity += Gravity * dt;
                if (PosY >= PosBase)
                {
                    PosY = PosBase;
                    VerticalVelocity = 0f;
                    Grounded = true;
                }
            }

            if (FireCooldownRemaining > 0f)
            {
                FireCooldownRemaining -= dt;
                if (FireCooldownRemaining < 0f) FireCooldownRemaining = 0f;
            }

            if (firePressed && FireCooldownRemaining <= 0f && activeBulletCount < 4)
            {
                FireCooldownRemaining = FireCooldown;
                return true;
            }
            return false;
        }

        public void UpdateViewport(int screenWidth, float posBase)
        {
            ScreenWidth = screenWidth;
            PosBase = posBase;
            if (Grounded)
            {
                PosY = PosBase;
            }
            else if (PosY > PosBase)
            {
                PosY = PosBase;
                VerticalVelocity = 0f;
                Grounded = true;
            }
        }

        /// <summary>
        /// Moves the player to an explicit debug-override position. Positions
        /// below the floor are clamped onto it; positions above the floor are
        /// treated as airborne so normal gravity resumes on the next update.
        /// </summary>
        public void SetPosition(float x, float y, float posBase)
        {
            PosBase = posBase;
            PosX = x;
            PosY = y > posBase ? posBase : y;
            VerticalVelocity = 0f;
            Grounded = PosY >= PosBase;
        }
    }
}
