using System;
using System.Collections.Generic;
using System.Numerics;
using ImGuiNET;
using Structures;

namespace UsagiEngine.Tools
{
    /// <summary>
    /// Shared ImGui editor panels over SceneEditorController/SceneEditorSession.
    /// Hosts only provide input/renderer adapters and call Draw each frame.
    /// </summary>
    public sealed class EditorOverlayUi
    {
        private const int MaxPathBytes = 260;
        private const int MaxTextBytes = 65536;
        private const int MaxEnemyBytes = 256;

        public SceneEditorController Controller { get; private set; }
        public bool Visible { get; private set; }
        public Func<string, IntPtr> PreviewTextureProvider { get; set; }

        private ISceneRuntimeHost runtimeHost;
        public ISceneRuntimeHost RuntimeHost
        {
            get { return runtimeHost; }
            set
            {
                runtimeHost = value;
                runtimeNeedsSync = true;
                runtimeSyncMapPath = true;
                runtimeMapsLoaded = false;
            }
        }

        private enum PendingAction
        {
            None,
            Close,
            New,
            Open
        }

        private const string UnsavedPopupId = "Unsaved changes##usagi-editor";
        private PendingAction pendingAction;
        private bool popupRequested;
        private string pendingOpenPath;

        private string openPath = "maps/scenetest.ubm";
        private string savePath = "maps/editor-work.ubm";
        private string backgroundBuffer = "";
        private string beepBuffer = "";
        private string synthBuffer = "";
        private string textBuffer = "";
        private string newEnemyBuffer = "";
        private SceneDocument syncedDocument;
        private string[] assets = new string[0];
        private bool assetsLoaded;
        private bool runtimeNeedsSync = true;
        private bool runtimeSyncMapPath = true;
        private bool runtimeMapsLoaded;
        private string[] runtimeMaps = new string[0];
        private string runtimeMapPath = "";
        private string runtimeMapMessage = "";
        private string runtimeOverrideMessage = "";
        private int runtimeLife;
        private float runtimePositionX;
        private float runtimePositionY;
        private bool runtimeDebugEnabled;
        private string runtimeGameStatus = "";

        public EditorOverlayUi(SceneEditorController controller)
        {
            if (controller == null) throw new ArgumentNullException("controller");
            Controller = controller;
            Visible = false;
        }

        public SceneEditorMode Mode { get { return Controller.Mode; } }
        public string PreviewBackgroundPath
        {
            get
            {
                return Controller.Mode == SceneEditorMode.Preview
                    && Controller.PreviewDocument != null
                    ? Controller.PreviewDocument.BackgroundPath
                    : null;
            }
        }
        public string PreviewDialogueText
        {
            get
            {
                return Controller.Mode == SceneEditorMode.Preview
                    && Controller.PreviewDocument != null
                    ? SceneEditorController.BuildDialoguePreviewText(Controller.PreviewDocument.Text)
                    : "";
            }
        }

        public void Show()
        {
            Visible = true;
            runtimeNeedsSync = true;
            runtimeSyncMapPath = true;
            runtimeMapsLoaded = false;
        }

        public bool RequestClose()
        {
            if (!Visible) return true;
            if (!Controller.IsDirty)
            {
                Visible = false;
                return true;
            }
            pendingAction = PendingAction.Close;
            popupRequested = true;
            return false;
        }

        public void Draw()
        {
            if (!Visible) return;
            if (!assetsLoaded) RefreshAssets();
            SyncIfDocumentChanged();

            bool windowOpen = ImGui.Begin("Usagi Structures Editor (Tools)");
            if (windowOpen)
            {
                DrawModeAndFileControls();
                ImGui.Separator();
                if (Controller.Mode == SceneEditorMode.Edit)
                {
                    DrawEditControls();
                }
                else
                {
                    DrawPreviewControls();
                }
                DrawValidationAndStatus();
            }
            if (popupRequested)
            {
                ImGui.OpenPopup(UnsavedPopupId);
                popupRequested = false;
            }
            ImGui.End();
            DrawRuntimePanel();

            if (pendingAction != PendingAction.None)
            {
                DrawUnsavedConfirmation();
            }
        }

