using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Structures;

namespace CharacterizationTests
{
    internal static class BinaryMapTests
    {
        public static void Register(List<KeyValuePair<string, Action>> tests)
        {
            tests.AddTest("BinaryMap_reads_both_migrated_maps_with_same_scene_values", ReadsBothMigratedMapsWithSameSceneValues);
            tests.AddTest("BinaryMap_original_wiml_and_json_fixtures_are_preserved", OriginalFixturesArePreserved);
            tests.AddTest("BinaryMap_reader_accepts_documented_v1_layout", ReaderAcceptsDocumentedV1Layout);
            tests.AddTest("BinaryMap_header_encodes_magic_version_and_little_endian_payload_length", HeaderEncodesMagicVersionAndPayloadLength);
            tests.AddTest("BinaryMap_writer_roundtrip_preserves_all_fields_and_synth_clip", WriterRoundtripPreservesAllFieldsAndSynthClip);
            tests.AddTest("BinaryMap_roundtrip_distinguishes_null_and_empty_enemylist", RoundtripDistinguishesNullAndEmptyEnemylist);
            tests.AddTest("BinaryMap_rejects_malformed_header_truncated_and_trailing_data", RejectsMalformedHeaderTruncatedAndTrailingData);
            tests.AddTest("BinaryMap_rejects_unsupported_versions", RejectsUnsupportedVersions);
            tests.AddTest("BinaryMap_rejects_oversized_input_and_declared_sizes", RejectsOversizedInputAndDeclaredSizes);
            tests.AddTest("BinaryMap_rejects_invalid_booleans_paths_text_and_audio_references", RejectsInvalidBooleansPathsTextAndAudioReferences);
            tests.AddTest("BinaryMap_rejects_invalid_or_oversized_collection_data", RejectsInvalidOrOversizedCollectionData);
            tests.AddTest("BinaryMap_writer_rejects_invalid_scene_values", WriterRejectsInvalidSceneValues);
        }

        private static string MigratedMapPath(string mapName)
        {
            return Path.Combine(RepositoryFixtures.FindRepoRoot(), "4thof4th", "maps", mapName + ".ubm");
        }

        private static scene ValidScene(ArrayList enemyList)
        {
            return new scene(
                true,
                "Background/sample",
                true,
                true,
                enemyList,
                true,
                "audio/beep",
                true,
                true,
                "line one;line two\n¿Unicode?");
        }

        private static void AssertSceneEqual(scene expected, scene actual)
        {
            Assert.NotNull(actual);
            Assert.Equal(expected.Player, actual.Player);
            Assert.Equal(expected.Bgpath, actual.Bgpath);
            Assert.Equal(expected.FX1, actual.FX1);
            Assert.Equal(expected.Enemy, actual.Enemy);
            Assert.Equal(expected.Beep_bgm, actual.Beep_bgm);
            Assert.Equal(expected.Beep_path, actual.Beep_path);
            Assert.Equal(expected.Synth_bgm, actual.Synth_bgm);
            Assert.Equal(expected.Pcm_bgm, actual.Pcm_bgm);
            Assert.Equal(expected.Text, actual.Text);

            if (expected.Enemylist == null)
            {
                Assert.Null(actual.Enemylist);
            }
            else
            {
                Assert.NotNull(actual.Enemylist);
                Assert.Equal(expected.Enemylist.Count, actual.Enemylist.Count);
                for (int i = 0; i < expected.Enemylist.Count; i++)
                {
                    Assert.Equal(expected.Enemylist[i], actual.Enemylist[i]);
                }
            }
        }

        private static void AssertMapError(SceneMapErrorCode expectedCode, Action action, string context)
        {
            try
            {
                action();
            }
            catch (SceneMapFormatException ex)
            {
                Assert.Equal(expectedCode, ex.Code, context + ": " + ex.Message);
                return;
            }
            catch (Exception ex)
            {
                throw new AssertionException(
                    context + ": expected SceneMapFormatException(" + expectedCode + "), got " +
                    ex.GetType().Name + ": " + ex.Message);
            }

            throw new AssertionException(context + ": expected SceneMapFormatException(" + expectedCode + ") but none was thrown.");
        }

