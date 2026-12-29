using System;
using Microsoft.Xna.Framework;

namespace _4thof4th.Utils
{
    public enum CollisionMode
    {
        Circle,
        LegacyPerPixel
    }

    public static class CollisionSettings
    {
        public static CollisionMode Mode { get; set; }

        static CollisionSettings()
        {
            Mode = CollisionMode.Circle;
        }
    }

    public struct FloatRectangle
    {
        public float X;
        public float Y;
        public float Width;
        public float Height;

        public FloatRectangle(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public float Left { get { return X; } }
        public float Top { get { return Y; } }
        public float Right { get { return X + Width; } }
        public float Bottom { get { return Y + Height; } }
        public float CenterX { get { return X + Width * 0.5f; } }
        public float CenterY { get { return Y + Height * 0.5f; } }
    }

    public struct CollisionCircle
    {
        public Vector2 Center;
        public float Radius;

        public CollisionCircle(Vector2 center, float radius)
        {
            Center = center;
            Radius = radius;
        }
    }

    /// <summary>
    /// Shared render/collision geometry helpers. Default gameplay collision uses
    /// circles derived from the same scaled render bounds as drawing; the legacy
    /// demo toggle keeps the original per-pixel/raw-bounds behaviour.
    /// </summary>
    public static class CollisionGeometry
    {
        public static FloatRectangle GetRenderBounds(Vector2 position, int textureWidth, int textureHeight, float scale)
        {
            if (scale < 0f) scale = 0f;
            return new FloatRectangle(
                position.X,
                position.Y,
                textureWidth * scale,
                textureHeight * scale);
        }

        public static CollisionCircle GetCircle(Vector2 position, int textureWidth, int textureHeight, float scale)
        {
            FloatRectangle bounds = GetRenderBounds(position, textureWidth, textureHeight, scale);
            float radius = Math.Min(bounds.Width, bounds.Height) * 0.5f;
            return new CollisionCircle(
                new Vector2(bounds.CenterX, bounds.CenterY),
                radius);
        }

        public static bool CirclesIntersect(CollisionCircle a, CollisionCircle b)
        {
            float dx = a.Center.X - b.Center.X;
            float dy = a.Center.Y - b.Center.Y;
            float radiusSum = a.Radius + b.Radius;
            return dx * dx + dy * dy < radiusSum * radiusSum;
        }
    }
}
