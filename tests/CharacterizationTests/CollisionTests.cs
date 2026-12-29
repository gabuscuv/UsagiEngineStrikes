using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using _4thof4th.BulletStructure;
using _4thof4th.CharacterStructure;
using _4thof4th.Utils;

namespace CharacterizationTests
{
    internal sealed class TestCharacter : character
    {
        public TestCharacter(Vector2 position, int width, int height, Color[] data)
            : base(position, new Rectangle(0, 0, 1280, 720))
        {
            sprite = new Texture2D(null, width, height, false, SurfaceFormat.Color);
            sprite.SetData(data);
            TextureData = data;
        }

        public override void Update(GameTime gameTime, bool debug)
        {
        }

        public void SetScaling(float value)
        {
            scaling = value;
        }

        public void SetEffects(SpriteEffects value)
        {
            effects = value;
        }
    }

    internal sealed class TestBullet : BulletGeneric
    {
        public TestBullet(Vector2 position, int width, int height, Color[] data)
            : base(CreateTexture(width, height, data), new Vector2(999f, 999f))
        {
            pos = position;
        }

        public static Texture2D CreateTexture(int width, int height, Color[] data)
        {
            Texture2D texture = new Texture2D(null, width, height, false, SurfaceFormat.Color);
            texture.SetData(data);
            return texture;
        }
    }

    internal static class CollisionTests
    {
        public static void Register(List<KeyValuePair<string, Action>> tests)
        {
            tests.AddTest("Collision_IntersectPixels_requires_both_opaque_at_same_pixel", IntersectPixelsRequiresBothOpaqueAtSamePixel);
            tests.AddTest("Collision_IntersectPixels_handles_touching_edges_and_negative_coordinates", IntersectPixelsHandlesTouchingEdgesAndNegativeCoordinates);
            tests.AddTest("Collision_IntersectPixels_returns_false_for_zero_or_empty_overlap", IntersectPixelsReturnsFalseForZeroOrEmptyOverlap);
            tests.AddTest("Collision_Isoutofscreen_uses_strict_size_offsets_and_ignores_frame_origin", IsoutofscreenUsesStrictSizeOffsetsAndIgnoresFrameOrigin);
            tests.AddTest("Collision_charactervsbullets_legacy_mode_preserves_truncation_full_bounds_and_alpha", CharactervsbulletsLegacyModePreservesOldBehavior);
            tests.AddTest("Collision_charactervsbullets_default_circle_uses_scaled_bounds", CharactervsbulletsDefaultCircleUsesScaledBounds);
            tests.AddTest("Collision_BulletGeneric_and_PlayerBullet_initialize_positions", BulletGenericAndPlayerBulletInitializePositions);
        }

        private static Color[] TransparentPixels(int width, int height)
        {
            Color[] data = new Color[width * height];
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = new Color(0, 0, 0, 0);
            }
            return data;
        }

        private static void SetPixel(Color[] data, int width, int x, int y, byte alpha)
        {
            data[x + y * width] = new Color(255, 255, 255, alpha);
        }

        private static void AssertPosition(float expectedX, float expectedY, Vector2 actual)
        {
            Assert.Equal(expectedX, actual.X);
            Assert.Equal(expectedY, actual.Y);
        }

        private static void IntersectPixelsRequiresBothOpaqueAtSamePixel()
        {
            Color[] a = TransparentPixels(2, 2);
            Color[] b = TransparentPixels(2, 2);
            Rectangle rectA = new Rectangle(0, 0, 2, 2);
            Rectangle rectB = new Rectangle(0, 0, 2, 2);

            SetPixel(a, 2, 1, 1, 255);
            SetPixel(b, 2, 0, 1, 255);
            Assert.False(utils.IntersectPixels(rectA, a, rectB, b));

            SetPixel(b, 2, 1, 1, 255);
            Assert.True(utils.IntersectPixels(rectA, a, rectB, b));

            SetPixel(a, 2, 1, 1, 0);
            Assert.False(utils.IntersectPixels(rectA, a, rectB, b));

            SetPixel(a, 2, 1, 1, 1);
            SetPixel(b, 2, 1, 1, 1);
            Assert.True(utils.IntersectPixels(rectA, a, rectB, b), "Any non-zero alpha is opaque to the algorithm.");
        }

