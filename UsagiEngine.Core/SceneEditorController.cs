using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using _4thof4th;

namespace Structures
{
    public enum SceneEditorMode
    {
        Edit,
        Preview
    }

    /// <summary>
    /// Host-independent editor controller over SceneEditorSession used by the
    /// tools overlay. Keeps validation, edit/preview snapshots, safe save/reload
    /// transactional behavior and approved content-root asset listing out of
    /// ImGui/MonoGame host code so both can be tested headlessly.
    /// </summary>
    public sealed class SceneEditorController
    {
        public SceneEditorSession Session { get; private set; }
        public string ContentRoot { get; private set; }
        public SceneEditorMode Mode { get; private set; }
        public SceneDocument PreviewDocument { get; private set; }
        public string[] ValidationErrors { get; private set; }
        public SceneEditorSaveResult LastSaveResult { get; private set; }
        public string StatusMessage { get; private set; }
        public bool IsDirty { get { return Session != null && Session.IsDirty; } }
        public bool HasValidationErrors { get { return ValidationErrors != null && ValidationErrors.Length > 0; } }
        public string CurrentPath { get { return Session == null ? "" : (Session.FilePath ?? ""); } }

        private SceneEditorController(string contentRoot)
        {
            ContentRoot = contentRoot ?? "";
            Session = SceneEditorSession.New(ContentRoot);
            Mode = SceneEditorMode.Edit;
            ValidationErrors = new string[0];
            StatusMessage = "New document.";
            RefreshValidation();
        }

        public static SceneEditorController Create(string contentRoot)
        {
            return new SceneEditorController(contentRoot);
        }

        public bool NewDocument()
        {
            Session = SceneEditorSession.New(ContentRoot);
            Mode = SceneEditorMode.Edit;
            PreviewDocument = null;
            LastSaveResult = null;
            StatusMessage = "New document.";
            RefreshValidation();
            return true;
        }

        public bool OpenDocument(string path)
        {
            SceneEditorOpenResult result = SceneEditorSession.Open(path, ContentRoot);
            if (!result.Succeeded)
            {
                StatusMessage = "Open failed: " + (result.ErrorMessage ?? result.Status.ToString());
                return false;
            }
            Session = result.Session;
            Mode = SceneEditorMode.Edit;
            PreviewDocument = null;
            LastSaveResult = null;
            StatusMessage = "Opened " + CurrentPath + ".";
            RefreshValidation();
            return true;
        }

        public void SetMode(SceneEditorMode mode)
        {
            Mode = mode;
            if (mode == SceneEditorMode.Preview)
            {
                PreviewDocument = Session.CreatePreviewSnapshot();
                StatusMessage = "Preview snapshot (live document unchanged; commands are not executed).";
            }
            else
            {
                PreviewDocument = null;
                StatusMessage = "Edit mode.";
            }
        }

        public void RefreshPreview()
        {
            if (Mode == SceneEditorMode.Preview)
            {
                PreviewDocument = Session.CreatePreviewSnapshot();
            }
        }

        public bool Edit(Action<SceneDocument> change)
        {
            if (Mode != SceneEditorMode.Edit)
            {
                StatusMessage = "Preview mode is read-only; switch to Edit mode.";
                return false;
            }
            try
            {
                Session.Edit(change);
                RefreshValidation();
                return true;
            }
            catch (Exception ex)
            {
                StatusMessage = "Edit rejected: " + ex.Message;
                RefreshValidation();
                return false;
            }
        }

        public bool Undo()
        {
            if (Mode != SceneEditorMode.Edit) return false;
            bool result = Session.Undo();
            RefreshValidation();
            return result;
        }

        public bool Redo()
        {
            if (Mode != SceneEditorMode.Edit) return false;
            bool result = Session.Redo();
            RefreshValidation();
            return result;
        }

        public bool Reload(out string error)
        {
            error = null;
            if (!Session.Reload(out error))
            {
                StatusMessage = "Reload failed (current document kept): " + error;
                return false;
            }
            RefreshValidation();
            RefreshPreview();
            StatusMessage = "Reloaded " + CurrentPath + ".";
            return true;
        }

