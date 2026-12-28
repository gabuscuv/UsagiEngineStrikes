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
            tests.AddTest("Collision_charactervsbullets_truncates_positions_and_uses_full_texture_bounds", CharactervsbulletsTruncatesPositionsAndUsesFullTextureBounds);
            tests.AddTest("Collision_charactervsbullets_ignores_scale_and_flip", CharactervsbulletsIgnoresScaleAndFlip);
            tests.AddTest("Collision_BulletGeneric_ignores_constructor_position_PlayerBullet_keeps_it", BulletGenericIgnoresConstructorPositionPlayerBulletKeepsIt);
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

        private static void CharactervsbulletsTruncatesPositionsAndUsesFullTextureBounds()
        {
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

            // Explicit (int) casts truncate negative fractions toward zero, so
            // both positions become (0,0) for collision rectangle construction.
            Color[] negPixels = TransparentPixels(2, 2);
            SetPixel(negPixels, 2, 0, 0, 255);
            TestCharacter negativeActor = new TestCharacter(new Vector2(-0.9f, -0.9f), 2, 2, negPixels);
            TestBullet negativeBullet = new TestBullet(new Vector2(-0.9f, -0.9f), 2, 2, negPixels);
            AssertPosition(-0.9f, -0.9f, negativeActor.getPos());
            Assert.True(utils.charactervsbullets(negativeActor, negativeBullet));
        }

        private static void CharactervsbulletsIgnoresScaleAndFlip()
        {
            Color[] charPixels = TransparentPixels(10, 10);
            SetPixel(charPixels, 10, 9, 9, 255);
            TestCharacter actor = new TestCharacter(new Vector2(0f, 0f), 10, 10, charPixels);
            actor.SetScaling(0.15f);
            actor.SetEffects(SpriteEffects.FlipHorizontally);

            // Raw (unflipped, unscaled) pixel (9,9) is opaque and collides.
            Color[] bulletAtRaw = TransparentPixels(10, 10);
            SetPixel(bulletAtRaw, 10, 0, 0, 255);
            TestBullet bullet = new TestBullet(new Vector2(9f, 9f), 10, 10, bulletAtRaw);
            Assert.True(utils.charactervsbullets(actor, bullet));

            // A flipped rendering would place the opaque pixel near (0,0),
            // but collision data ignores SpriteEffects.FlipHorizontally.
            TestBullet bulletAtFlipped = new TestBullet(new Vector2(0f, 0f), 10, 10, bulletAtRaw);
            Assert.False(utils.charactervsbullets(actor, bulletAtFlipped));
        }

        private static void BulletGenericIgnoresConstructorPositionPlayerBulletKeepsIt()
        {
            Texture2D texture = TestBullet.CreateTexture(2, 2, TransparentPixels(2, 2));

            BulletGeneric generic = new BulletGeneric(texture, new Vector2(123f, 45f));
            AssertPosition(0f, 0f, generic.getpos());

            PlayerBullet playerBullet = new PlayerBullet(texture, new Vector2(123f, 45f));
            AssertPosition(123f, 45f, playerBullet.getpos());
            playerBullet.Update();
            AssertPosition(123f, 36f, playerBullet.getpos());
        }
    }
}
