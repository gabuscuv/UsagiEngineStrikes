using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using _4thof4th;
using _4thof4th.BulletStructure;
using _4thof4th.CharacterStructure;
using _4thof4th.GameStates;
using _4thof4th.Utils;

namespace CharacterizationTests
{
    internal static class PlayerProjectileTests
    {
        public static void Register(List<KeyValuePair<string, Action>> tests)
        {
            tests.AddTest("Player_both_constructors_initialize_bullets_and_common_state", BothConstructorsInitializeState);
            tests.AddTest("Player_jump_uses_press_edge_and_is_frame_rate_independent", JumpEdgeAndFrameRateIndependence);
            tests.AddTest("Player_fire_uses_press_edge_cooldown_and_caps_at_four", FireEdgeCooldownAndCap);
            tests.AddTest("Player_gameover_threshold_is_zero_life_and_restart_resets", GameOverLifeRule);
            tests.AddTest("InputEdges_fullscreen_chord_fires_once_per_press", FullscreenChordEdge);
            tests.AddTest("Projectile_enemy_orbit_and_fired_motion_are_time_based", EnemyProjectileMotion);
            tests.AddTest("Projectile_player_bullet_motion_is_time_based", PlayerBulletMotion);
        }

        private static GameTime Time(float seconds)
        {
            return new GameTime(TimeSpan.FromSeconds(seconds));
        }

        private static Texture2D OpaqueTexture(int width, int height)
        {
            Color[] data = new Color[width * height];
            for (int i = 0; i < data.Length; i++) data[i] = new Color(255, 255, 255, 255);
            return TestBullet.CreateTexture(width, height, data);
        }

        private static Player CreatePlayer()
        {
            ContentManager content = new ContentManager();
            return new Player(
                "Sprites/characters/player",
                OpaqueTexture(8, 8),
                content,
                new Rectangle(0, 0, 1280, 720));
        }

        private static void AssertNear(float expected, float actual, float tolerance, string context)
        {
            Assert.True(Math.Abs(expected - actual) <= tolerance,
                context + " expected " + expected + " actual " + actual);
        }

        private static void BothConstructorsInitializeState()
        {
            TestEnvironment.Reset();
            ContentManager content = new ContentManager();
            Texture2D bulletTexture = OpaqueTexture(8, 8);
            Player primary = new Player(
                "Sprites/characters/player", bulletTexture, content, new Rectangle(0, 0, 1280, 720));
            Assert.NotNull(primary.bullets);
            Assert.Equal(0, primary.bullets.Count);
            Assert.Equal(4, primary.life);

            Player custom = new Player(
                "Sprites/characters/player", bulletTexture, new Vector2(50f, 300f), content,
                new Rectangle(0, 0, 1280, 720));
            Assert.NotNull(custom.bullets);
            Assert.Equal(0, custom.bullets.Count);
            Assert.Equal(4, custom.life);
            Assert.Equal(50f, custom.getPos().X);
            Assert.Equal(300f, custom.getPos().Y);
            Keyboard.Current = new KeyboardState();
            custom.Update(Time(0.02f), false);
            Assert.NotNull(custom.bullets);
        }

        private static void JumpEdgeAndFrameRateIndependence()
        {
            TestEnvironment.Reset();
            Player player = CreatePlayer();
            float groundY = player.getPos().Y;

            Keyboard.Current = new KeyboardState(Keys.Z);
            player.Update(Time(0.05f), false);
            Assert.True(player.getPos().Y < groundY, "initial Z press jumps");

            // Holding Z does not re-trigger while airborne or after landing.
            for (int i = 0; i < 100; i++) player.Update(Time(0.02f), false);
            AssertNear(groundY, player.getPos().Y, 0.01f, "lands at ground");
            float landedY = player.getPos().Y;
            player.Update(Time(0.05f), false);
            AssertNear(landedY, player.getPos().Y, 0.01f, "held Z does not re-jump");

            Keyboard.Current = new KeyboardState();
            player.Update(Time(0.02f), false);
            Keyboard.Current = new KeyboardState(Keys.Z);
            player.Update(Time(0.05f), false);
            Assert.True(player.getPos().Y < groundY, "new press jumps again");

            Player slow = CreatePlayer();
            Keyboard.Current = new KeyboardState(Keys.Right, Keys.Z);
            for (int i = 0; i < 40; i++) slow.Update(Time(0.01f), false);

            Player fast = CreatePlayer();
            Keyboard.Current = new KeyboardState(Keys.Right, Keys.Z);
            for (int i = 0; i < 4; i++) fast.Update(Time(0.1f), false);

            AssertNear(slow.getPos().X, fast.getPos().X, 0.01f, "horizontal frame-rate independence");
            AssertNear(slow.getPos().Y, fast.getPos().Y, 0.01f, "vertical frame-rate independence");
            Assert.True(slow.getPos().Y < groundY, "still airborne at 0.4s");
            Keyboard.Current = new KeyboardState();
        }

