using System;
using _4thof4th.Utils;

namespace _4thof4th.Simulation
{
    /// <summary>
    /// Pure time-based orbiting/firing enemy projectile motion.
    /// </summary>
    public sealed class OrbitingProjectileSimulation
    {
        public const float OrbitDuration = 4f;
        public const float OrbitRadius = 30f;
        public const float OrbitCenterOffset = 14f;
        public const float OrbitAngularSpeedDegrees = 120f;
        public const float FiredSpeed = 480f;

        public float PosX { get; private set; }
        public float PosY { get; private set; }

        private float orbitElapsed;
        private float orbitAngleDegrees;
        private bool fired;
        private float fireDirectionX;
        private float fireDirectionY;

        public OrbitingProjectileSimulation(float x, float y)
        {
            PosX = x;
            PosY = y;
        }

        public void SetPosition(float x, float y)
        {
            PosX = x;
            PosY = y;
        }

        public void Update(float elapsedSeconds, FloatPoint player, FloatPoint emitter)
        {
            float dt = elapsedSeconds;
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
                float radians = orbitAngleDegrees * (float)(Math.PI / 180.0);
                PosX = (emitter.X + OrbitCenterOffset)
                    + (float)Math.Cos(radians) * OrbitRadius;
                PosY = (emitter.Y + OrbitCenterOffset)
                    + (float)Math.Sin(radians) * OrbitRadius;
            }

            float remaining = dt - orbitTime;
            if (remaining > 0f || (orbitElapsed >= OrbitDuration && dt > 0f))
            {
                fired = true;
                fireDirectionX = player.X > PosX ? 1f : -1f;
                fireDirectionY = player.Y > PosY ? 1f : -1f;
                if (remaining > 0f)
                {
                    MoveFired(remaining);
                }
            }
        }

        private void MoveFired(float dt)
        {
            PosX += fireDirectionX * FiredSpeed * dt;
            PosY += fireDirectionY * FiredSpeed * dt;
        }

        private static float NormalizeDegrees(float degrees)
        {
            degrees = degrees % 360f;
            if (degrees < 0f) degrees += 360f;
            return degrees;
        }
    }

    public sealed class PlayerBulletSimulation
    {
        public const float Speed = 540f;

        public float PosX { get; private set; }
        public float PosY { get; private set; }

        public PlayerBulletSimulation(float x, float y)
        {
            PosX = x;
            PosY = y;
        }

        public void SetPosition(float x, float y)
        {
            PosX = x;
            PosY = y;
        }

        public void Update(float elapsedSeconds)
        {
            float dt = elapsedSeconds;
            if (float.IsNaN(dt) || dt < 0f) dt = 0f;
            PosY -= Speed * dt;
        }
    }
}
