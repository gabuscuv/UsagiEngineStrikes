using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;

namespace CharacterizationTests
{
    internal static class MapDataTests
    {
        private const string ScenetestText =
            "Mira seamos sinceros, este juego le falta muchas cosas por implementar a nivel de motor; asi que vamos a hacer una cosa; Os voy a desmotrar lo que puede hacer varias cosas dinamicamente, las operaciones que se puede hacer ahora; con el script;_us_kbr_en_;Ahora mismo estoy controlando el teclado; ahora voy a dar 2 pitidos;_us_beep2_; y Venga ahora viene el combate";

        private const string Scenetest2Text =
            "¿No te habian dicho nunca tus seres queridos que no abrieras ficheros extraños?\nPues debido a eso nuestro plan de hoy va a ser que yo domine tu ordenador\n¿A que te parece un plan fantastico?";

        public static void Register(List<KeyValuePair<string, Action>> tests)
        {
            tests.AddTest("Map_scenetest_preserves_all_serialized_fields", ScenetestPreservesAllSerializedFields);
            tests.AddTest("Map_scenetest2_preserves_all_serialized_fields", Scenetest2PreservesAllSerializedFields);
            tests.AddTest("Map_payloads_reference_legacy_assembly_version_and_type", PayloadsReferenceLegacyAssemblyVersionAndType);
            tests.AddTest("Map_scene_constructor_and_properties_map_private_fields", SceneConstructorAndPropertiesMapPrivateFields);
            tests.AddTest("Map_scene_legacy_binary_roundtrip_preserves_all_fields", SceneLegacyBinaryRoundtripPreservesAllFields);
            tests.AddTest("Map_legacy_binary_deserializer_rejects_malformed_payloads", LegacyBinaryDeserializerRejectsMalformedPayloads);
            tests.AddTest("Map_legacy_binary_deserializer_accepts_any_serializable_type", LegacyBinaryDeserializerAcceptsAnySerializableType);
        }

        private static void AssertField(scene map, string fieldName, object expected)
        {
            FieldInfo field = typeof(scene).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, "Expected private field " + fieldName);
            Assert.Equal(expected, field.GetValue(map), "Private field " + fieldName);
        }

        private static Dictionary<string, FieldInfo> PrivateFields()
        {
            FieldInfo[] fields = typeof(scene).GetFields(BindingFlags.Instance | BindingFlags.NonPublic);
            Dictionary<string, FieldInfo> result = new Dictionary<string, FieldInfo>();
            for (int i = 0; i < fields.Length; i++)
            {
                result.Add(fields[i].Name, fields[i]);
            }
            return result;
        }

        private static void AssertCommonSceneLayout()
        {
            Assert.True(typeof(scene).IsSerializable, "scene must remain [Serializable] for BinaryFormatter.");
            Dictionary<string, FieldInfo> fields = PrivateFields();
            Assert.Equal(10, fields.Count, "Number of private serialized scene fields");
            Assert.Equal(typeof(bool), fields["player"].FieldType);
            Assert.Equal(typeof(string), fields["bgpath"].FieldType);
            Assert.Equal(typeof(bool), fields["FX"].FieldType);
            Assert.Equal(typeof(bool), fields["enemy"].FieldType);
            Assert.Equal(typeof(ArrayList), fields["enemylist"].FieldType);
            Assert.Equal(typeof(bool), fields["beep_bgm"].FieldType);
            Assert.Equal(typeof(string), fields["beep_path"].FieldType);
            Assert.Equal(typeof(bool), fields["synth_bgm"].FieldType);
            Assert.Equal(typeof(bool), fields["pcm_bgm"].FieldType);
            Assert.Equal(typeof(string), fields["text"].FieldType);
        }