        private void DrawRuntimePanel()
        {
            if (RuntimeHost == null) return;
            if (!ImGui.Begin("Runtime Debug (Tools)"))
            {
                ImGui.End();
                return;
            }
            SceneRuntimeDebugSnapshot snapshot;
            try
            {
                snapshot = RuntimeHost.GetRuntimeDebugSnapshot();
            }
            catch (Exception ex)
            {
                ImGui.TextWrapped("Runtime debug snapshot failed: " + ex.Message);
                ImGui.End();
                return;
            }
            if (snapshot == null) snapshot = new SceneRuntimeDebugSnapshot();
            if (runtimeNeedsSync)
            {
                SyncRuntimeFields(snapshot);
                runtimeNeedsSync = false;
            }
            if (!runtimeMapsLoaded) RefreshRuntimeMaps();

            ImGui.Text("Screen: " + (string.IsNullOrEmpty(snapshot.CurrentScreen) ? "(none)" : snapshot.CurrentScreen));
            if (snapshot.HasScene)
            {
                ImGui.Text("Map: " + (string.IsNullOrEmpty(snapshot.MapPath) ? "(none)" : snapshot.MapPath));
                ImGui.Text("Game status: " + (string.IsNullOrEmpty(snapshot.GameStatus) ? "(none)" : snapshot.GameStatus));
                ImGui.Text("Life: " + snapshot.Life);
                ImGui.Text("Position: " + snapshot.PositionX.ToString("0.##") + ", " + snapshot.PositionY.ToString("0.##"));
                ImGui.Text("Viewport: " + snapshot.ViewportWidth + " x " + snapshot.ViewportHeight);
                ImGui.Text("Emitters: " + snapshot.EmitterCount + "  Enemy bullets: " + snapshot.EnemyBulletCount
                    + "  Player bullets: " + snapshot.PlayerBulletCount);
                if (!string.IsNullOrEmpty(snapshot.EmitterBulletCounts))
                {
                    ImGui.Text("Emitter bullet counts: " + snapshot.EmitterBulletCounts);
                }
                if (snapshot.FeatureDiagnostics != null && snapshot.FeatureDiagnostics.Length > 0)
                {
                    ImGui.TextColored(new Vector4(1f, 0.85f, 0.3f, 1f), "Feature diagnostics:");
                    for (int i = 0; i < snapshot.FeatureDiagnostics.Length; i++)
                    {
                        ImGui.TextWrapped("- " + snapshot.FeatureDiagnostics[i]);
                    }
                }
            }
            else
            {
                ImGui.TextDisabled("No active sceneLoader screen. Load a map to enter gameplay.");
            }

            ImGui.Separator();
            ImGui.Text("Runtime overrides (pause applies while this overlay is open)");
            ImGui.Checkbox("sceneLoader debug mode", ref runtimeDebugEnabled);
            ImGui.SameLine();
            if (ImGui.Button("Apply debug"))
            {
                string error;
                bool ok = RuntimeHost.SetDebugEnabled(runtimeDebugEnabled, out error);
                runtimeOverrideMessage = ok ? "Debug mode updated." : "Debug update failed: " + error;
                runtimeNeedsSync = true;
            }

            ImGui.BeginDisabled(!snapshot.HasScene);
            ImGui.InputInt("Player life", ref runtimeLife);
            ImGui.InputFloat("Player X", ref runtimePositionX);
            ImGui.InputFloat("Player Y", ref runtimePositionY);
            if (ImGui.Button("Apply player override"))
            {
                string error;
                bool ok = RuntimeHost.OverridePlayer(runtimeLife, runtimePositionX, runtimePositionY, out error);
                runtimeOverrideMessage = ok
                    ? "Player override applied."
                    : "Player override failed: " + error;
                runtimeNeedsSync = true;
            }

            string[] statuses = { "Battle", "Talking", "GameOver" };
            if (ImGui.BeginCombo("Game status", string.IsNullOrEmpty(runtimeGameStatus) ? "(current)" : runtimeGameStatus))
            {
                for (int i = 0; i < statuses.Length; i++)
                {
                    bool selected = string.Equals(runtimeGameStatus, statuses[i], StringComparison.OrdinalIgnoreCase);
                    if (ImGui.Selectable(statuses[i], selected))
                    {
                        runtimeGameStatus = statuses[i];
                    }
                }
                ImGui.EndCombo();
            }
            if (ImGui.Button("Override game status"))
            {
                string error;
                bool ok = RuntimeHost.OverrideGameStatus(runtimeGameStatus, out error);
                runtimeOverrideMessage = ok
                    ? "Game status overridden to " + runtimeGameStatus + "."
                    : "Status override failed: " + error;
                runtimeNeedsSync = true;
            }
            ImGui.EndDisabled();
            if (!string.IsNullOrEmpty(runtimeOverrideMessage))
            {
                ImGui.TextWrapped(runtimeOverrideMessage);
            }

            ImGui.Separator();
            ImGui.Text("Load map into game (validated, replaces current screen)");
            ImGui.InputText("Map path (.ubm)", ref runtimeMapPath, MaxPathBytes);
            if (!string.IsNullOrEmpty(Controller.CurrentPath))
            {
                ImGui.SameLine();
                if (ImGui.SmallButton("Use editor map"))
                {
                    runtimeMapPath = Controller.CurrentPath;
                }
            }
            if (ImGui.BeginCombo("Available maps", string.IsNullOrEmpty(runtimeMapPath) ? "(select)" : runtimeMapPath))
            {
                for (int i = 0; i < runtimeMaps.Length; i++)
                {
                    if (ImGui.Selectable(runtimeMaps[i], runtimeMaps[i] == runtimeMapPath))
                    {
                        runtimeMapPath = runtimeMaps[i];
                    }
                }
                ImGui.EndCombo();
            }
            ImGui.SameLine();
            if (ImGui.Button("Refresh maps"))
            {
                runtimeMapsLoaded = false;
                RefreshRuntimeMaps();
            }
            if (ImGui.Button("Load map in game"))
            {
                string error;
                bool ok = RuntimeHost.LoadMap(runtimeMapPath, out error);
                if (ok)
                {
                    runtimeMapMessage = "Loaded map: " + runtimeMapPath;
                    runtimeNeedsSync = true;
                    runtimeSyncMapPath = true;
                    runtimeMapsLoaded = false;
                }
                else
                {
                    runtimeMapMessage = "Map load failed (current game state kept): " + error;
                }
            }
            if (!string.IsNullOrEmpty(runtimeMapMessage))
            {
                ImGui.TextWrapped(runtimeMapMessage);
            }
            ImGui.End();
        }

