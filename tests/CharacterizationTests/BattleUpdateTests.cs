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

namespace CharacterizationTests
{
    internal sealed class BattleTestEmitter : BulletEmisor
    {
        public BattleTestEmitter(Vector2 position, ContentManager content, Rectangle frame)
            : base(position, content, frame)
        {
        }

        public void SetPosition(Vector2 position)
        {
            pos = position;
        }
    }

    internal static class BattleUpdateTests
    {
        public static void Register(List<KeyValuePair<string, Action>> tests)
        {
            tests.AddTest("BattleUpdate_last_bullet_hit_removes_bullet_and_decrements_life", LastBulletHitRemovesBullet);
            tests.AddTest("BattleUpdate_offscreen_bullet_removes_from_owning_emitter", OffscreenBulletRemovesFromOwningEmitter);
            tests.AddTest("BattleUpdate_surviving_emitters_update_even_after_earlier_removal", SurvivingEmittersUpdateAfterRemoval);
            tests.AddTest("BattleUpdate_enemy_bullets_update_exactly_once_per_tick", EnemyBulletsUpdateExactlyOnce);
            tests.AddTest("BattleUpdate_multiple_hit_and_offscreen_bullets_remove_without_skipping", MultipleEnemyBulletRemovals);
            tests.AddTest("BattleUpdate_player_bullets_remove_only_hit_emitters_and_all_offscreen_bullets", PlayerBulletRemovals);
            tests.AddTest("BattleUpdate_stress_preserves_collection_invariants", StressPreservesInvariants);
        }

        private static string RepositoryMapPath(string mapName)
        {
            return Path.Combine(RepositoryFixtures.FindRepoRoot(), "4thof4th", "maps", mapName + ".ubm");
        }

        private static T GetPrivateField<T>(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, "Expected private field " + name);
            return (T)field.GetValue(target);
        }

        private static void SetMode(sceneLoader loader, string mode)
        {
            FieldInfo field = typeof(sceneLoader).GetField("inputmode", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, "Expected inputmode field");
            field.SetValue(loader, Enum.Parse(field.FieldType, mode));
        }

        private static string Mode(sceneLoader loader)
        {
            return GetPrivateField<object>(loader, "inputmode").ToString();
        }

        private static sceneLoader CreateBattleLoader(out ContentManager content)
        {
            TestEnvironment.Reset();
            Keyboard.Current = new KeyboardState();
            content = new ContentManager();
            GraphicsDevice device = new GraphicsDevice();
            sceneLoader loader = new sceneLoader(
                RepositoryMapPath("scenetest2"), false, device, new GraphicsDeviceManager());
            loader.Initialize();
            loader.LoadContent(content);
            SetMode(loader, "Battle");
            return loader;
        }