        private static void FireEdgeCooldownAndCap()
        {
            TestEnvironment.Reset();
            Player player = CreatePlayer();

            Keyboard.Current = new KeyboardState(Keys.X);
            player.Update(Time(0.01f), false);
            Assert.Equal(1, player.bullets.Count);

            for (int i = 0; i < 5; i++) player.Update(Time(0.02f), false);
            Assert.Equal(1, player.bullets.Count, "held X does not repeat-fire");

            Keyboard.Current = new KeyboardState();
            player.Update(Time(0.01f), false);
            Keyboard.Current = new KeyboardState(Keys.X);
            player.Update(Time(0.01f), false);
            Assert.Equal(1, player.bullets.Count, "cooldown blocks early re-press");

            Keyboard.Current = new KeyboardState();
            player.Update(Time(0.2f), false);
            Keyboard.Current = new KeyboardState(Keys.X);
            player.Update(Time(0.01f), false);
            Assert.Equal(2, player.bullets.Count);

            for (int shot = 0; shot < 2; shot++)
            {
                Keyboard.Current = new KeyboardState();
                player.Update(Time(0.25f), false);
                Keyboard.Current = new KeyboardState(Keys.X);
                player.Update(Time(0.01f), false);
            }
            Assert.Equal(4, player.bullets.Count);

            Keyboard.Current = new KeyboardState();
            player.Update(Time(0.25f), false);
            Keyboard.Current = new KeyboardState(Keys.X);
            player.Update(Time(0.01f), false);
            Assert.Equal(4, player.bullets.Count, "four bullet cap remains");
            Keyboard.Current = new KeyboardState();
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
                name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, "Expected private field " + name);
            return (T)field.GetValue(target);
        }

        private static void SetMode(sceneLoader loader, string mode)
        {
            FieldInfo field = typeof(sceneLoader).GetField("inputmode", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, "Expected inputmode field");
            field.SetValue(loader, Enum.Parse(field.FieldType, mode));
        }

        private static void GameOverLifeRule()
        {
            TestEnvironment.Reset();
            ResetManager();
            ContentManager content = new ContentManager();
            string mapPath = Path.Combine(RepositoryFixtures.FindRepoRoot(), "4thof4th", "maps", "scenetest2.ubm");
            sceneLoader loader = new sceneLoader(mapPath, false, new GraphicsDevice(), new GraphicsDeviceManager());
            loader.Initialize();
            loader.LoadContent(content);
            SetMode(loader, "Battle");
            List<BulletEmisor> emitters = GetPrivateField<List<BulletEmisor>>(loader, "bulletList");
            emitters.Clear();
            Player player = GetPrivateField<Player>(loader, "player");
            Keyboard.Current = new KeyboardState();

            player.life = 1;
            loader.Update(Time(0.02f));
            Assert.Equal(1, player.life);
            Assert.False(GetPrivateField<object>(loader, "inputmode").ToString() == "GameOver");

            player.life = 0;
            loader.Update(Time(0.02f));
            Assert.Equal("GameOver", GetPrivateField<object>(loader, "inputmode").ToString());

            Keyboard.Current = new KeyboardState(Keys.Z);
            loader.Update(Time(0.02f));
            Assert.Equal(4, player.life);
            Assert.Equal("Battle", GetPrivateField<object>(loader, "inputmode").ToString());

            Keyboard.Current = new KeyboardState();
            player.life = -1;
            loader.Update(Time(0.02f));
            Assert.Equal("GameOver", GetPrivateField<object>(loader, "inputmode").ToString());
        }