        private void SyncRuntimeFields(SceneRuntimeDebugSnapshot snapshot)
        {
            runtimeLife = snapshot.Life;
            runtimePositionX = snapshot.PositionX;
            runtimePositionY = snapshot.PositionY;
            runtimeDebugEnabled = snapshot.DebugEnabled;
            runtimeGameStatus = snapshot.GameStatus ?? "";
            if (runtimeSyncMapPath)
            {
                runtimeMapPath = string.IsNullOrEmpty(snapshot.MapPath) ? "maps/scenetest.ubm" : snapshot.MapPath;
                runtimeSyncMapPath = false;
            }
        }

        private void RefreshRuntimeMaps()
        {
            List<string> maps = new List<string>();
            if (RuntimeHost != null)
            {
                string[] hostMaps = RuntimeHost.ListAvailableMaps();
                if (hostMaps != null) maps.AddRange(hostMaps);
            }
            if (!string.IsNullOrEmpty(Controller.CurrentPath))
            {
                bool found = false;
                for (int i = 0; i < maps.Count; i++)
                {
                    if (string.Equals(maps[i], Controller.CurrentPath, StringComparison.OrdinalIgnoreCase))
                    {
                        found = true;
                        break;
                    }
                }
                if (!found) maps.Add(Controller.CurrentPath);
            }
            maps.Sort(StringComparer.OrdinalIgnoreCase);
            runtimeMaps = maps.ToArray();
            runtimeMapsLoaded = true;
        }

        private void DrawUnsavedConfirmation()
        {
            if (!ImGui.BeginPopupModal(UnsavedPopupId))
            {
                return;
            }
            ImGui.TextWrapped("The scene document has unsaved changes.");
            if (ImGui.Button("Cancel"))
            {
                pendingAction = PendingAction.None;
                popupRequested = false;
                ImGui.CloseCurrentPopup();
            }
            ImGui.SameLine();
            bool canSave = !Controller.HasValidationErrors
                && (!string.IsNullOrEmpty(Controller.CurrentPath) || !string.IsNullOrEmpty(savePath));
            ImGui.BeginDisabled(!canSave);
            if (ImGui.Button("Save and continue"))
            {
                SceneEditorSaveResult saved = string.IsNullOrEmpty(Controller.CurrentPath)
                    ? Controller.SaveAs(savePath)
                    : Controller.Save();
                if (saved.Status == SceneEditorSaveStatus.Success)
                {
                    CompletePendingAction();
                }
            }
            ImGui.EndDisabled();
            ImGui.SameLine();
            if (ImGui.Button("Discard and continue"))
            {
                CompletePendingAction();
            }
            if (!string.IsNullOrEmpty(Controller.StatusMessage))
            {
                ImGui.Separator();
                ImGui.TextWrapped(Controller.StatusMessage);
            }
            ImGui.EndPopup();
        }