        private static void ReadsBothMigratedMapsWithSameSceneValues()
        {
            string[] names = { "scenetest", "scenetest2" };
            for (int i = 0; i < names.Length; i++)
            {
                scene legacy = RepositoryFixtures.LoadScene(names[i]);
                SceneMapDocument migrated = SceneMapReader.ReadFile(MigratedMapPath(names[i]));
                Assert.NotNull(migrated);
                AssertSceneEqual(legacy, migrated.Scene);
                Assert.Equal("", migrated.SynthClipPath);
            }
        }

        private static void OriginalFixturesArePreserved()
        {
            string[] names = { "scenetest", "scenetest2" };
            for (int i = 0; i < names.Length; i++)
            {
                Assert.True(File.Exists(RepositoryFixtures.MapPath(names[i])), names[i] + ".wiml must remain available.");
                string jsonPath = Path.Combine(RepositoryFixtures.FindRepoRoot(), "4thof4th", "maps", names[i] + ".json");
                Assert.True(File.Exists(jsonPath), names[i] + ".json must remain available as migration data.");
                Assert.True(File.Exists(MigratedMapPath(names[i])), names[i] + ".ubm must exist.");
            }
        }

        private static void ReaderAcceptsDocumentedV1Layout()
        {
            byte[] payload = ValidPayload("Background/test", false, "", false, "", false, "hello").ToArray();
            SceneMapDocument document = SceneMapReader.Read(Wrap(SceneMapFormat.CurrentVersion, payload));
            scene parsed = document.Scene;

            Assert.Equal(true, parsed.Player);
            Assert.Equal("Background/test", parsed.Bgpath);
            Assert.Equal(false, parsed.FX1);
            Assert.Equal(false, parsed.Enemy);
            Assert.Null(parsed.Enemylist);
            Assert.Equal(false, parsed.Beep_bgm);
            Assert.Equal("", parsed.Beep_path);
            Assert.Equal(false, parsed.Synth_bgm);
            Assert.Equal(false, parsed.Pcm_bgm);
            Assert.Equal("hello", parsed.Text);
            Assert.Equal("", document.SynthClipPath);
        }

        private static void HeaderEncodesMagicVersionAndPayloadLength()
        {
            ArrayList enemies = new ArrayList();
            enemies.Add("goblin");
            SceneMapDocument document = new SceneMapDocument(ValidScene(enemies), "audio/synth_clip");
            byte[] bytes = SceneMapWriter.Write(document);

            Assert.Equal(SceneMapFormat.MagicText, Encoding.ASCII.GetString(bytes, 0, SceneMapFormat.MagicText.Length));
            Assert.Equal((byte)1, bytes[8]);
            Assert.Equal((byte)0, bytes[9]);
            uint declared = (uint)(bytes[10] | (bytes[11] << 8) | (bytes[12] << 16) | (bytes[13] << 24));
            Assert.Equal((uint)(bytes.Length - SceneMapFormat.HeaderSize), declared);
            Assert.True(SceneMapReader.Read(bytes).Scene.Player);
        }

        private static void WriterRoundtripPreservesAllFieldsAndSynthClip()
        {
            ArrayList enemies = new ArrayList();
            enemies.Add("goblin");
            enemies.Add("slime");
            scene original = ValidScene(enemies);
            SceneMapDocument originalDocument = new SceneMapDocument(original, "audio/synth_clip");

            byte[] bytes = SceneMapWriter.Write(originalDocument);
            SceneMapDocument restored = SceneMapReader.Read(bytes);

            AssertSceneEqual(original, restored.Scene);
            Assert.Equal("audio/beep", restored.Scene.Beep_path);
            Assert.Equal("audio/synth_clip", restored.SynthClipPath);
        }

        private static void RoundtripDistinguishesNullAndEmptyEnemylist()
        {
            scene emptyListScene = new scene(
                false, "Background/empty", false, false, new ArrayList(), false, "", false, false, "");
            SceneMapDocument emptyRestored = SceneMapReader.Read(
                SceneMapWriter.Write(new SceneMapDocument(emptyListScene, "")));
            Assert.NotNull(emptyRestored.Scene.Enemylist);
            Assert.Equal(0, emptyRestored.Scene.Enemylist.Count);

            scene nullListScene = new scene(
                false, "Background/empty", false, false, null, false, "", false, false, "");
            SceneMapDocument nullRestored = SceneMapReader.Read(
                SceneMapWriter.Write(new SceneMapDocument(nullListScene, "")));
            Assert.Null(nullRestored.Scene.Enemylist);
        }