        private static void FullscreenChordEdge()
        {
            KeyboardState none = new KeyboardState();
            KeyboardState altEnter = new KeyboardState(Keys.LeftAlt, Keys.Enter);
            KeyboardState altOnly = new KeyboardState(Keys.LeftAlt);

            Assert.True(InputEdges.FullscreenChordJustPressed(none, altEnter));
            Assert.False(InputEdges.FullscreenChordJustPressed(altEnter, altEnter));
            Assert.True(InputEdges.FullscreenChordJustPressed(altOnly, altEnter));
            Assert.False(InputEdges.FullscreenChordJustPressed(altEnter, none));
            Assert.True(InputEdges.JustPressed(false, true));
            Assert.False(InputEdges.JustPressed(true, true));
            Assert.False(InputEdges.JustPressed(false, false));
        }

        private static void AssertOrbitPosition(BulletGeneric bullet, Vector2 emitterPosition, float elapsed, string context)
        {
            float angle = (BulletGeneric.OrbitAngularSpeedDegrees * elapsed) % 360f;
            float radians = MathHelper.ToRadians(angle);
            float expectedX = emitterPosition.X + BulletGeneric.OrbitCenterOffset
                + (float)Math.Cos(radians) * BulletGeneric.OrbitRadius;
            float expectedY = emitterPosition.Y + BulletGeneric.OrbitCenterOffset
                + (float)Math.Sin(radians) * BulletGeneric.OrbitRadius;
            AssertNear(expectedX, bullet.getpos().X, 0.01f, context + " X");
            AssertNear(expectedY, bullet.getpos().Y, 0.01f, context + " Y");
        }

        private static void EnemyProjectileMotion()
        {
            Texture2D texture = OpaqueTexture(8, 8);
            Vector2 emitter = new Vector2(100f, 100f);
            Vector2 player = new Vector2(500f, 500f);

            BulletGeneric generic = new BulletGeneric(texture, new Vector2(12f, 34f));
            AssertNear(12f, generic.getpos().X, 0.001f, "generic constructor X");
            AssertNear(34f, generic.getpos().Y, 0.001f, "generic constructor Y");

            BulletGeneric single = new BulletGeneric(texture, emitter);
            single.Update(player, emitter, Time(0.5f));
            AssertOrbitPosition(single, emitter, 0.5f, "single 0.5s orbit");

            BulletGeneric split = new BulletGeneric(texture, emitter);
            for (int i = 0; i < 5; i++) split.Update(player, emitter, Time(0.1f));
            AssertNear(single.getpos().X, split.getpos().X, 0.01f, "orbit split X");
            AssertNear(single.getpos().Y, split.getpos().Y, 0.01f, "orbit split Y");

            // Continuity across the 360-degree wrap.
            BulletGeneric wrap = new BulletGeneric(texture, emitter);
            wrap.Update(player, emitter, Time(2.9f));
            wrap.Update(player, emitter, Time(0.2f));
            AssertOrbitPosition(wrap, emitter, 3.1f, "orbit wrap");

            BulletGeneric firedSingle = new BulletGeneric(texture, emitter);
            firedSingle.Update(player, emitter, Time(5f));
            BulletGeneric firedSplit = new BulletGeneric(texture, emitter);
            for (int i = 0; i < 10; i++) firedSplit.Update(player, emitter, Time(0.5f));
            AssertNear(firedSingle.getpos().X, firedSplit.getpos().X, 0.05f, "fired split X");
            AssertNear(firedSingle.getpos().Y, firedSplit.getpos().Y, 0.05f, "fired split Y");

            // At 4s the bullet is at orbit angle 120 degrees around (114,114),
            // then fires toward the bottom-right player for 1s at 480 px/s.
            AssertNear(579f, firedSingle.getpos().X, 0.05f, "fired X");
            AssertNear(619.9797f, firedSingle.getpos().Y, 0.05f, "fired Y");
        }

        private static void PlayerBulletMotion()
        {
            Texture2D texture = OpaqueTexture(8, 8);
            PlayerBullet single = new PlayerBullet(texture, new Vector2(10f, 100f));
            single.Update(Time(0.1f));
            AssertNear(10f, single.getpos().X, 0.001f, "player bullet X");
            AssertNear(46f, single.getpos().Y, 0.01f, "player bullet Y");

            PlayerBullet split = new PlayerBullet(texture, new Vector2(10f, 100f));
            split.Update(Time(0.05f));
            split.Update(Time(0.05f));
            AssertNear(single.getpos().Y, split.getpos().Y, 0.01f, "player bullet split time");
        }
    }
}