        private void CompletePendingAction()
        {
            PendingAction action = pendingAction;
            string openPath = pendingOpenPath;
            pendingAction = PendingAction.None;
            pendingOpenPath = null;
            popupRequested = false;
            ImGui.CloseCurrentPopup();

            if (action == PendingAction.Close)
            {
                Visible = false;
            }
            else if (action == PendingAction.New)
            {
                Controller.NewDocument();
                savePath = "maps/editor-work.ubm";
                SyncNow();
            }
            else if (action == PendingAction.Open)
            {
                if (Controller.OpenDocument(openPath))
                {
                    savePath = Controller.CurrentPath ?? savePath;
                    SyncNow();
                }
            }
        }

        private void RequestNew()
        {
            if (!Controller.IsDirty)
            {
                Controller.NewDocument();
                savePath = "maps/editor-work.ubm";
                SyncNow();
                return;
            }
            pendingAction = PendingAction.New;
            pendingOpenPath = null;
            popupRequested = true;
        }

        private void RequestOpen(string path)
        {
            if (!Controller.IsDirty)
            {
                if (Controller.OpenDocument(path))
                {
                    savePath = Controller.CurrentPath ?? savePath;
                    SyncNow();
                }
                return;
            }
            pendingAction = PendingAction.Open;
            pendingOpenPath = path;
            popupRequested = true;
        }

        private void DrawModeAndFileControls()
        {
            if (ImGui.Button("Edit")) Controller.SetMode(SceneEditorMode.Edit);
            ImGui.SameLine();
            if (ImGui.Button("Preview"))
            {
                Controller.SetMode(SceneEditorMode.Preview);
                RefreshAssets();
            }
            ImGui.SameLine();
            ImGui.Text("Mode: " + Controller.Mode + (Controller.IsDirty ? " *modified*" : ""));

            if (Controller.Mode != SceneEditorMode.Edit) return;

            if (ImGui.Button("New")) RequestNew();
            ImGui.SameLine();
            if (ImGui.Button("Refresh assets")) RefreshAssets();

            ImGui.InputText("Open map (.ubm)", ref openPath, MaxPathBytes);
            ImGui.SameLine();
            if (ImGui.Button("Open")) RequestOpen(openPath);

            ImGui.InputText("Save As (.ubm)", ref savePath, MaxPathBytes);
            ImGui.SameLine();
            ImGui.BeginDisabled(Controller.HasValidationErrors);
            if (ImGui.Button("Save")) Controller.Save();
            ImGui.SameLine();
            if (ImGui.Button("Save As")) Controller.SaveAs(savePath);
            ImGui.EndDisabled();
            ImGui.SameLine();
            if (ImGui.Button("Reload"))
            {
                string reloadError;
                Controller.Reload(out reloadError);
                SyncNow();
            }
            ImGui.SameLine();
            ImGui.BeginDisabled(!Controller.Session.CanUndo);
            if (ImGui.Button("Undo"))
            {
                Controller.Undo();
                SyncNow();
            }
            ImGui.EndDisabled();
            ImGui.SameLine();
            ImGui.BeginDisabled(!Controller.Session.CanRedo);
            if (ImGui.Button("Redo"))
            {
                Controller.Redo();
                SyncNow();
            }
            ImGui.EndDisabled();
        }