        private static void ScenetestPreservesAllSerializedFields()
        {
            AssertCommonSceneLayout();
            scene map = RepositoryFixtures.LoadScene("scenetest");
            Assert.NotNull(map);

            Assert.Equal(true, map.Player);
            Assert.Equal("Background/background_battle", map.Bgpath);
            Assert.Equal(false, map.FX1);
            Assert.Equal(false, map.Enemy);
            Assert.Null(map.Enemylist);
            Assert.Equal(false, map.Beep_bgm);
            Assert.Equal("", map.Beep_path);
            Assert.Equal(false, map.Synth_bgm);
            Assert.Equal(false, map.Pcm_bgm);
            Assert.Equal(ScenetestText, map.Text);

            AssertField(map, "player", true);
            AssertField(map, "bgpath", "Background/background_battle");
            AssertField(map, "FX", false);
            AssertField(map, "enemy", false);
            AssertField(map, "enemylist", null);
            AssertField(map, "beep_bgm", false);
            AssertField(map, "beep_path", "");
            AssertField(map, "synth_bgm", false);
            AssertField(map, "pcm_bgm", false);
            AssertField(map, "text", ScenetestText);

            // The current loader splits dialogue on ';' and the primary map has
            // nine segments including the command segments.
            Assert.Equal(9, map.Text.Split(';').Length);
            Assert.Equal("_us_kbr_en_", map.Text.Split(';')[4]);
            Assert.Equal("_us_beep2_", map.Text.Split(';')[7]);
        }

        private static void Scenetest2PreservesAllSerializedFields()
        {
            AssertCommonSceneLayout();
            scene map = RepositoryFixtures.LoadScene("scenetest2");
            Assert.NotNull(map);

            Assert.Equal(true, map.Player);
            Assert.Equal("Background/background_battle", map.Bgpath);
            Assert.Equal(false, map.FX1);
            Assert.Equal(true, map.Enemy);
            Assert.Null(map.Enemylist);
            Assert.Equal(false, map.Beep_bgm);
            Assert.Equal("", map.Beep_path);
            Assert.Equal(false, map.Synth_bgm);
            Assert.Equal(false, map.Pcm_bgm);
            Assert.Equal(Scenetest2Text, map.Text);

            AssertField(map, "player", true);
            AssertField(map, "bgpath", "Background/background_battle");
            AssertField(map, "FX", false);
            AssertField(map, "enemy", true);
            AssertField(map, "enemylist", null);
            AssertField(map, "beep_bgm", false);
            AssertField(map, "beep_path", "");
            AssertField(map, "synth_bgm", false);
            AssertField(map, "pcm_bgm", false);
            AssertField(map, "text", Scenetest2Text);

            // Enemy=true while enemylist is null and the text has no ';' split
            // (currently one dialogue segment).
            Assert.Equal(1, map.Text.Split(';').Length);
            Assert.Contains("\n", map.Text);
        }

        private static void PayloadsReferenceLegacyAssemblyVersionAndType()
        {
            string[] names = { "scenetest", "scenetest2" };
            for (int i = 0; i < names.Length; i++)
            {
                byte[] bytes = RepositoryFixtures.ReadMapBytes(names[i]);
                string payloadText = Encoding.UTF8.GetString(bytes);
                Assert.Contains("Structures, Version=1.0.0.0", payloadText);
                Assert.Contains("scene", payloadText);

                scene map = RepositoryFixtures.LoadScene(names[i]);
                Assert.NotNull(map);
                Assert.Equal("scene", map.GetType().FullName);
                Assert.Equal("Structures", map.GetType().Assembly.GetName().Name);
                Assert.Equal(new Version(1, 0, 0, 0), map.GetType().Assembly.GetName().Version);
            }
        }

        private static scene BuildPopulatedScene()
        {
            ArrayList enemies = new ArrayList();
            enemies.Add("enemy-a");
            return new scene(
                true,
                "Background/sample",
                true,
                true,
                enemies,
                true,
                "audio/beep",
                true,
                true,
                "line one;line two");
        }

        private static void AssertPopulatedScene(scene map)
        {
            Assert.Equal(true, map.Player);
            Assert.Equal("Background/sample", map.Bgpath);
            Assert.Equal(true, map.FX1);
            Assert.Equal(true, map.Enemy);
            Assert.NotNull(map.Enemylist);
            Assert.Equal(1, map.Enemylist.Count);
            Assert.Equal("enemy-a", map.Enemylist[0]);
            Assert.Equal(true, map.Beep_bgm);
            Assert.Equal("audio/beep", map.Beep_path);
            Assert.Equal(true, map.Synth_bgm);
            Assert.Equal(true, map.Pcm_bgm);
            Assert.Equal("line one;line two", map.Text);

            AssertField(map, "player", true);
            AssertField(map, "bgpath", "Background/sample");
            AssertField(map, "FX", true);
            AssertField(map, "enemy", true);
            AssertField(map, "enemylist", map.Enemylist);
            AssertField(map, "beep_bgm", true);
            AssertField(map, "beep_path", "audio/beep");
            AssertField(map, "synth_bgm", true);
            AssertField(map, "pcm_bgm", true);
            AssertField(map, "text", "line one;line two");
        }

