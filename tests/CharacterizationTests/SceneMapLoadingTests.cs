using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Structures;

namespace CharacterizationTests
{
    internal static class SceneMapLoadingTests
    {
        public static void Register(List<KeyValuePair<string, Action>> tests)
        {
            tests.AddTest("SceneMapLoading_valid_repository_maps_succeed", ValidRepositoryMapsSucceed);
            tests.AddTest("SceneMapLoading_missing_file_and_directory_report_missing_map", MissingFileAndDirectoryReportMissingMap);
            tests.AddTest("SceneMapLoading_unreadable_directory_path_reports_unreadable_map", UnreadableDirectoryPathReportsUnreadableMap);
            tests.AddTest("SceneMapLoading_malformed_truncated_and_semantically_invalid_files_report_invalid_map", MalformedTruncatedAndSemanticallyInvalidFilesReportInvalidMap);
            tests.AddTest("SceneMapLoading_wrong_version_reports_unsupported_map_version", WrongVersionReportsUnsupportedMapVersion);
            tests.AddTest("SceneMapLoading_empty_or_null_path_reports_invalid_path", EmptyOrNullPathReportsInvalidPath);
            tests.AddTest("SceneMapLoading_valid_map_with_empty_optional_values_succeeds", ValidMapWithEmptyOptionalValuesSucceeds);
        }

        private static string RepositoryMapPath(string mapName)
        {
            return Path.Combine(RepositoryFixtures.FindRepoRoot(), "4thof4th", "maps", mapName + ".ubm");
        }

        private static void AssertSceneMatchesLegacy(scene legacy, scene loaded)
        {
            Assert.NotNull(loaded);
            Assert.Equal(legacy.Player, loaded.Player);
            Assert.Equal(legacy.Bgpath, loaded.Bgpath);
            Assert.Equal(legacy.FX1, loaded.FX1);
            Assert.Equal(legacy.Enemy, loaded.Enemy);
            Assert.Equal(legacy.Beep_bgm, loaded.Beep_bgm);
            Assert.Equal(legacy.Beep_path, loaded.Beep_path);
            Assert.Equal(legacy.Synth_bgm, loaded.Synth_bgm);
            Assert.Equal(legacy.Pcm_bgm, loaded.Pcm_bgm);
            Assert.Equal(legacy.Text, loaded.Text);
            if (legacy.Enemylist == null)
            {
                Assert.Null(loaded.Enemylist);
            }
            else
            {
                Assert.NotNull(loaded.Enemylist);
                Assert.Equal(legacy.Enemylist.Count, loaded.Enemylist.Count);
            }
        }

        private static void AssertFailure(
            SceneMapLoadResult result,
            SceneMapLoadStatus expectedStatus,
            SceneMapErrorCode? expectedFormatCode,
            string context)
        {
            Assert.NotNull(result, context);
            Assert.Equal(expectedStatus, result.Status, context + " status");
            Assert.False(result.Succeeded, context + " must not succeed");
            Assert.Null(result.Document, context + " document");
            Assert.False(string.IsNullOrEmpty(result.ErrorMessage), context + " failure information");
            Assert.Equal(expectedFormatCode, result.FormatErrorCode, context + " format code");
        }

        private static void ValidRepositoryMapsSucceed()
        {
            string[] names = { "scenetest", "scenetest2" };
            for (int i = 0; i < names.Length; i++)
            {
                SceneMapLoadResult result = SceneMapLoader.LoadFile(RepositoryMapPath(names[i]));
                Assert.Equal(SceneMapLoadStatus.Success, result.Status, names[i]);
                Assert.True(result.Succeeded, names[i]);
                Assert.NotNull(result.Document, names[i]);
                Assert.Null(result.FormatErrorCode, names[i]);
                Assert.True(string.IsNullOrEmpty(result.ErrorMessage), names[i] + " success should have no error text");
                AssertSceneMatchesLegacy(RepositoryFixtures.LoadScene(names[i]), result.Document.Scene);
            }
        }