        private void DrawEditControls()
        {
            SceneDocument doc = Controller.Session.Document;

            bool player = doc.Player;
            if (ImGui.Checkbox("player", ref player)) Commit(delegate(SceneDocument d) { d.Player = player; });

            ImGui.Separator();
            ImGui.Text("Background");
            ImGui.InputText("Background path", ref backgroundBuffer, MaxPathBytes);
            if (ImGui.IsItemDeactivatedAfterEdit())
            {
                string value = backgroundBuffer;
                Commit(delegate(SceneDocument d) { d.BackgroundPath = value; });
            }
            DrawAssetPicker("Background assets", ref backgroundBuffer, delegate(string value) { backgroundBuffer = value; });

            bool fx = doc.Fx;
            if (ImGui.Checkbox("FX / VHS (diagnostic placeholder)", ref fx)) Commit(delegate(SceneDocument d) { d.Fx = fx; });
            bool enemy = doc.EnemyFlag;
            if (ImGui.Checkbox("Enemy flag (diagnostic placeholder)", ref enemy)) Commit(delegate(SceneDocument d) { d.EnemyFlag = enemy; });
            bool beep = doc.BeepBgm;
            if (ImGui.Checkbox("beep_bgm (diagnostic / no loader)", ref beep)) Commit(delegate(SceneDocument d) { d.BeepBgm = beep; });
            ImGui.InputText("Beep path", ref beepBuffer, MaxPathBytes);
            if (ImGui.IsItemDeactivatedAfterEdit())
            {
                string value = beepBuffer;
                Commit(delegate(SceneDocument d) { d.BeepPath = value; });
            }
            DrawAssetPicker("Beep assets", ref beepBuffer, delegate(string value) { beepBuffer = value; });

            bool synth = doc.SynthBgm;
            if (ImGui.Checkbox("synth_bgm (modern FM; legacy stub)", ref synth)) Commit(delegate(SceneDocument d) { d.SynthBgm = synth; });
            ImGui.InputText("Synth clip path", ref synthBuffer, MaxPathBytes);
            if (ImGui.IsItemDeactivatedAfterEdit())
            {
                string value = synthBuffer;
                Commit(delegate(SceneDocument d) { d.SynthClipPath = value; });
            }
            DrawAssetPicker("Synth clip assets", ref synthBuffer, delegate(string value) { synthBuffer = value; });

            bool pcm = doc.PcmBgm;
            if (ImGui.Checkbox("pcm_bgm (no runtime)", ref pcm)) Commit(delegate(SceneDocument d) { d.PcmBgm = pcm; });

            ImGui.Separator();
            ImGui.Text("Enemies");
            DrawEnemies(doc);

            ImGui.Separator();
            ImGui.Text("Dialogue / script text");
            ImGui.InputTextMultiline("##text", ref textBuffer, MaxTextBytes, new Vector2(720, 180));
            if (ImGui.IsItemDeactivatedAfterEdit())
            {
                string value = textBuffer;
                Commit(delegate(SceneDocument d) { d.Text = value; });
            }
            if (ImGui.Button("Apply text fields"))
            {
                string bg = backgroundBuffer;
                string beepPath = beepBuffer;
                string synthPath = synthBuffer;
                string text = textBuffer;
                Commit(delegate(SceneDocument d)
                {
                    d.BackgroundPath = bg;
                    d.BeepPath = beepPath;
                    d.SynthClipPath = synthPath;
                    d.Text = text;
                });
            }
        }

        private void DrawEnemies(SceneDocument doc)
        {
            if (doc.Enemies == null)
            {
                ImGui.Text("enemylist: null (preserved as absent)");
                if (ImGui.Button("Create empty enemy list"))
                {
                    Commit(delegate(SceneDocument d) { d.Enemies = new List<SceneEnemyEntry>(); });
                }
                return;
            }

            ImGui.Text("enemylist: " + doc.Enemies.Count + " item(s)");
            for (int i = 0; i < doc.Enemies.Count; i++)
            {
                ImGui.Text("[" + i + "] " + doc.Enemies[i].Name);
                ImGui.SameLine();
                int removeIndex = i;
                if (ImGui.SmallButton("Remove##enemy" + i))
                {
                    Commit(delegate(SceneDocument d) { d.RemoveEnemyAt(removeIndex); });
                }
            }
            ImGui.InputText("New enemy entry", ref newEnemyBuffer, MaxEnemyBytes);
            ImGui.SameLine();
            if (ImGui.Button("Add enemy"))
            {
                string value = newEnemyBuffer;
                if (Controller.Edit(delegate(SceneDocument d)
                {
                    d.AddEnemy(value);
                }))
                {
                    newEnemyBuffer = "";
                    SyncFromDocument();
                }
            }
            ImGui.SameLine();
            if (ImGui.Button("Set enemy list to null"))
            {
                Commit(delegate(SceneDocument d) { d.Enemies = null; });
            }
        }