        private static void RejectsMalformedHeaderTruncatedAndTrailingData()
        {
            byte[] valid = SceneMapWriter.Write(new SceneMapDocument(ValidScene(null), "audio/synth_clip"));
            byte[] validPayload = ValidPayload("Background/test", false, "", false, "", false, "hello").ToArray();

            AssertMapError(SceneMapErrorCode.Truncated, delegate { SceneMapReader.Read(new byte[0]); }, "empty input");
            AssertMapError(SceneMapErrorCode.Truncated, delegate { SceneMapReader.Read(new byte[13]); }, "short header");

            byte[] badMagic = (byte[])valid.Clone();
            badMagic[0] = (byte)'X';
            AssertMapError(SceneMapErrorCode.InvalidMagic, delegate { SceneMapReader.Read(badMagic); }, "bad magic");

            byte[] truncated = new byte[valid.Length / 2];
            Array.Copy(valid, truncated, truncated.Length);
            AssertMapError(SceneMapErrorCode.Truncated, delegate { SceneMapReader.Read(truncated); }, "truncated map");

            byte[] trailing = new byte[valid.Length + 1];
            Array.Copy(valid, trailing, valid.Length);
            AssertMapError(SceneMapErrorCode.TrailingData, delegate { SceneMapReader.Read(trailing); }, "trailing file byte");

            AssertMapError(
                SceneMapErrorCode.TrailingData,
                delegate { SceneMapReader.Read(Wrap(SceneMapFormat.CurrentVersion, validPayload, (uint)validPayload.Length - 1)); },
                "declared payload shorter than data");

            AssertMapError(
                SceneMapErrorCode.Truncated,
                delegate { SceneMapReader.Read(Wrap(SceneMapFormat.CurrentVersion, validPayload, (uint)validPayload.Length + 1)); },
                "declared payload longer than data");

            RawPayloadBuilder extraInPayload = ValidPayload("Background/test", false, "", false, "", false, "hello");
            extraInPayload.Byte(0);
            AssertMapError(
                SceneMapErrorCode.TrailingData,
                delegate { SceneMapReader.Read(Wrap(SceneMapFormat.CurrentVersion, extraInPayload.ToArray())); },
                "trailing payload byte");
        }

        private static void RejectsUnsupportedVersions()
        {
            byte[] payload = ValidPayload("Background/test", false, "", false, "", false, "hello").ToArray();
            ushort[] unsupported = { 0, 2, ushort.MaxValue };
            for (int i = 0; i < unsupported.Length; i++)
            {
                ushort version = unsupported[i];
                AssertMapError(
                    SceneMapErrorCode.UnsupportedVersion,
                    delegate { SceneMapReader.Read(Wrap(version, payload)); },
                    "version " + version);
            }
        }

        private static void RejectsOversizedInputAndDeclaredSizes()
        {
            AssertMapError(
                SceneMapErrorCode.OversizedInput,
                delegate { SceneMapReader.Read(new byte[SceneMapFormat.MaxFileBytes + 1]); },
                "file over maximum");

            AssertMapError(
                SceneMapErrorCode.OversizedInput,
                delegate
                {
                    SceneMapReader.Read(Wrap(
                        SceneMapFormat.CurrentVersion,
                        new byte[0],
                        (uint)SceneMapFormat.MaxPayloadBytes + 1));
                },
                "declared payload over maximum");

            using (MemoryStream oversizedStream = new MemoryStream(new byte[SceneMapFormat.MaxFileBytes + 1]))
            {
                AssertMapError(
                    SceneMapErrorCode.OversizedInput,
                    delegate { SceneMapReader.Read(oversizedStream); },
                    "stream over maximum");
            }

            RawPayloadBuilder oversizedPath = new RawPayloadBuilder()
                .Bool(true)
                .RawString((uint)SceneMapFormat.MaxPathUtf8Bytes + 1, new byte[0])
                .Bool(false).Bool(false).Bool(false).Bool(false).String("").Bool(false).String("").Bool(false).String("hello");
            AssertMapError(
                SceneMapErrorCode.InvalidPath,
                delegate { SceneMapReader.Read(Wrap(SceneMapFormat.CurrentVersion, oversizedPath.ToArray())); },
                "declared path length over maximum");

            RawPayloadBuilder oversizedText = new RawPayloadBuilder()
                .Bool(true).String("Background/x").Bool(false).Bool(false).Bool(false).Bool(false).String("")
                .Bool(false).String("").Bool(false)
                .RawString((uint)SceneMapFormat.MaxTextUtf8Bytes + 1, new byte[0]);
            AssertMapError(
                SceneMapErrorCode.InvalidText,
                delegate { SceneMapReader.Read(Wrap(SceneMapFormat.CurrentVersion, oversizedText.ToArray())); },
                "declared text length over maximum");
        }

