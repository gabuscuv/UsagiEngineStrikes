using System;
using System.Collections.Generic;
using System.IO;
using Structures;

namespace CharacterizationTests
{
    internal static class EditorSessionTests
    {
        public static void Register(List<KeyValuePair<string, Action>> tests)
        {
            tests.AddTest("EditorDocument_typed_enemy_entries_and_safe_schema_roundtrip", TypedEnemyEntriesAndRoundtrip);
            tests.AddTest("EditorSession_new_edit_undo_redo_and_dirty_state", NewEditUndoRedoDirty);
            tests.AddTest("EditorSession_open_save_as_backup_roundtrip_and_reload", OpenSaveBackupRoundtripReload);
            tests.AddTest("EditorSession_validation_blocks_invalid_schema_assets_and_fixture_overwrites", ValidationBeforeSave);
            tests.AddTest("EditorSession_handles_readonly_and_write_failed_destinations", ReadOnlyAndWriteFailures);
        }

        private static string RepoRoot()
        {
            return RepositoryFixtures.FindRepoRoot();
        }

        private static string RepoMap(string name)
        {
            return Path.Combine(RepoRoot(), "4thof4th", "maps", name);
        }

        private static string RepoContentRoot()
        {
            return Path.Combine(RepoRoot(), "4thof4th", "Content");
        }