        private void DrawPreviewControls()
        {
            SceneDocument preview = Controller.PreviewDocument ?? Controller.Session.CreatePreviewSnapshot();
            ImGui.Text("Read-only preview snapshot (live gameplay paused while overlay is open)");
            ImGui.Text("Background preview: " + (string.IsNullOrEmpty(preview.BackgroundPath) ? "(none)" : preview.BackgroundPath));
            if (!string.IsNullOrEmpty(preview.BackgroundPath))
            {
                IntPtr previewTexture = PreviewTextureProvider == null
                    ? IntPtr.Zero
                    : PreviewTextureProvider(preview.BackgroundPath);
                if (previewTexture != IntPtr.Zero)
                {
                    ImGui.Image(previewTexture, new Vector2(320, 180));
                }
                else
                {
                    ImGui.TextDisabled("(background texture preview unavailable)");
                }
            }
            ImGui.Text("player=" + preview.Player + " FX=" + preview.Fx + " enemy=" + preview.EnemyFlag
                + " beep_bgm=" + preview.BeepBgm + " synth_bgm=" + preview.SynthBgm + " pcm_bgm=" + preview.PcmBgm);
            ImGui.Text("Enemies: " + (preview.Enemies == null ? "null" : preview.Enemies.Count.ToString()));
            ImGui.Text("Safe dialogue preview (script commands shown, never executed):");
            string previewText = SceneEditorController.BuildDialoguePreviewText(preview.Text);
            if (previewText.Length > 4000) previewText = previewText.Substring(0, 4000) + "\n... (truncated)";
            ImGui.TextWrapped(previewText);
        }

        private void DrawValidationAndStatus()
        {
            ImGui.Separator();
            if (Controller.HasValidationErrors)
            {
                ImGui.TextColored(new Vector4(1f, 0.3f, 0.3f, 1f), "Validation errors block Save/Save As:");
                for (int i = 0; i < Controller.ValidationErrors.Length; i++)
                {
                    ImGui.BulletText(Controller.ValidationErrors[i]);
                }
            }
            else
            {
                ImGui.TextColored(new Vector4(0.4f, 0.9f, 0.4f, 1f), "Validation OK");
            }
            if (!string.IsNullOrEmpty(Controller.StatusMessage)) ImGui.TextWrapped(Controller.StatusMessage);
            if (Controller.LastSaveResult != null && Controller.LastSaveResult.Status == SceneEditorSaveStatus.Success)
            {
                ImGui.Text("Backup: " + (Controller.LastSaveResult.BackupPath ?? "(new file, no backup)"));
            }
        }

        private void DrawAssetPicker(string label, ref string buffer, Action<string> setBuffer)
        {
            string preview = string.IsNullOrEmpty(buffer) ? "(none)" : buffer;
            if (!ImGui.BeginCombo(label, preview)) return;
            if (ImGui.Selectable("(none)", string.IsNullOrEmpty(buffer)))
            {
                setBuffer("");
                string value = "";
                Commit(delegate(SceneDocument d)
                {
                    if (label.StartsWith("Background", StringComparison.Ordinal)) d.BackgroundPath = value;
                    else if (label.StartsWith("Beep", StringComparison.Ordinal)) d.BeepPath = value;
                    else d.SynthClipPath = value;
                });
            }
            for (int i = 0; i < assets.Length; i++)
            {
                bool selected = assets[i] == buffer;
                if (ImGui.Selectable(assets[i], selected))
                {
                    string value = assets[i];
                    setBuffer(value);
                    Commit(delegate(SceneDocument d)
                    {
                        if (label.StartsWith("Background", StringComparison.Ordinal)) d.BackgroundPath = value;
                        else if (label.StartsWith("Beep", StringComparison.Ordinal)) d.BeepPath = value;
                        else d.SynthClipPath = value;
                    });
                }
            }
            ImGui.EndCombo();
        }

        private void Commit(Action<SceneDocument> change)
        {
            Controller.Edit(change);
            // The document instance may stay the same, but ensure buffers reflect validated values.
            if (!Controller.HasValidationErrors) SyncFromDocument();
        }

        private void SyncIfDocumentChanged()
        {
            if (!ReferenceEquals(syncedDocument, Controller.Session.Document))
            {
                SyncFromDocument();
            }
        }

        private void SyncNow()
        {
            SyncFromDocument();
        }

        private void SyncFromDocument()
        {
            SceneDocument doc = Controller.Session.Document;
            syncedDocument = doc;
            backgroundBuffer = doc.BackgroundPath ?? "";
            beepBuffer = doc.BeepPath ?? "";
            synthBuffer = doc.SynthClipPath ?? "";
            textBuffer = doc.Text ?? "";
        }

        private void RefreshAssets()
        {
            assets = Controller.ListContentAssets();
            assetsLoaded = true;
        }
    }
}