        private static void RejectsInvalidBooleansPathsTextAndAudioReferences()
        {
            AssertMapError(
                SceneMapErrorCode.InvalidBoolean,
                delegate { SceneMapReader.Read(Wrap(SceneMapFormat.CurrentVersion, new RawPayloadBuilder().Byte(2).ToArray())); },
                "boolean byte 2");

            string[] invalidPaths =
            {
                "../secret",
                "Background/../secret",
                "/absolute/path",
                "C:\\absolute\\path",
                "a//b",
                "a/./b",
                "bad\0path",
                new string('a', SceneMapFormat.MaxPathUtf8Bytes + 1)
            };
            for (int i = 0; i < invalidPaths.Length; i++)
            {
                string invalidPath = invalidPaths[i];
                byte[] payload = ValidPayload(invalidPath, false, "", false, "", false, "hello").ToArray();
                AssertMapError(
                    SceneMapErrorCode.InvalidPath,
                    delegate { SceneMapReader.Read(Wrap(SceneMapFormat.CurrentVersion, payload)); },
                    "invalid bgpath " + i);
            }

            byte[] invalidAudioPath = ValidPayload("Background/x", false, "", false, "audio/../clip", false, "hello").ToArray();
            AssertMapError(
                SceneMapErrorCode.InvalidPath,
                delegate { SceneMapReader.Read(Wrap(SceneMapFormat.CurrentVersion, invalidAudioPath)); },
                "invalid synth path");

            byte[] missingBeepPath = ValidPayload("Background/x", true, "", false, "", false, "hello").ToArray();
            AssertMapError(
                SceneMapErrorCode.InvalidAudioReference,
                delegate { SceneMapReader.Read(Wrap(SceneMapFormat.CurrentVersion, missingBeepPath)); },
                "beep flag without path");

            byte[] missingSynthPath = ValidPayload("Background/x", false, "", true, "", false, "hello").ToArray();
            AssertMapError(
                SceneMapErrorCode.InvalidAudioReference,
                delegate { SceneMapReader.Read(Wrap(SceneMapFormat.CurrentVersion, missingSynthPath)); },
                "synth flag without path");

            byte[] invalidUtf8 = new RawPayloadBuilder()
                .Bool(true).String("Background/x").Bool(false).Bool(false).Bool(false).Bool(false).String("")
                .Bool(false).String("").Bool(false).RawString(2, new byte[] { 0xC3, 0x28 }).ToArray();
            AssertMapError(
                SceneMapErrorCode.InvalidText,
                delegate { SceneMapReader.Read(Wrap(SceneMapFormat.CurrentVersion, invalidUtf8)); },
                "invalid UTF-8 text");

            byte[] nulText = ValidPayload("Background/x", false, "", false, "", false, "bad\0text").ToArray();
            AssertMapError(
                SceneMapErrorCode.InvalidText,
                delegate { SceneMapReader.Read(Wrap(SceneMapFormat.CurrentVersion, nulText)); },
                "NUL in text");
        }

        private static void RejectsInvalidOrOversizedCollectionData()
        {
            byte[] oversizedCount = new RawPayloadBuilder()
                .Bool(true).String("Background/x").Bool(false).Bool(false).Bool(true)
                .UInt32((uint)SceneMapFormat.MaxCollectionItems + 1)
                .ToArray();
            AssertMapError(
                SceneMapErrorCode.InvalidCollection,
                delegate { SceneMapReader.Read(Wrap(SceneMapFormat.CurrentVersion, oversizedCount)); },
                "collection count over maximum");

            byte[] oversizedItem = new RawPayloadBuilder()
                .Bool(true).String("Background/x").Bool(false).Bool(false).Bool(true)
                .UInt32(1)
                .RawString((uint)SceneMapFormat.MaxCollectionItemUtf8Bytes + 1, new byte[0])
                .Bool(false).String("").Bool(false).String("").Bool(false).String("hello")
                .ToArray();
            AssertMapError(
                SceneMapErrorCode.InvalidCollection,
                delegate { SceneMapReader.Read(Wrap(SceneMapFormat.CurrentVersion, oversizedItem)); },
                "collection item over maximum");

            ArrayList nonStrings = new ArrayList();
            nonStrings.Add(42);
            scene invalidScene = new scene(true, "Background/x", false, false, nonStrings, false, "", false, false, "hello");
            AssertMapError(
                SceneMapErrorCode.InvalidCollection,
                delegate { SceneMapWriter.Write(new SceneMapDocument(invalidScene, "")); },
                "writer non-string collection item");
        }