        private static void IntersectPixelsHandlesTouchingEdgesAndNegativeCoordinates()
        {
            Color[] a = TransparentPixels(2, 2);
            SetPixel(a, 2, 1, 1, 255);
            Rectangle rectA = new Rectangle(0, 0, 2, 2);

            Color[] touching = TransparentPixels(2, 2);
            SetPixel(touching, 2, 0, 0, 255);
            Assert.False(utils.IntersectPixels(rectA, a, new Rectangle(2, 0, 2, 2), touching));

            Color[] overlapping = TransparentPixels(2, 2);
            SetPixel(overlapping, 2, 0, 0, 255);
            Assert.True(utils.IntersectPixels(rectA, a, new Rectangle(1, 1, 2, 2), overlapping));

            Color[] negA = TransparentPixels(2, 2);
            SetPixel(negA, 2, 1, 1, 255);
            Color[] negB = TransparentPixels(2, 2);
            SetPixel(negB, 2, 0, 0, 255);
            Assert.True(utils.IntersectPixels(
                new Rectangle(-2, -2, 2, 2), negA,
                new Rectangle(-1, -1, 2, 2), negB));
        }

        private static void IntersectPixelsReturnsFalseForZeroOrEmptyOverlap()
        {
            Color[] empty = new Color[0];
            Assert.False(utils.IntersectPixels(
                new Rectangle(0, 0, 0, 2), empty,
                new Rectangle(0, 0, 2, 2), TransparentPixels(2, 2)));
            Assert.False(utils.IntersectPixels(
                new Rectangle(0, 0, 2, 2), TransparentPixels(2, 2),
                new Rectangle(0, 0, 2, 0), new Color[0]));
            Assert.False(utils.IntersectPixels(
                new Rectangle(0, 0, 2, 2), TransparentPixels(2, 2),
                new Rectangle(5, 5, 2, 2), TransparentPixels(2, 2)));
        }

        private static void IsoutofscreenUsesStrictSizeOffsetsAndIgnoresFrameOrigin()
        {
            // X/Y of the frame are ignored; only Width/Height take part.
            Rectangle frame = new Rectangle(10, 20, 100, 50);

            Assert.False(utils.Isoutofscreen(new Vector2(150f, 0f), frame));
            Assert.True(utils.Isoutofscreen(new Vector2(151f, 0f), frame));
            Assert.False(utils.Isoutofscreen(new Vector2(-400f, 0f), frame));
            Assert.True(utils.Isoutofscreen(new Vector2(-401f, 0f), frame));

            Assert.False(utils.Isoutofscreen(new Vector2(0f, 100f), frame));
            Assert.True(utils.Isoutofscreen(new Vector2(0f, 101f), frame));
            Assert.False(utils.Isoutofscreen(new Vector2(0f, -400f), frame));
            Assert.True(utils.Isoutofscreen(new Vector2(0f, -401f), frame));

            Assert.False(utils.Isoutofscreen(new Vector2(100f, 50f), frame));
        }

