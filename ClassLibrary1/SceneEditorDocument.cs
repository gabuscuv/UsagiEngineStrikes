using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Structures
{
    /// <summary>
    /// Typed, validated enemy entry used by the host-independent editor
    /// document model. The v1 file format stores each entry's name string.
    /// </summary>
    public sealed class SceneEnemyEntry
    {
        public string Name { get; private set; }

        public SceneEnemyEntry(string name)
        {
            SceneMapValidation.ValidateCollectionItem(name);
            Name = name;
        }

        public override string ToString()
        {
            return Name;
        }
    }

    /// <summary>
    /// Host-independent editable document model over the safe map schema.
    /// It never references live Player/Enemy/projectile objects.
    /// </summary>
    public sealed class SceneDocument
    {
        public bool Player { get; set; }
        public string BackgroundPath { get; set; }
        public bool Fx { get; set; }
        public bool EnemyFlag { get; set; }
        public List<SceneEnemyEntry> Enemies { get; set; }
        public bool BeepBgm { get; set; }
        public string BeepPath { get; set; }
        public bool SynthBgm { get; set; }
        public string SynthClipPath { get; set; }
        public bool PcmBgm { get; set; }
        public string Text { get; set; }

        public SceneDocument()
        {
            Player = true;
            BackgroundPath = "";
            Fx = false;
            EnemyFlag = false;
            Enemies = null;
            BeepBgm = false;
            BeepPath = "";
            SynthBgm = false;
            SynthClipPath = "";
            PcmBgm = false;
            Text = "";
        }

        public void AddEnemy(string name)
        {
            AddEnemy(new SceneEnemyEntry(name));
        }

        public void AddEnemy(SceneEnemyEntry entry)
        {
            if (entry == null) throw new ArgumentNullException("entry");
            if (Enemies == null) Enemies = new List<SceneEnemyEntry>();
            Enemies.Add(entry);
        }

        public bool RemoveEnemyAt(int index)
        {
            if (Enemies == null || index < 0 || index >= Enemies.Count) return false;
            Enemies.RemoveAt(index);
            return true;
        }

        public static SceneDocument FromSceneMapDocument(SceneMapDocument document)
        {
            if (document == null) throw new ArgumentNullException("document");
            scene data = document.Scene;
            SceneDocument result = new SceneDocument();
            result.Player = data.Player;
            result.BackgroundPath = data.Bgpath ?? "";
            result.Fx = data.FX1;
            result.EnemyFlag = data.Enemy;
            if (data.Enemylist == null)
            {
                result.Enemies = null;
            }
            else
            {
                result.Enemies = new List<SceneEnemyEntry>();
                for (int i = 0; i < data.Enemylist.Count; i++)
                {
                    string entry = data.Enemylist[i] as string;
                    if (entry == null)
                    {
                        throw new SceneMapFormatException(
                            SceneMapErrorCode.InvalidCollection,
                            "enemylist v1 only supports string entries.");
                    }
                    result.Enemies.Add(new SceneEnemyEntry(entry));
                }
            }
            result.BeepBgm = data.Beep_bgm;
            result.BeepPath = data.Beep_path ?? "";
            result.SynthBgm = data.Synth_bgm;
            result.SynthClipPath = document.SynthClipPath ?? "";
            result.PcmBgm = data.Pcm_bgm;
            result.Text = data.Text ?? "";
            return result;
        }

        public SceneMapDocument ToSceneMapDocument()
        {
            ArrayList enemyList = null;
            if (Enemies != null)
            {
                enemyList = new ArrayList(Enemies.Count);
                for (int i = 0; i < Enemies.Count; i++)
                {
                    if (Enemies[i] == null)
                    {
                        throw new SceneMapFormatException(
                            SceneMapErrorCode.InvalidCollection,
                            "enemylist entry must not be null.");
                    }
                    SceneMapValidation.ValidateCollectionItem(Enemies[i].Name);
                    enemyList.Add(Enemies[i].Name);
                }
            }

            scene data = new scene(
                Player, BackgroundPath, Fx, EnemyFlag, enemyList,
                BeepBgm, BeepPath, SynthBgm, PcmBgm, Text);
            return new SceneMapDocument(data, SynthClipPath);
        }

        public SceneDocument Clone()
        {
            SceneDocument copy = new SceneDocument();
            copy.Player = Player;
            copy.BackgroundPath = BackgroundPath;
            copy.Fx = Fx;
            copy.EnemyFlag = EnemyFlag;
            copy.Enemies = Enemies == null ? null : new List<SceneEnemyEntry>(Enemies);
            copy.BeepBgm = BeepBgm;
            copy.BeepPath = BeepPath;
            copy.SynthBgm = SynthBgm;
            copy.SynthClipPath = SynthClipPath;
            copy.PcmBgm = PcmBgm;
            copy.Text = Text;
            return copy;
        }

        public bool ContentEquals(SceneDocument other)
        {
            if (other == null) return false;
            if (Player != other.Player || Fx != other.Fx || EnemyFlag != other.EnemyFlag
                || BeepBgm != other.BeepBgm || SynthBgm != other.SynthBgm || PcmBgm != other.PcmBgm)
            {
                return false;
            }
            if (!string.Equals(BackgroundPath, other.BackgroundPath, StringComparison.Ordinal)) return false;
            if (!string.Equals(BeepPath, other.BeepPath, StringComparison.Ordinal)) return false;
            if (!string.Equals(SynthClipPath, other.SynthClipPath, StringComparison.Ordinal)) return false;
            if (!string.Equals(Text, other.Text, StringComparison.Ordinal)) return false;
            if (Enemies == null || other.Enemies == null)
            {
                return Enemies == null && other.Enemies == null;
            }
            if (Enemies.Count != other.Enemies.Count) return false;
            for (int i = 0; i < Enemies.Count; i++)
            {
                if (Enemies[i] == null || other.Enemies[i] == null) return false;
                if (!string.Equals(Enemies[i].Name, other.Enemies[i].Name, StringComparison.Ordinal)) return false;
            }
            return true;
        }
    }

    public enum SceneEditorSaveStatus
    {
        Success,
        ValidationFailed,
        NoPath,
        ProtectedFixture,
        ReadOnly,
        WriteFailed
    }

    public sealed class SceneEditorOpenResult
    {
        public bool Succeeded { get; private set; }
        public SceneEditorSession Session { get; private set; }
        public SceneMapLoadStatus Status { get; private set; }
        public string ErrorMessage { get; private set; }

        internal SceneEditorOpenResult(bool succeeded, SceneEditorSession session, SceneMapLoadStatus status, string errorMessage)
        {
            Succeeded = succeeded;
            Session = session;
            Status = status;
            ErrorMessage = errorMessage;
        }
    }

    public sealed class SceneEditorSaveResult
    {
        public SceneEditorSaveStatus Status { get; private set; }
        public string ErrorMessage { get; private set; }
        public string[] ValidationErrors { get; private set; }
        public string BackupPath { get; private set; }

        internal SceneEditorSaveResult(
            SceneEditorSaveStatus status, string errorMessage, string[] validationErrors, string backupPath)
        {
            Status = status;
            ErrorMessage = errorMessage;
            ValidationErrors = validationErrors ?? new string[0];
            BackupPath = backupPath;
        }
    }

    /// <summary>
    /// Host-independent editor document/session API. It can be driven without
    /// MonoGame or ImGui and persists only through SceneMapWriter (.ubm).
    /// </summary>
    public sealed class SceneEditorSession
    {
        private readonly Stack<SceneDocument> undoStack = new Stack<SceneDocument>();
        private readonly Stack<SceneDocument> redoStack = new Stack<SceneDocument>();
        private SceneDocument savedSnapshot;

        public SceneDocument Document { get; private set; }
        public string FilePath { get; private set; }
        public string ContentRoot { get; set; }
        public bool IsDirty { get { return !Document.ContentEquals(savedSnapshot); } }
        public bool CanUndo { get { return undoStack.Count > 0; } }
        public bool CanRedo { get { return redoStack.Count > 0; } }

        private SceneEditorSession(SceneDocument document, string filePath, string contentRoot)
        {
            Document = document;
            FilePath = filePath;
            ContentRoot = contentRoot;
            savedSnapshot = document.Clone();
        }

        public static SceneEditorSession New()
        {
            return New(null);
        }

        public static SceneEditorSession New(string contentRoot)
        {
            return new SceneEditorSession(new SceneDocument(), null, contentRoot);
        }

        public static SceneEditorOpenResult Open(string path)
        {
            return Open(path, null);
        }

        public static SceneEditorOpenResult Open(string path, string contentRoot)
        {
            SceneMapLoadResult load = SceneMapLoader.LoadFile(path);
            if (!load.Succeeded)
            {
                return new SceneEditorOpenResult(false, null, load.Status, load.ErrorMessage);
            }
            try
            {
                SceneDocument document = SceneDocument.FromSceneMapDocument(load.Document);
                string fullPath = null;
                try { fullPath = Path.GetFullPath(path); }
                catch (Exception) { fullPath = path; }
                SceneEditorSession session = new SceneEditorSession(document, fullPath, contentRoot);
                return new SceneEditorOpenResult(true, session, SceneMapLoadStatus.Success, null);
            }
            catch (SceneMapFormatException ex)
            {
                return new SceneEditorOpenResult(false, null, SceneMapLoadStatus.InvalidMap, ex.Message);
            }
        }

        public void Edit(Action<SceneDocument> change)
        {
            if (change == null) throw new ArgumentNullException("change");
            SceneDocument before = Document.Clone();
            try
            {
                change(Document);
            }
            catch
            {
                Document = before;
                throw;
            }
            if (!Document.ContentEquals(before))
            {
                undoStack.Push(before);
                redoStack.Clear();
            }
        }

        public bool Undo()
        {
            if (undoStack.Count == 0) return false;
            redoStack.Push(Document.Clone());
            Document = undoStack.Pop();
            return true;
        }

        public bool Redo()
        {
            if (redoStack.Count == 0) return false;
            undoStack.Push(Document.Clone());
            Document = redoStack.Pop();
            return true;
        }

        public SceneDocument CreatePreviewSnapshot()
        {
            return Document.Clone();
        }

        public bool Reload(out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(FilePath))
            {
                error = "Document has no file path.";
                return false;
            }
            SceneEditorOpenResult opened = Open(FilePath, ContentRoot);
            if (!opened.Succeeded)
            {
                error = opened.ErrorMessage;
                return false;
            }
            Document = opened.Session.Document;
            savedSnapshot = Document.Clone();
            undoStack.Clear();
            redoStack.Clear();
            return true;
        }

        public string[] Validate()
        {
            List<string> errors = new List<string>();
            SceneMapDocument mapDocument = null;
            try
            {
                mapDocument = Document.ToSceneMapDocument();
                SceneMapWriter.Write(mapDocument);
            }
            catch (SceneMapFormatException ex)
            {
                errors.Add(ex.Message);
            }

            if (!string.IsNullOrEmpty(ContentRoot))
            {
                if (!string.IsNullOrEmpty(Document.BackgroundPath)
                    && !AssetExists(ContentRoot, Document.BackgroundPath))
                {
                    errors.Add("Missing background asset: " + Document.BackgroundPath);
                }
                if (!string.IsNullOrEmpty(Document.BeepPath)
                    && !AssetExists(ContentRoot, Document.BeepPath))
                {
                    errors.Add("Missing beep asset: " + Document.BeepPath);
                }
                if (!string.IsNullOrEmpty(Document.SynthClipPath)
                    && !AssetExists(ContentRoot, Document.SynthClipPath))
                {
                    errors.Add("Missing synth clip asset: " + Document.SynthClipPath);
                }
            }
            return errors.ToArray();
        }

        public SceneEditorSaveResult Save()
        {
            if (string.IsNullOrEmpty(FilePath))
            {
                return new SceneEditorSaveResult(
                    SceneEditorSaveStatus.NoPath, "Document has no path; use SaveAs.", null, null);
            }
            return SaveToPath(FilePath);
        }

        public SceneEditorSaveResult SaveAs(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return new SceneEditorSaveResult(
                    SceneEditorSaveStatus.NoPath, "Destination path is empty.", null, null);
            }
            return SaveToPath(path);
        }

        private SceneEditorSaveResult SaveToPath(string path)
        {
            string fullPath;
            try
            {
                fullPath = Path.GetFullPath(path);
            }
            catch (Exception ex)
            {
                return new SceneEditorSaveResult(
                    SceneEditorSaveStatus.WriteFailed, "Invalid destination path: " + ex.Message, null, null);
            }

            string fileName = Path.GetFileName(fullPath);
            if (IsProtectedFixturePath(fileName))
            {
                return new SceneEditorSaveResult(
                    SceneEditorSaveStatus.ProtectedFixture,
                    "Refusing to overwrite an original fixture map: " + fileName,
                    null,
                    null);
            }
            if (!fileName.EndsWith(".ubm", StringComparison.OrdinalIgnoreCase))
            {
                return new SceneEditorSaveResult(
                    SceneEditorSaveStatus.ValidationFailed,
                    "Editor saves must use the safe .ubm map format.",
                    new string[] { "Destination must have .ubm extension." },
                    null);
            }

            string[] validationErrors = Validate();
            if (validationErrors.Length > 0)
            {
                return new SceneEditorSaveResult(
                    SceneEditorSaveStatus.ValidationFailed,
                    validationErrors[0],
                    validationErrors,
                    null);
            }

            byte[] bytes;
            try
            {
                bytes = SceneMapWriter.Write(Document.ToSceneMapDocument());
            }
            catch (SceneMapFormatException ex)
            {
                return new SceneEditorSaveResult(
                    SceneEditorSaveStatus.ValidationFailed,
                    ex.Message,
                    new string[] { ex.Message },
                    null);
            }

            if (File.Exists(fullPath) && (File.GetAttributes(fullPath) & FileAttributes.ReadOnly) != 0)
            {
                return new SceneEditorSaveResult(
                    SceneEditorSaveStatus.ReadOnly,
                    "Destination file is read-only: " + fullPath,
                    null,
                    null);
            }

            string directory = Path.GetDirectoryName(fullPath);
            string tempPath = Path.Combine(
                string.IsNullOrEmpty(directory) ? "." : directory,
                "." + fileName + ".tmp-" + Guid.NewGuid().ToString("N"));
            string backupPath = fullPath + ".bak";
            bool existed = File.Exists(fullPath);
            try
            {
                File.WriteAllBytes(tempPath, bytes);
                if (existed)
                {
                    if (File.Exists(backupPath)) File.Delete(backupPath);
                    try
                    {
                        File.Replace(tempPath, fullPath, backupPath);
                    }
                    catch (PlatformNotSupportedException)
                    {
                        ReplaceWithBackupFallback(tempPath, fullPath, backupPath);
                    }
                    catch (NotSupportedException)
                    {
                        ReplaceWithBackupFallback(tempPath, fullPath, backupPath);
                    }
                }
                else
                {
                    File.Move(tempPath, fullPath);
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                return new SceneEditorSaveResult(
                    SceneEditorSaveStatus.WriteFailed, "Unable to write map: " + ex.Message, null, null);
            }
            catch (IOException ex)
            {
                return new SceneEditorSaveResult(
                    SceneEditorSaveStatus.WriteFailed, "Unable to write map: " + ex.Message, null, null);
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    try { File.Delete(tempPath); } catch (IOException) { }
                }
            }

            FilePath = fullPath;
            savedSnapshot = Document.Clone();
            return new SceneEditorSaveResult(
                SceneEditorSaveStatus.Success,
                null,
                null,
                existed ? backupPath : null);
        }

        private static void ReplaceWithBackupFallback(string tempPath, string fullPath, string backupPath)
        {
            if (File.Exists(backupPath)) File.Delete(backupPath);
            File.Move(fullPath, backupPath);
            try
            {
                File.Move(tempPath, fullPath);
            }
            catch
            {
                if (File.Exists(fullPath)) File.Delete(fullPath);
                File.Move(backupPath, fullPath);
                throw;
            }
        }

        private static bool IsProtectedFixturePath(string fileName)
        {
            string lower = fileName.ToLowerInvariant();
            return lower == "scenetest.ubm" || lower == "scenetest2.ubm"
                || lower == "scenetest.wiml" || lower == "scenetest2.wiml"
                || lower == "scenetest.json" || lower == "scenetest2.json";
        }

        private static bool AssetExists(string root, string logicalPath)
        {
            if (string.IsNullOrEmpty(root) || string.IsNullOrEmpty(logicalPath)) return true;
            string fullRoot;
            try { fullRoot = Path.GetFullPath(root); }
            catch (Exception) { return false; }
            string rootWithSep = fullRoot.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                ? fullRoot
                : fullRoot + Path.DirectorySeparatorChar;
            string normalized = logicalPath.Replace('/', Path.DirectorySeparatorChar);
            string candidate;
            try { candidate = Path.GetFullPath(Path.Combine(fullRoot, normalized)); }
            catch (Exception) { return false; }
            if (!candidate.StartsWith(rootWithSep, StringComparison.Ordinal)
                && !string.Equals(candidate, fullRoot, StringComparison.Ordinal))
            {
                return false;
            }
            if (File.Exists(candidate)) return true;
            string[] extensions = { ".xnb", ".png", ".spritefont", ".fmclip", ".txt" };
            for (int i = 0; i < extensions.Length; i++)
            {
                if (File.Exists(candidate + extensions[i])) return true;
            }
            return false;
        }
    }
}