        private static void SceneConstructorAndPropertiesMapPrivateFields()
        {
            scene map = BuildPopulatedScene();
            AssertPopulatedScene(map);

            ArrayList replacement = new ArrayList();
            replacement.Add("enemy-b");
            map.Player = false;
            map.Bgpath = "Background/other";
            map.FX1 = false;
            map.Enemy = false;
            map.Enemylist = replacement;
            map.Beep_bgm = false;
            map.Beep_path = "audio/other";
            map.Synth_bgm = false;
            map.Pcm_bgm = false;
            map.Text = "other";

            Assert.Equal(false, map.Player);
            Assert.Equal("Background/other", map.Bgpath);
            Assert.Equal(false, map.FX1);
            Assert.Equal(false, map.Enemy);
            Assert.Equal(replacement, map.Enemylist);
            Assert.Equal(false, map.Beep_bgm);
            Assert.Equal("audio/other", map.Beep_path);
            Assert.Equal(false, map.Synth_bgm);
            Assert.Equal(false, map.Pcm_bgm);
            Assert.Equal("other", map.Text);

            AssertField(map, "player", false);
            AssertField(map, "bgpath", "Background/other");
            AssertField(map, "FX", false);
            AssertField(map, "enemy", false);
            AssertField(map, "enemylist", replacement);
            AssertField(map, "beep_bgm", false);
            AssertField(map, "beep_path", "audio/other");
            AssertField(map, "synth_bgm", false);
            AssertField(map, "pcm_bgm", false);
            AssertField(map, "text", "other");
        }

        private static void SceneLegacyBinaryRoundtripPreservesAllFields()
        {
            scene original = BuildPopulatedScene();
            byte[] payload;
            using (MemoryStream buffer = new MemoryStream())
            {
                new BinaryFormatter().Serialize(buffer, original);
                payload = buffer.ToArray();
            }

            scene restored;
            using (MemoryStream buffer = new MemoryStream(payload))
            {
                restored = new BinaryFormatter().Deserialize(buffer) as scene;
            }

            Assert.NotNull(restored);
            AssertPopulatedScene(restored);
        }

        private static void LegacyBinaryDeserializerRejectsMalformedPayloads()
        {
            BinaryFormatter formatter = new BinaryFormatter();

            using (MemoryStream empty = new MemoryStream())
            {
                Assert.Throws<System.Runtime.Serialization.SerializationException>(
                    delegate { formatter.Deserialize(empty); },
                    "Empty map stream");
            }

            byte[] valid = RepositoryFixtures.ReadMapBytes("scenetest");
            byte[] truncated = new byte[20];
            Array.Copy(valid, truncated, truncated.Length);
            using (MemoryStream stream = new MemoryStream(truncated))
            {
                Assert.Throws<System.Runtime.Serialization.SerializationException>(
                    delegate { formatter.Deserialize(stream); },
                    "Truncated map stream");
            }

            byte[] garbage = Encoding.ASCII.GetBytes("this is not a BinaryFormatter payload");
            using (MemoryStream stream = new MemoryStream(garbage))
            {
                Assert.Throws<System.Runtime.Serialization.SerializationException>(
                    delegate { formatter.Deserialize(stream); },
                    "Garbage map stream");
            }
        }

        private static void LegacyBinaryDeserializerAcceptsAnySerializableType()
        {
            byte[] payload;
            using (MemoryStream buffer = new MemoryStream())
            {
                new BinaryFormatter().Serialize(buffer, "not a scene");
                payload = buffer.ToArray();
            }

            object deserialized;
            using (MemoryStream buffer = new MemoryStream(payload))
            {
                deserialized = new BinaryFormatter().Deserialize(buffer);
            }

            Assert.NotNull(deserialized);
            Assert.Equal(typeof(string), deserialized.GetType());
            Assert.Equal("not a scene", (string)deserialized);
            // The current loader performs `as scene`, so an unexpected root
            // payload becomes null rather than a load-time type error.
            scene asScene = deserialized as scene;
            Assert.Null(asScene);
        }
    }
}