        private static void CharactervsbulletsLegacyModePreservesOldBehavior()
        {
            CollisionSettings.Mode = CollisionMode.LegacyPerPixel;
            Color[] charPixels = TransparentPixels(2, 2);
            SetPixel(charPixels, 2, 1, 1, 255);
            TestCharacter actor = new TestCharacter(new Vector2(10.9f, 20.9f), 2, 2, charPixels);

            Color[] bulletPixels = TransparentPixels(2, 2);
            SetPixel(bulletPixels, 2, 0, 0, 255);
            TestBullet bullet = new TestBullet(new Vector2(11.2f, 21.2f), 2, 2, bulletPixels);
            Assert.True(utils.charactervsbullets(actor, bullet));

            Color[] bulletOtherPixel = TransparentPixels(2, 2);
            SetPixel(bulletOtherPixel, 2, 1, 1, 255);
            TestBullet other = new TestBullet(new Vector2(11.2f, 21.2f), 2, 2, bulletOtherPixel);
            Assert.False(utils.charactervsbullets(actor, other));

            // Legacy mode still truncates positions and ignores scale/flip.
            Color[] scaledPixels = TransparentPixels(10, 10);
            SetPixel(scaledPixels, 10, 9, 9, 255);
            TestCharacter scaled = new TestCharacter(new Vector2(0f, 0f), 10, 10, scaledPixels);
            scaled.SetScaling(0.15f);
            scaled.SetEffects(SpriteEffects.FlipHorizontally);
            Color[] bulletRawPixels = TransparentPixels(10, 10);
            SetPixel(bulletRawPixels, 10, 0, 0, 255);
            Assert.True(utils.charactervsbullets(
                scaled, new TestBullet(new Vector2(9f, 9f), 10, 10, bulletRawPixels)));
            Assert.False(utils.charactervsbullets(
                scaled, new TestBullet(new Vector2(0f, 0f), 10, 10, bulletRawPixels)));

            // Explicit (int) casts truncate negative fractions toward zero.
            Color[] negPixels = TransparentPixels(2, 2);
            SetPixel(negPixels, 2, 0, 0, 255);
            TestCharacter negativeActor = new TestCharacter(new Vector2(-0.9f, -0.9f), 2, 2, negPixels);
            TestBullet negativeBullet = new TestBullet(new Vector2(-0.9f, -0.9f), 2, 2, negPixels);
            AssertPosition(-0.9f, -0.9f, negativeActor.getPos());
            Assert.True(utils.charactervsbullets(negativeActor, negativeBullet));
            CollisionSettings.Mode = CollisionMode.Circle;
        }

        private static void CharactervsbulletsDefaultCircleUsesScaledBounds()
        {
            // Transparent sprites still collide as circles under the default policy.
            Color[] transparent = TransparentPixels(10, 10);
            TestCharacter transparentChar = new TestCharacter(new Vector2(0f, 0f), 10, 10, transparent);
            TestBullet transparentBullet = new TestBullet(new Vector2(0f, 0f), 10, 10, transparent);
            Assert.True(utils.charactervsbullets(transparentChar, transparentBullet));

            Color[] opaque = new Color[100 * 100];
            for (int i = 0; i < opaque.Length; i++) opaque[i] = new Color(255, 255, 255, 255);
            TestCharacter scaled = new TestCharacter(new Vector2(0f, 0f), 100, 100, opaque);
            scaled.SetScaling(0.15f);
            scaled.SetEffects(SpriteEffects.FlipHorizontally);
            Color[] bulletOpaque = new Color[10 * 10];
            for (int i = 0; i < bulletOpaque.Length; i++) bulletOpaque[i] = new Color(255, 255, 255, 255);

            // Rendered bounds are 15x15 centered at (7.5,7.5), radius 7.5.
            Assert.True(utils.charactervsbullets(
                scaled, new TestBullet(new Vector2(10f, 10f), 10, 10, bulletOpaque)));
            Assert.False(utils.charactervsbullets(
                scaled, new TestBullet(new Vector2(30f, 0f), 10, 10, bulletOpaque)));
        }

        private static void BulletGenericAndPlayerBulletInitializePositions()
        {
            Texture2D texture = TestBullet.CreateTexture(2, 2, TransparentPixels(2, 2));

            BulletGeneric generic = new BulletGeneric(texture, new Vector2(123f, 45f));
            AssertPosition(123f, 45f, generic.getpos());

            PlayerBullet playerBullet = new PlayerBullet(texture, new Vector2(123f, 45f));
            AssertPosition(123f, 45f, playerBullet.getpos());
            playerBullet.Update(new GameTime(TimeSpan.FromSeconds(0.1)));
            float expectedY = 45f - PlayerBullet.Speed * 0.1f;
            Assert.True(Math.Abs(expectedY - playerBullet.getpos().Y) < 0.001f,
                "PlayerBullet time-based movement");
            AssertPosition(123f, playerBullet.getpos().Y, playerBullet.getpos());
        }
    }
}
