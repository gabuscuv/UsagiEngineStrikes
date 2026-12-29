using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using _4thof4th;
using _4thof4th.BulletStructure;
using _4thof4th.CharacterStructure;
using _4thof4th.GameStates;
using _4thof4th.Utils;

namespace CharacterizationTests
{
    internal static class GeometryTests
    {
        public static void Register(List<KeyValuePair<string, Action>> tests)
        {
            tests.AddTest("Geometry_render_bounds_and_circles_track_scale_flip_and_non_square_sprites", RenderBoundsAndCircles);
            tests.AddTest("Geometry_emitter_uses_scaled_draw_and_hitbox_through_base_reference", EmitterUsesScaledDrawAndHitbox);
            tests.AddTest("Geometry_player_draw_through_base_reference_draws_bullets_and_player", PlayerDrawThroughBaseReference);
            tests.AddTest("Geometry_viewport_refresh_updates_mainframe_player_and_offscreen_bounds", ViewportRefreshUpdatesBounds);
        }

        private static void ResetManager()
        {
            FieldInfo instanceField = typeof(GameStateManager).GetField(
                "instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(instanceField, "GameStateManager.instance field");
            instanceField.SetValue(null, null);
        }

        private static T GetPrivateField<T>(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(
                name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy);
            Assert.NotNull(field, "Expected private field " + name);
            return (T)field.GetValue(target);
        }

        private static void SetMode(sceneLoader loader, string mode)
        {
            FieldInfo field = typeof(sceneLoader).GetField("inputmode", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, "Expected inputmode field");
            field.SetValue(loader, Enum.Parse(field.FieldType, mode));
        }

        private static string RepositoryMapPath(string mapName)
        {
            return Path.Combine(RepositoryFixtures.FindRepoRoot(), "4thof4th", "maps", mapName + ".ubm");
        }

        private static Texture2D OpaqueTexture(int width, int height)
        {
            Color[] pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(255, 255, 255, 255);
            return TestBullet.CreateTexture(width, height, pixels);
        }

        private static void AssertNear(float expected, float actual, string context)
        {
            Assert.True(Math.Abs(expected - actual) < 0.001f,
                context + ": expected " + expected + ", actual " + actual);
        }

        private static void RenderBoundsAndCircles()
        {
            FloatRectangle bounds = CollisionGeometry.GetRenderBounds(
                new FloatPoint(10f, 20f), 100, 50, 0.15f);
            AssertNear(10f, bounds.X, "bounds X");
            AssertNear(20f, bounds.Y, "bounds Y");
            AssertNear(15f, bounds.Width, "bounds Width");
            AssertNear(7.5f, bounds.Height, "bounds Height");

            CollisionCircle circle = CollisionGeometry.GetCircle(
                new FloatPoint(10f, 20f), 100, 50, 0.15f);
            AssertNear(17.5f, circle.Center.X, "circle center X");
            AssertNear(23.75f, circle.Center.Y, "circle center Y");
            AssertNear(3.75f, circle.Radius, "circle radius");

            Color[] pixels = new Color[10 * 10];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(255, 255, 255, 255);
            TestCharacter character = new TestCharacter(new Vector2(5f, 6f), 10, 10, pixels);
            character.SetScaling(2f);
            CollisionCircle scaled = character.getHitboxCircle();
            AssertNear(15f, scaled.Center.X, "scaled center X");
            AssertNear(16f, scaled.Center.Y, "scaled center Y");
            AssertNear(10f, scaled.Radius, "scaled radius");
            character.SetEffects(SpriteEffects.FlipHorizontally);
            CollisionCircle flipped = character.getHitboxCircle();
            AssertNear(scaled.Center.X, flipped.Center.X, "flip center X");
            AssertNear(scaled.Center.Y, flipped.Center.Y, "flip center Y");
            AssertNear(scaled.Radius, flipped.Radius, "flip radius");
            FloatRectangle flippedBounds = character.getRenderBounds();
            AssertNear(20f, flippedBounds.Width, "flipped bounds width");
            AssertNear(20f, flippedBounds.Height, "flipped bounds height");
        }

        private static void EmitterUsesScaledDrawAndHitbox()
        {
            ContentManager content = new ContentManager();
            BulletEmisor emitter = new BulletEmisor(
                new Vector2(100f, 50f), content, new Rectangle(0, 0, 1280, 720));
            AssertNear(0.15f, emitter.getScaling(), "emitter scale");
            FloatRectangle bounds = emitter.getRenderBounds();
            AssertNear(4.8f, bounds.Width, "emitter rendered width");
            AssertNear(4.8f, bounds.Height, "emitter rendered height");
            CollisionCircle circle = emitter.getHitboxCircle();
            AssertNear(102.4f, circle.Center.X, "emitter circle center X");
            AssertNear(52.4f, circle.Center.Y, "emitter circle center Y");
            AssertNear(2.4f, circle.Radius, "emitter circle radius");

            SpriteBatch spriteBatch = new SpriteBatch();
            character baseReference = emitter;
            baseReference.Draw(spriteBatch);
            Assert.Equal(1, spriteBatch.DrawCallCount);
            AssertNear(0.15f, spriteBatch.LastScale, "drawn emitter scale");
            AssertNear(100f, spriteBatch.LastPosition.X, "drawn emitter X");
            AssertNear(50f, spriteBatch.LastPosition.Y, "drawn emitter Y");
        }

        private static void PlayerDrawThroughBaseReference()
        {
            ContentManager content = new ContentManager();
            Texture2D bulletTexture = OpaqueTexture(8, 8);
            Player player = new Player(
                "Sprites/characters/player", bulletTexture, content, new Rectangle(0, 0, 1280, 720));
            player.bullets.Add(new PlayerBullet(bulletTexture, new Vector2(20f, 30f)));

            SpriteBatch spriteBatch = new SpriteBatch();
            character baseReference = player;
            baseReference.Draw(spriteBatch);
            Assert.Equal(2, spriteBatch.DrawCallCount);
            AssertNear(player.getPos().X, spriteBatch.LastPosition.X, "player drawn X");
            AssertNear(player.getPos().Y, spriteBatch.LastPosition.Y, "player drawn Y");
        }

        private static void ViewportRefreshUpdatesBounds()
        {
            TestEnvironment.Reset();
            ResetManager();
            ContentManager content = new ContentManager();
            GraphicsDevice device = new GraphicsDevice();
            device.Viewport.Width = 1280;
            device.Viewport.Height = 720;
            sceneLoader loader = new sceneLoader(
                RepositoryMapPath("scenetest2"), false, device, new GraphicsDeviceManager());
            GameStateManager.Instance.SetContent(content);
            GameStateManager.Instance.AddScreen(loader);
            Assert.Equal(1280, loader.MainFrame.Width);
            Assert.Equal(720, loader.MainFrame.Height);

            Player player = GetPrivateField<Player>(loader, "player");
            AssertNear(465f, GetPrivateField<float>(player, "posbase"), "initial player base");

            SetMode(loader, "Battle");
            List<BulletEmisor> emitters = GetPrivateField<List<BulletEmisor>>(loader, "bulletList");
            emitters.Clear();
            player.bullets.Add(new PlayerBullet(OpaqueTexture(8, 8), new Vector2(1600f, 100f)));

            device.Viewport.Width = 1920;
            device.Viewport.Height = 1080;
            GameStateManager.Instance.Update(new GameTime(TimeSpan.FromSeconds(0.02)));
            Assert.Equal(1920, loader.MainFrame.Width);
            Assert.Equal(1080, loader.MainFrame.Height);
            AssertNear(825f, GetPrivateField<float>(player, "posbase"), "updated player base");
            Assert.Equal(1, player.bullets.Count, "bullet inside new 1920 frame survives");

            device.Viewport.Width = 1280;
            device.Viewport.Height = 720;
            GameStateManager.Instance.Update(new GameTime(TimeSpan.FromSeconds(0.02)));
            Assert.Equal(1280, loader.MainFrame.Width);
            Assert.Equal(720, loader.MainFrame.Height);
            Assert.Equal(0, player.bullets.Count, "same bullet is offscreen in old 1280 frame");
        }
    }
}