        private static string TempRoot()
        {
            string path = Path.Combine(Path.GetTempPath(), "usagi-editor-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }

        private static string CopyMapToTemp(string mapName, string root, string targetName)
        {
            string target = Path.Combine(root, targetName);
            File.Copy(RepoMap(mapName), target);
            return target;
        }

        private static void TypedEnemyEntriesAndRoundtrip()
        {
            SceneDocument doc = new SceneDocument();
            doc.BackgroundPath = "Background/background_battle";
            doc.EnemyFlag = true;
            doc.Enemies = new List<SceneEnemyEntry>();
            doc.AddEnemy("enemy-a");
            doc.AddEnemy("enemy-b");
            doc.BeepBgm = true;
            doc.BeepPath = "audio/beep";
            doc.SynthBgm = true;
            doc.SynthClipPath = "audio/clip";
            doc.PcmBgm = true;
            doc.Text = "line one;line two";

            SceneMapDocument map = doc.ToSceneMapDocument();
            byte[] bytes = SceneMapWriter.Write(map);
            SceneMapDocument parsed = SceneMapReader.Read(bytes);
            SceneDocument roundtrip = SceneDocument.FromSceneMapDocument(parsed);
            Assert.True(doc.ContentEquals(roundtrip), "typed document roundtrip preserves all fields");

            roundtrip.Enemies = null;
            SceneDocument missing = SceneDocument.FromSceneMapDocument(
                SceneMapReader.Read(SceneMapWriter.Write(roundtrip.ToSceneMapDocument())));
            Assert.Null(missing.Enemies);
            roundtrip.Enemies = new List<SceneEnemyEntry>();
            SceneDocument empty = SceneDocument.FromSceneMapDocument(
                SceneMapReader.Read(SceneMapWriter.Write(roundtrip.ToSceneMapDocument())));
            Assert.NotNull(empty.Enemies);
            Assert.Equal(0, empty.Enemies.Count);

            Assert.Throws<SceneMapFormatException>(delegate { new SceneEnemyEntry(null); });
            Assert.Throws<SceneMapFormatException>(delegate { new SceneEnemyEntry("bad\0name"); });
        }

        private static void NewEditUndoRedoDirty()
        {
            SceneEditorSession session = SceneEditorSession.New();
            Assert.False(session.IsDirty);
            Assert.Null(session.FilePath);
            Assert.False(session.CanUndo);
            Assert.False(session.CanRedo);
            Assert.Equal(SceneEditorSaveStatus.NoPath, session.Save().Status);

            session.Edit(delegate(SceneDocument doc)
            {
                doc.BackgroundPath = "Background/background_battle";
                doc.AddEnemy("enemy-a");
            });
            Assert.True(session.IsDirty);
            Assert.True(session.CanUndo);
            Assert.False(session.CanRedo);

            Assert.True(session.Undo());
            Assert.False(session.IsDirty);
            Assert.True(session.CanRedo);
            Assert.True(session.Redo());
            Assert.True(session.IsDirty);
            Assert.False(session.CanRedo);

            session.Undo();
            session.Edit(delegate(SceneDocument doc) { doc.Text = "new branch"; });
            Assert.False(session.CanRedo);
            Assert.Equal("new branch", session.Document.Text);
            Assert.True(session.Undo());
            Assert.Equal("new branch", session.Document.Text == "new branch" ? "wrong" : session.Document.Text == "" ? "new branch" : "wrong");
        }

        private static void OpenSaveBackupRoundtripReload()
        {
            string temp = TempRoot();
            try
            {
                string workPath = CopyMapToTemp("scenetest.ubm", temp, "work.ubm");
                byte[] originalBytes = File.ReadAllBytes(workPath);
                SceneEditorOpenResult opened = SceneEditorSession.Open(workPath, RepoContentRoot());
                Assert.True(opened.Succeeded, opened.ErrorMessage);
                Assert.Equal(SceneMapLoadStatus.Success, opened.Status);
                SceneEditorSession session = opened.Session;
                Assert.False(session.IsDirty);
                Assert.Null(session.Document.Enemies);

                session.Edit(delegate(SceneDocument doc)
                {
                    doc.Text = doc.Text + ";edited segment";
                    doc.Enemies = new List<SceneEnemyEntry>();
                    doc.AddEnemy("typed-enemy");
                });
                Assert.True(session.IsDirty);

                SceneEditorSaveResult saved = session.Save();
                Assert.Equal(SceneEditorSaveStatus.Success, saved.Status);
                Assert.False(session.IsDirty);
                Assert.Equal(workPath, session.FilePath);
                Assert.NotNull(saved.BackupPath);
                Assert.True(File.Exists(saved.BackupPath));
                Assert.Equal(
                    Convert.ToBase64String(originalBytes),
                    Convert.ToBase64String(File.ReadAllBytes(saved.BackupPath)));

                SceneEditorOpenResult reopened = SceneEditorSession.Open(workPath, RepoContentRoot());
                Assert.True(reopened.Succeeded, reopened.ErrorMessage);
                Assert.Equal(session.Document.Text, reopened.Session.Document.Text);
                Assert.Equal(1, reopened.Session.Document.Enemies.Count);
                Assert.Equal("typed-enemy", reopened.Session.Document.Enemies[0].Name);

                byte[] savedBytes = File.ReadAllBytes(workPath);
                SceneMapDocument safe = SceneMapReader.Read(savedBytes);
                Assert.Equal("typed-enemy", (string)safe.Scene.Enemylist[0]);

                session.Edit(delegate(SceneDocument doc) { doc.BackgroundPath = ""; });
                SceneDocument preview = session.CreatePreviewSnapshot();
                Assert.Equal("", preview.BackgroundPath);
                string reloadError;
                Assert.True(session.Reload(out reloadError), reloadError);
                Assert.Equal("Background/background_battle", session.Document.BackgroundPath);
                Assert.False(session.IsDirty);
                Assert.False(session.CanUndo);
            }
            finally
            {
                if (Directory.Exists(temp)) Directory.Delete(temp, true);
            }
        }

        private static void ValidationBeforeSave()
        {
            string temp = TempRoot();
            try
            {
                string content = Path.Combine(temp, "Content");
                Directory.CreateDirectory(Path.Combine(content, "Background"));
                File.WriteAllText(Path.Combine(content, "Background", "ok.png"), "fake");
                string target = Path.Combine(temp, "invalid.ubm");

                SceneEditorSession session = SceneEditorSession.New(content);
                session.Edit(delegate(SceneDocument doc)
                {
                    doc.BackgroundPath = "Background/missing";
                    doc.BeepBgm = true;
                    doc.BeepPath = "audio/missing";
                    doc.Text = "bad\0text";
                });
                string[] errors = session.Validate();
                Assert.True(errors.Length >= 3, "schema and both missing assets should be reported");
                SceneEditorSaveResult result = session.SaveAs(target);
                Assert.Equal(SceneEditorSaveStatus.ValidationFailed, result.Status);
                Assert.True(result.ValidationErrors.Length >= 3);
                Assert.False(File.Exists(target), "invalid document must not be written");

                session.Edit(delegate(SceneDocument doc)
                {
                    doc.BackgroundPath = "Background/ok";
                    doc.BeepBgm = false;
                    doc.BeepPath = "";
                    doc.Text = "ok";
                });
                Assert.Equal(0, session.Validate().Length);
                Assert.Equal(SceneEditorSaveStatus.Success, session.SaveAs(target).Status);
                Assert.True(File.Exists(target));

                Assert.Equal(SceneEditorSaveStatus.ValidationFailed,
                    session.SaveAs(Path.Combine(temp, "wrong.wiml")).Status);
                Assert.Equal(SceneEditorSaveStatus.ProtectedFixture,
                    session.SaveAs(Path.Combine(temp, "scenetest.ubm")).Status);
                Assert.Equal(SceneEditorSaveStatus.ProtectedFixture,
                    session.SaveAs(Path.Combine(temp, "scenetest2.wiml")).Status);
            }
            finally
            {
                if (Directory.Exists(temp)) Directory.Delete(temp, true);
            }
        }

        private static void ReadOnlyAndWriteFailures()
        {
            string temp = TempRoot();
            try
            {
                string smap = Path.Combine(temp, "smap.ubm");
                SceneEditorSession session = SceneEditorSession.New(RepoContentRoot());
                session.Edit(delegate(SceneDocument doc)
                {
                    doc.BackgroundPath = "Background/background_battle";
                    doc.Text = "first";
                });
                Assert.Equal(SceneEditorSaveStatus.Success, session.SaveAs(smap).Status);
                byte[] firstBytes = File.ReadAllBytes(smap);

                File.SetAttributes(smap, File.GetAttributes(smap) | FileAttributes.ReadOnly);
                try
                {
                    session.Edit(delegate(SceneDocument doc) { doc.Text = "second"; });
                    SceneEditorSaveResult readOnly = session.Save();
                    Assert.Equal(SceneEditorSaveStatus.ReadOnly, readOnly.Status);
                    Assert.Equal(
                        Convert.ToBase64String(firstBytes),
                        Convert.ToBase64String(File.ReadAllBytes(smap)));
                }
                finally
                {
                    File.SetAttributes(smap, FileAttributes.Normal);
                }

                string directoryTarget = Path.Combine(temp, "folder.ubm");
                Directory.CreateDirectory(directoryTarget);
                SceneEditorSaveResult failed = session.SaveAs(directoryTarget);
                Assert.Equal(SceneEditorSaveStatus.WriteFailed, failed.Status);
                Assert.False(string.IsNullOrEmpty(failed.ErrorMessage));
            }
            finally
            {
                if (Directory.Exists(temp)) Directory.Delete(temp, true);
            }
        }
    }
}