        public SceneEditorSaveResult Save()
        {
            SceneEditorSaveResult result = Session.Save();
            LastSaveResult = result;
            StatusMessage = result.Status == SceneEditorSaveStatus.Success
                ? "Saved " + CurrentPath + "."
                : "Save failed: " + (result.ErrorMessage ?? result.Status.ToString());
            RefreshValidation();
            RefreshPreview();
            return result;
        }

        public SceneEditorSaveResult SaveAs(string path)
        {
            SceneEditorSaveResult result = Session.SaveAs(path);
            LastSaveResult = result;
            StatusMessage = result.Status == SceneEditorSaveStatus.Success
                ? "Saved " + CurrentPath + "."
                : "Save failed: " + (result.ErrorMessage ?? result.Status.ToString());
            RefreshValidation();
            RefreshPreview();
            return result;
        }

        /// <summary>
        /// Produces a read-only dialogue preview using the same bounds-safe
        /// tokenizer as runtime, while marking commands without executing any
        /// side effect.
        /// </summary>
        public static string BuildDialoguePreviewText(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            StringBuilder preview = new StringBuilder();
            string[] segments = text.Split(';');
            for (int segmentIndex = 0; segmentIndex < segments.Length; segmentIndex++)
            {
                if (segmentIndex > 0) preview.Append('\n');
                string segment = segments[segmentIndex];
                int position = 0;
                while (position < segment.Length)
                {
                    DialogueToken token;
                    if (!DialogueParser.TryReadToken(segment, position, out token))
                    {
                        preview.Append(segment[position]);
                        position++;
                        continue;
                    }
                    if (token.Kind == DialogueTokenKind.Command)
                    {
                        preview.Append('[').Append(token.Value).Append(" (not executed)]");
                    }
                    else
                    {
                        preview.Append(token.Value);
                    }
                    position = token.End;
                }
            }
            return preview.ToString();
        }

        public string[] ListContentAssets()
        {
            List<string> assets = new List<string>();
            if (string.IsNullOrEmpty(ContentRoot)) return assets.ToArray();
            string root;
            try
            {
                root = Path.GetFullPath(ContentRoot);
                if (!Directory.Exists(root)) return assets.ToArray();
            }
            catch (Exception)
            {
                return assets.ToArray();
            }

            string prefix = root.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                ? root
                : root + Path.DirectorySeparatorChar;
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            try
            {
                string[] files = Directory.GetFiles(root, "*", SearchOption.AllDirectories);
                for (int i = 0; i < files.Length; i++)
                {
                    string full;
                    try { full = Path.GetFullPath(files[i]); }
                    catch (Exception) { continue; }
                    if (!full.StartsWith(prefix, StringComparison.Ordinal)) continue;
                    string relative = full.Substring(prefix.Length).Replace('\\', '/');
                    string extension = Path.GetExtension(relative);
                    string logical;
                    if (string.Equals(extension, ".xnb", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(extension, ".png", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(extension, ".spritefont", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(extension, ".fmclip", StringComparison.OrdinalIgnoreCase))
                    {
                        logical = relative.Substring(0, relative.Length - extension.Length);
                    }
                    else
                    {
                        continue;
                    }
                    if (IsSafeRelativeAsset(logical) && seen.Add(logical))
                    {
                        assets.Add(logical);
                    }
                }
            }
            catch (Exception ex)
            {
                StatusMessage = "Asset listing failed: " + ex.Message;
                return new string[0];
            }
            assets.Sort(StringComparer.Ordinal);
            return assets.ToArray();
        }

        private void RefreshValidation()
        {
            ValidationErrors = Session == null ? new string[0] : Session.Validate();
        }

        private static bool IsSafeRelativeAsset(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            if (path[0] == '/' || path[0] == '\\' || path.IndexOf(':') >= 0) return false;
            string[] segments = path.Split('/');
            for (int i = 0; i < segments.Length; i++)
            {
                if (segments[i].Length == 0 || segments[i] == "." || segments[i] == "..") return false;
            }
            return true;
        }
    }
}