        private static Color[] OpaquePixels(int width, int height)
        {
            Color[] data = new Color[width * height];
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = new Color(255, 255, 255, 255);
            }
            return data;
        }

        private static void SetBulletPrivateField(BulletGeneric bullet, string name, object value)
        {
            FieldInfo simulationField = typeof(BulletGeneric).GetField(
                "simulation", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(simulationField, "Expected BulletGeneric simulation field");
            object simulation = simulationField.GetValue(bullet);
            FieldInfo field = simulation.GetType().GetField(
                name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, "Expected projectile simulation field " + name);
            field.SetValue(simulation, value);
        }

        private static TestBullet NewEnemyBullet(Vector2 position)
        {
            TestBullet bullet = new TestBullet(position, 32, 32, OpaquePixels(32, 32));
            // Keep legacy battle-removal fixtures stationary; orbit/fire
            // movement is covered separately by ProjectileTests.
            SetBulletPrivateField(bullet, "fired", true);
            SetBulletPrivateField(bullet, "fireDirectionX", 0f);
            SetBulletPrivateField(bullet, "fireDirectionY", 0f);
            return bullet;
        }

        private static TestBullet NewOrbitingEnemyBullet(Vector2 position)
        {
            return new TestBullet(position, 32, 32, OpaquePixels(32, 32));
        }

        private static PlayerBullet NewPlayerBullet(Vector2 position)
        {
            Texture2D texture = TestBullet.CreateTexture(32, 32, OpaquePixels(32, 32));
            return new PlayerBullet(texture, position);
        }

        private static BattleTestEmitter NewEmitter(ContentManager content, Vector2 position)
        {
            return new BattleTestEmitter(position, content, new Rectangle(0, 0, 1280, 720));
        }

        private static void SetEmitterInterval(BattleTestEmitter emitter, float interval)
        {
            FieldInfo field = typeof(BulletEmisor).GetField(
                "intervale", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, "Expected BulletEmisor.intervale field");
            field.SetValue(emitter, interval);
        }

        private static void Tick(sceneLoader loader, float seconds)
        {
            loader.Update(new GameTime(TimeSpan.FromSeconds(seconds)));
        }

        private static void AssertUniqueBulletReferences(System.Collections.IList bullets, string context)
        {
            for (int i = 0; i < bullets.Count; i++)
            {
                Assert.NotNull(bullets[i], context);
                for (int j = i + 1; j < bullets.Count; j++)
                {
                    Assert.False(ReferenceEquals(bullets[i], bullets[j]), context);
                }
            }
        }

        private static void LastBulletHitRemovesBullet()
        {
            ContentManager content;
            sceneLoader loader = CreateBattleLoader(out content);
            Player player = GetPrivateField<Player>(loader, "player");
            List<BulletEmisor> emitters = GetPrivateField<List<BulletEmisor>>(loader, "bulletList");
            emitters.Clear();

            BattleTestEmitter emitter = NewEmitter(content, new Vector2(400f, 300f));
            emitter.bulletsonDisplay.Add(NewEnemyBullet(player.getPos()));
            emitters.Add(emitter);

            Tick(loader, 0.02f);

            Assert.Equal(3, player.life);
            Assert.Equal(0, emitter.bulletsonDisplay.Count);
            Assert.Equal(1, emitters.Count);
            Assert.Equal("Battle", Mode(loader));
        }

        private static void OffscreenBulletRemovesFromOwningEmitter()
        {
            ContentManager content;
            sceneLoader loader = CreateBattleLoader(out content);
            List<BulletEmisor> emitters = GetPrivateField<List<BulletEmisor>>(loader, "bulletList");
            emitters.Clear();

            BattleTestEmitter emitter0 = NewEmitter(content, new Vector2(400f, 300f));
            BattleTestEmitter emitter1 = NewEmitter(content, new Vector2(600f, 300f));
            emitter0.bulletsonDisplay.Add(NewEnemyBullet(new Vector2(300f, 100f)));
            emitter1.bulletsonDisplay.Add(NewEnemyBullet(new Vector2(-500f, -500f)));
            emitters.Add(emitter0);
            emitters.Add(emitter1);

            Tick(loader, 0.02f);

            Assert.Equal(1, emitter0.bulletsonDisplay.Count);
            Assert.Equal(0, emitter1.bulletsonDisplay.Count);
            Assert.Equal(2, emitters.Count);
        }

        private static void SurvivingEmittersUpdateAfterRemoval()
        {
            ContentManager content;
            sceneLoader loader = CreateBattleLoader(out content);
            List<BulletEmisor> emitters = GetPrivateField<List<BulletEmisor>>(loader, "bulletList");
            emitters.Clear();

            BattleTestEmitter removed = NewEmitter(content, new Vector2(-500f, -500f));
            BattleTestEmitter survivor = NewEmitter(content, new Vector2(600f, 300f));
            SetEmitterInterval(survivor, 1.49f);
            emitters.Add(removed);
            emitters.Add(survivor);

            Tick(loader, 0.02f);

            Assert.Equal(1, emitters.Count);
            Assert.True(ReferenceEquals(survivor, emitters[0]));
            Assert.Equal(1, survivor.bulletsonDisplay.Count);
        }

        private static void AssertOrbitAt(TestBullet bullet, Vector2 emitterPosition, float elapsed, string context)
        {
            float angleDegrees = (BulletGeneric.OrbitAngularSpeedDegrees * elapsed) % 360f;
            float radians = MathHelper.ToRadians(angleDegrees);
            float expectedX = emitterPosition.X + BulletGeneric.OrbitCenterOffset
                + (float)Math.Cos(radians) * BulletGeneric.OrbitRadius;
            float expectedY = emitterPosition.Y + BulletGeneric.OrbitCenterOffset
                + (float)Math.Sin(radians) * BulletGeneric.OrbitRadius;
            Assert.True(Math.Abs(expectedX - bullet.getpos().X) < 0.01f,
                context + " X expected " + expectedX + " actual " + bullet.getpos().X);
            Assert.True(Math.Abs(expectedY - bullet.getpos().Y) < 0.01f,
                context + " Y expected " + expectedY + " actual " + bullet.getpos().Y);
        }

        private static void EnemyBulletsUpdateExactlyOnce()
        {
            ContentManager content;
            sceneLoader loader = CreateBattleLoader(out content);
            List<BulletEmisor> emitters = GetPrivateField<List<BulletEmisor>>(loader, "bulletList");
            emitters.Clear();

            BattleTestEmitter emitter = NewEmitter(content, new Vector2(200f, 200f));
            TestBullet bullet = NewOrbitingEnemyBullet(new Vector2(100f, 100f));
            emitter.bulletsonDisplay.Add(bullet);
            emitters.Add(emitter);

            Tick(loader, 0.04f);
            AssertOrbitAt(bullet, new Vector2(200f, 200f), 0.04f, "after first tick");
            Tick(loader, 0.04f);
            AssertOrbitAt(bullet, new Vector2(200f, 200f), 0.08f, "after second tick");
        }

        private static void MultipleEnemyBulletRemovals()
        {
            ContentManager content;
            sceneLoader loader = CreateBattleLoader(out content);
            Player player = GetPrivateField<Player>(loader, "player");
            List<BulletEmisor> emitters = GetPrivateField<List<BulletEmisor>>(loader, "bulletList");
            emitters.Clear();

            BattleTestEmitter emitter = NewEmitter(content, new Vector2(400f, 300f));
            TestBullet hit0 = NewEnemyBullet(player.getPos());
            TestBullet hit1 = NewEnemyBullet(player.getPos());
            TestBullet keep = NewEnemyBullet(new Vector2(300f, 100f));
            emitter.bulletsonDisplay.Add(hit0);
            emitter.bulletsonDisplay.Add(hit1);
            emitter.bulletsonDisplay.Add(keep);
            emitters.Add(emitter);

            Tick(loader, 0.02f);

            Assert.Equal(2, player.life);
            Assert.Equal(1, emitter.bulletsonDisplay.Count);
            Assert.True(ReferenceEquals(keep, emitter.bulletsonDisplay[0]));
        }

        private static void PlayerBulletRemovals()
        {
            ContentManager content;
            sceneLoader loader = CreateBattleLoader(out content);
            Player player = GetPrivateField<Player>(loader, "player");
            List<BulletEmisor> emitters = GetPrivateField<List<BulletEmisor>>(loader, "bulletList");
            emitters.Clear();

            BattleTestEmitter emitter0 = NewEmitter(content, new Vector2(400f, 300f));
            BattleTestEmitter emitter1 = NewEmitter(content, new Vector2(200f, 300f));
            BattleTestEmitter survivor = NewEmitter(content, new Vector2(700f, 300f));
            emitters.Add(emitter0);
            emitters.Add(emitter1);
            emitters.Add(survivor);

            PlayerBullet hitsEmitter0 = NewPlayerBullet(new Vector2(385f, 300f));
            PlayerBullet hitsEmitter1 = NewPlayerBullet(new Vector2(185f, 300f));
            PlayerBullet offscreen0 = NewPlayerBullet(new Vector2(-500f, -500f));
            PlayerBullet offscreen1 = NewPlayerBullet(new Vector2(-600f, -600f));
            PlayerBullet keep = NewPlayerBullet(new Vector2(900f, 300f));
            player.bullets.Add(hitsEmitter0);
            player.bullets.Add(hitsEmitter1);
            player.bullets.Add(offscreen0);
            player.bullets.Add(offscreen1);
            player.bullets.Add(keep);

            Tick(loader, 0.02f);

            Assert.Equal(1, emitters.Count);
            Assert.True(ReferenceEquals(survivor, emitters[0]));
            Assert.Equal(3, player.bullets.Count);
            Assert.True(ReferenceEquals(hitsEmitter0, player.bullets[0]));
            Assert.True(ReferenceEquals(hitsEmitter1, player.bullets[1]));
            Assert.True(ReferenceEquals(keep, player.bullets[2]));
        }

        private static void StressPreservesInvariants()
        {
            ContentManager content;
            sceneLoader loader = CreateBattleLoader(out content);
            Player player = GetPrivateField<Player>(loader, "player");
            List<BulletEmisor> emitters = GetPrivateField<List<BulletEmisor>>(loader, "bulletList");
            emitters.Clear();

            emitters.Add(NewEmitter(content, new Vector2(0f, 32f)));
            emitters.Add(NewEmitter(content, new Vector2(128f, 32f)));
            emitters.Add(NewEmitter(content, new Vector2(1120f, 32f)));

            bool sawPlayerBullet = false;
            for (int tick = 0; tick < 2000; tick++)
            {
                player.life = 100;
                Keyboard.Current = tick % 20 == 0
                    ? new KeyboardState(Keys.X)
                    : new KeyboardState();
                Tick(loader, 0.02f);

                Assert.Equal("Battle", Mode(loader));
                Assert.True(emitters.Count >= 0 && emitters.Count <= 3, "emitter count bound");
                Assert.True(player.bullets.Count <= 4, "player bullet count bound");
                AssertUniqueBulletReferences(player.bullets, "player bullets");
                if (player.bullets.Count > 0) sawPlayerBullet = true;

                for (int i = 0; i < emitters.Count; i++)
                {
                    Assert.NotNull(emitters[i], "emitter alive");
                    for (int j = i + 1; j < emitters.Count; j++)
                    {
                        Assert.False(ReferenceEquals(emitters[i], emitters[j]), "duplicate emitter");
                    }
                    Assert.True(emitters[i].bulletsonDisplay.Count <= 4, "emitter bullet count bound");
                    AssertUniqueBulletReferences(emitters[i].bulletsonDisplay, "emitter bullets");
                }
            }

            Assert.True(sawPlayerBullet, "player fired bullets during stress");
            Assert.True(emitters.Count < 3, "player bullets destroyed at least one emitter");
            Keyboard.Current = new KeyboardState();
            TestEnvironment.Reset();
        }
    }
}