        private static void WriterRejectsInvalidSceneValues()
        {
            scene missingBeepPathScene = new scene(true, "Background/x", false, false, null, true, "", false, false, "hello");
            AssertMapError(
                SceneMapErrorCode.InvalidAudioReference,
                delegate { SceneMapWriter.Write(new SceneMapDocument(missingBeepPathScene, "")); },
                "writer beep flag without path");

            scene missingSynthPathScene = new scene(true, "Background/x", false, false, null, false, "", true, false, "hello");
            AssertMapError(
                SceneMapErrorCode.InvalidAudioReference,
                delegate { SceneMapWriter.Write(new SceneMapDocument(missingSynthPathScene, "")); },
                "writer synth flag without path");

            scene invalidPathScene = new scene(true, "../escape", false, false, null, false, "", false, false, "hello");
            AssertMapError(
                SceneMapErrorCode.InvalidPath,
                delegate { SceneMapWriter.Write(new SceneMapDocument(invalidPathScene, "")); },
                "writer invalid path");

            scene invalidTextScene = new scene(true, "Background/x", false, false, null, false, "", false, false, null);
            AssertMapError(
                SceneMapErrorCode.InvalidText,
                delegate { SceneMapWriter.Write(new SceneMapDocument(invalidTextScene, "")); },
                "writer null text");
        }

        private static RawPayloadBuilder ValidPayload(
            string bgpath,
            bool beepBgm,
            string beepPath,
            bool synthBgm,
            string synthPath,
            bool pcmBgm,
            string text)
        {
            return new RawPayloadBuilder()
                .Bool(true)
                .String(bgpath)
                .Bool(false)
                .Bool(false)
                .Bool(false)
                .Bool(beepBgm)
                .String(beepPath)
                .Bool(synthBgm)
                .String(synthPath)
                .Bool(pcmBgm)
                .String(text);
        }

        private static byte[] Wrap(ushort version, byte[] payload)
        {
            return Wrap(version, payload, (uint)payload.Length);
        }

        private static byte[] Wrap(ushort version, byte[] payload, uint declaredPayloadLength)
        {
            byte[] output = new byte[SceneMapFormat.HeaderSize + payload.Length];
            byte[] magic = Encoding.ASCII.GetBytes(SceneMapFormat.MagicText);
            Array.Copy(magic, 0, output, 0, magic.Length);
            output[8] = (byte)(version & 0xFF);
            output[9] = (byte)((version >> 8) & 0xFF);
            output[10] = (byte)(declaredPayloadLength & 0xFF);
            output[11] = (byte)((declaredPayloadLength >> 8) & 0xFF);
            output[12] = (byte)((declaredPayloadLength >> 16) & 0xFF);
            output[13] = (byte)((declaredPayloadLength >> 24) & 0xFF);
            Array.Copy(payload, 0, output, SceneMapFormat.HeaderSize, payload.Length);
            return output;
        }

        private sealed class RawPayloadBuilder
        {
            private readonly MemoryStream stream = new MemoryStream();

            public RawPayloadBuilder Byte(byte value)
            {
                stream.WriteByte(value);
                return this;
            }

            public RawPayloadBuilder Bool(bool value)
            {
                stream.WriteByte(value ? (byte)1 : (byte)0);
                return this;
            }

            public RawPayloadBuilder UInt32(uint value)
            {
                stream.WriteByte((byte)(value & 0xFF));
                stream.WriteByte((byte)((value >> 8) & 0xFF));
                stream.WriteByte((byte)((value >> 16) & 0xFF));
                stream.WriteByte((byte)((value >> 24) & 0xFF));
                return this;
            }

            public RawPayloadBuilder String(string value)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(value);
                return RawString((uint)bytes.Length, bytes);
            }

            public RawPayloadBuilder RawString(uint declaredLength, byte[] bytes)
            {
                UInt32(declaredLength);
                if (bytes != null && bytes.Length > 0)
                {
                    stream.Write(bytes, 0, bytes.Length);
                }
                return this;
            }

            public byte[] ToArray()
            {
                return stream.ToArray();
            }
        }
    }
}