        private static void MissingFileAndDirectoryReportMissingMap()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                SceneMapLoadResult missingFile = SceneMapLoader.LoadFile(temp.MissingPath("does-not-exist.ubm"));
                AssertFailure(missingFile, SceneMapLoadStatus.MissingMap, null, "missing file");

                SceneMapLoadResult missingDirectory = SceneMapLoader.LoadFile(
                    temp.MissingPath(Path.Combine("absent-dir", "map.ubm")));
                AssertFailure(missingDirectory, SceneMapLoadStatus.MissingMap, null, "missing directory");
            }
        }

        private static void UnreadableDirectoryPathReportsUnreadableMap()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                // A directory cannot be opened as a map file; using a directory
                // avoids permission-dependent filesystem state.
                SceneMapLoadResult result = SceneMapLoader.LoadFile(temp.Root);
                AssertFailure(result, SceneMapLoadStatus.UnreadableMap, null, "directory as map file");
            }
        }

        private static void MalformedTruncatedAndSemanticallyInvalidFilesReportInvalidMap()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string malformedPath = temp.WriteFile("malformed.ubm", Encoding.ASCII.GetBytes("NOTAMAP_0000000"));
                AssertFailure(
                    SceneMapLoader.LoadFile(malformedPath),
                    SceneMapLoadStatus.InvalidMap,
                    SceneMapErrorCode.InvalidMagic,
                    "malformed magic");

                byte[] validBytes = File.ReadAllBytes(RepositoryMapPath("scenetest"));
                byte[] truncatedBytes = new byte[100];
                Array.Copy(validBytes, truncatedBytes, truncatedBytes.Length);
                string truncatedPath = temp.WriteFile("truncated.ubm", truncatedBytes);
                AssertFailure(
                    SceneMapLoader.LoadFile(truncatedPath),
                    SceneMapLoadStatus.InvalidMap,
                    SceneMapErrorCode.Truncated,
                    "truncated payload");

                string invalidPathFile = temp.WriteFile(
                    "invalid-path.ubm",
                    BuildRawFile("../escape", "hello", false, "", false, "", false));
                AssertFailure(
                    SceneMapLoader.LoadFile(invalidPathFile),
                    SceneMapLoadStatus.InvalidMap,
                    SceneMapErrorCode.InvalidPath,
                    "semantic path validation");

                string invalidTextFile = temp.WriteFile(
                    "invalid-text.ubm",
                    BuildRawFile("Background/x", "bad\0text", false, "", false, "", false));
                AssertFailure(
                    SceneMapLoader.LoadFile(invalidTextFile),
                    SceneMapLoadStatus.InvalidMap,
                    SceneMapErrorCode.InvalidText,
                    "semantic text validation");

                string invalidAudioFile = temp.WriteFile(
                    "invalid-audio.ubm",
                    BuildRawFile("Background/x", "hello", true, "", false, "", false));
                AssertFailure(
                    SceneMapLoader.LoadFile(invalidAudioFile),
                    SceneMapLoadStatus.InvalidMap,
                    SceneMapErrorCode.InvalidAudioReference,
                    "semantic audio validation");

                string invalidBoolFile = temp.WriteFile(
                    "invalid-boolean.ubm",
                    Wrap(SceneMapFormat.CurrentVersion, new RawPayloadBuilder().Byte(2).ToArray()));
                AssertFailure(
                    SceneMapLoader.LoadFile(invalidBoolFile),
                    SceneMapLoadStatus.InvalidMap,
                    SceneMapErrorCode.InvalidBoolean,
                    "invalid required boolean field");

                // Failed reads must not retain the file stream.
                File.Delete(malformedPath);
                File.Delete(truncatedPath);
                File.Delete(invalidPathFile);
                File.Delete(invalidTextFile);
                File.Delete(invalidAudioFile);
                File.Delete(invalidBoolFile);
                Assert.False(File.Exists(truncatedPath));
            }
        }

        private static void WrongVersionReportsUnsupportedMapVersion()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                byte[] bytes = File.ReadAllBytes(RepositoryMapPath("scenetest"));
                bytes[8] = 2;
                bytes[9] = 0;
                string path = temp.WriteFile("version2.ubm", bytes);

                SceneMapLoadResult result = SceneMapLoader.LoadFile(path);
                AssertFailure(
                    result,
                    SceneMapLoadStatus.UnsupportedMapVersion,
                    SceneMapErrorCode.UnsupportedVersion,
                    "version 2");
                Assert.Contains("version", result.ErrorMessage);
            }
        }

        private static void EmptyOrNullPathReportsInvalidPath()
        {
            AssertFailure(SceneMapLoader.LoadFile(null), SceneMapLoadStatus.InvalidPath, null, "null path");
            AssertFailure(SceneMapLoader.LoadFile(""), SceneMapLoadStatus.InvalidPath, null, "empty path");
            AssertFailure(SceneMapLoader.LoadFile("   "), SceneMapLoadStatus.InvalidPath, null, "whitespace path");
        }

        private static void ValidMapWithEmptyOptionalValuesSucceeds()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                scene emptyOptionals = new scene(
                    true, "", false, false, null, false, "", false, false, "");
                string path = temp.WriteFile(
                    "empty-optionals.ubm",
                    SceneMapWriter.Write(new SceneMapDocument(emptyOptionals, "")));

                SceneMapLoadResult result = SceneMapLoader.LoadFile(path);
                Assert.Equal(SceneMapLoadStatus.Success, result.Status);
                Assert.True(result.Succeeded);
                Assert.NotNull(result.Document);
                Assert.Equal(true, result.Document.Scene.Player);
                Assert.Equal("", result.Document.Scene.Bgpath);
                Assert.Null(result.Document.Scene.Enemylist);
                Assert.Equal(false, result.Document.Scene.Beep_bgm);
                Assert.Equal("", result.Document.Scene.Beep_path);
                Assert.Equal(false, result.Document.Scene.Synth_bgm);
                Assert.Equal("", result.Document.SynthClipPath);
                Assert.Equal(false, result.Document.Scene.Pcm_bgm);
                Assert.Equal("", result.Document.Scene.Text);
                Assert.Null(result.FormatErrorCode);
            }
        }

        private static byte[] BuildRawFile(
            string bgpath,
            string text,
            bool beepBgm,
            string beepPath,
            bool synthBgm,
            string synthPath,
            bool pcmBgm)
        {
            RawPayloadBuilder builder = new RawPayloadBuilder()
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
            return Wrap(SceneMapFormat.CurrentVersion, builder.ToArray());
        }

        private static byte[] Wrap(ushort version, byte[] payload)
        {
            byte[] output = new byte[SceneMapFormat.HeaderSize + payload.Length];
            byte[] magic = Encoding.ASCII.GetBytes(SceneMapFormat.MagicText);
            Array.Copy(magic, 0, output, 0, magic.Length);
            output[8] = (byte)(version & 0xFF);
            output[9] = (byte)((version >> 8) & 0xFF);
            output[10] = (byte)(payload.Length & 0xFF);
            output[11] = (byte)((payload.Length >> 8) & 0xFF);
            output[12] = (byte)((payload.Length >> 16) & 0xFF);
            output[13] = (byte)((payload.Length >> 24) & 0xFF);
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
                UInt32((uint)bytes.Length);
                stream.Write(bytes, 0, bytes.Length);
                return this;
            }

            public byte[] ToArray()
            {
                return stream.ToArray();
            }
        }

        internal sealed class TempDirectory : IDisposable
        {
            public string Root { get; private set; }

            public TempDirectory()
            {
                Root = Path.Combine(Path.GetTempPath(), "usagi-tests-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Root);
            }

            public string MissingPath(string name)
            {
                return Path.Combine(Root, name);
            }

            public string WriteFile(string name, byte[] bytes)
            {
                string path = Path.Combine(Root, name);
                File.WriteAllBytes(path, bytes);
                return path;
            }

            public void Dispose()
            {
                try
                {
                    if (Directory.Exists(Root)) Directory.Delete(Root, true);
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
        }
    }
}
