using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

using Structures;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

using _4thof4th.Class;
using _4thof4th.GameStates;
using _4thof4th.Utils;
using _4thof4th.CharacterStructure;
using _4thof4th.BulletStructure;

namespace _4thof4th{
    class sceneLoader : GameState {
        private SceneMapDocument Scene = null;
        private List<Enemy> enemyList = null;
        private List<BulletEmisor> bulletList =null;
        private Player player = null;
        private SpriteFont font = null;
        private SpriteFont fontDOS = null;
        private Texture2D background = null;
        private Dialog s = null;
        private string map = null;
        private bool debug;
        private SceneMapLoadResult lastLoadResult = null;
        private string[] featureDiagnostics = new string[0];
        public string[] FeatureDiagnostics { get { return featureDiagnostics; } }

        internal string CurrentMapPath { get { return map ?? ""; } }
        internal bool DebugEnabled
        {
            get { return debug; }
            set { debug = value; }
        }
        internal string CurrentGameStatus { get { return inputmode.ToString(); } }
        internal int PlayerLife
        {
            get { return player != null ? player.life : 0; }
            set { if (player != null) player.life = Math.Max(0, value); }
        }
        internal float PlayerPositionX { get { return player != null ? player.getPos().X : 0f; } }
        internal float PlayerPositionY { get { return player != null ? player.getPos().Y : 0f; } }
        internal int EmitterCount { get { return bulletList != null ? bulletList.Count : 0; } }
        internal int EnemyBulletCount
        {
            get
            {
                if (bulletList == null) return 0;
                int total = 0;
                for (int i = 0; i < bulletList.Count; i++)
                {
                    List<BulletGeneric> bullets = bulletList[i].bulletsonDisplay;
                    if (bullets != null) total += bullets.Count;
                }
                return total;
            }
        }
        internal string EmitterBulletCounts
        {
            get
            {
                if (bulletList == null || bulletList.Count == 0) return "";
                StringBuilder counts = new StringBuilder();
                for (int i = 0; i < bulletList.Count; i++)
                {
                    if (i > 0) counts.Append(", ");
                    List<BulletGeneric> bullets = bulletList[i].bulletsonDisplay;
                    counts.Append(bullets != null ? bullets.Count : 0);
                }
                return counts.ToString();
            }
        }
        internal int PlayerBulletCount
        {
            get { return player != null && player.bullets != null ? player.bullets.Count : 0; }
        }
        public sceneLoader(String map, bool debug, GraphicsDevice graphicsdevice, GraphicsDeviceManager graphics) : base(graphicsdevice, graphics) {
            this.map = map;
            this.debug = debug;
        }
        private enum inputmodes { Loading, Talking, Battle, GameOver, Error }
        private inputmodes inputmode = inputmodes.Loading;
        internal SceneMapLoadResult LastLoadResult { get { return lastLoadResult; } }
        public SceneMapLoadResult load(string map) {
            SceneMapLoadResult result = SceneMapLoader.LoadFile(map);
            if (result.Succeeded)
            {
                Scene = result.Document;
                featureDiagnostics = FeatureSupport.GetUnsupportedMapDiagnostics(
                    Scene, NeoRetroAudioEngine.GetHostCapabilities());
            }
            else
            {
                Scene = null;
                featureDiagnostics = new string[0];
            }
            return result;
        }

        internal bool SetPlayerOverrides(int life, float x, float y, out string error)
        {
            error = null;
            if (inputmode == inputmodes.Loading || player == null)
            {
                error = "No active player in the current scene.";
                return false;
            }
            player.life = Math.Max(0, life);
            player.SetPosition(new Vector2(x, y));
            return true;
        }

        internal bool TryOverrideGameStatus(string status, out string error)
        {
            error = null;
            if (inputmode == inputmodes.Loading || player == null)
            {
                error = "No active scene is ready for a status override.";
                return false;
            }
            if (string.Equals(status, "Battle", StringComparison.OrdinalIgnoreCase))
            {
                inputmode = inputmodes.Battle;
                return true;
            }
            if (string.Equals(status, "Talking", StringComparison.OrdinalIgnoreCase))
            {
                if (s == null)
                {
                    error = "The current scene has no dialogue to enter Talking state.";
                    return false;
                }
                inputmode = inputmodes.Talking;
                return true;
            }
            if (string.Equals(status, "GameOver", StringComparison.OrdinalIgnoreCase))
            {
                inputmode = inputmodes.GameOver;
                return true;
            }
            error = "Unsupported game status override: " + (status ?? "(null)");
            return false;
        }

        internal static bool TryReplaceScreenWithMap(
            string mapPath,
            bool debugEnabled,
            GraphicsDevice graphicsDevice,
            GraphicsDeviceManager graphics,
            out string error)
        {
            error = null;
            SceneMapLoadResult validation = SceneMapLoader.LoadFile(mapPath);
            if (!validation.Succeeded)
            {
                error = validation.ErrorMessage ?? validation.Status.ToString();
                return false;
            }
            try
            {
                GameStateManager.Instance.ChangeScreen(
                    new sceneLoader(mapPath, debugEnabled, graphicsDevice, graphics));
                return true;
            }
            catch (Exception ex)
            {
                error = "Map load failed: " + ex.Message;
                return false;
            }
        }

        public override void Initialize() {
            bulletList = new List<BulletEmisor>();
            inputmode = inputmodes.Loading;
            ClearActiveScene();
        }

        public override void LoadContent(ContentManager content){
            ClearActiveScene();
            font = null;
            fontDOS = null;
            lastLoadResult = null;

            try
            {
                font = content.Load<SpriteFont>("Fonts/debug");
                fontDOS = content.Load<SpriteFont>("Fonts/FontDOS");
            }
            catch (ContentLoadException)
            {
                font = null;
                fontDOS = null;
                EnterErrorState("Ha ocurrido un error a la hora de cargar el contenido del mapa, pulsa Z para volver");
                return;
            }

            SceneMapLoadResult result = load(map);
            lastLoadResult = result;
            if (!result.Succeeded)
            {
                EnterErrorState(BuildLoadErrorText(result));
                return;
            }

            try
            {
                if (Scene.Scene.Player)
                {
                    player = new Player(@"Sprites/characters/player", content.Load<Texture2D>(@"Sprites/misc/scircle"), content, mainFrame);
                }
                else
                {
                    EnterErrorState("Ha ocurrido un error: el mapa no contiene jugador, pulsa Z para volver");
                    return;
                }

                if (Scene.Scene.Enemy) { }
                if (Scene.Scene.Text != null) { s = new Dialog(graphicsDevice, Scene.Scene.Text); }
                bulletList.Add(new BulletEmisor(new Vector2(128, 32), content, mainFrame));
                bulletList.Add(new BulletEmisor(new Vector2(1120, 32), content, mainFrame));
                if (Scene.Scene.Bgpath != "") background = content.Load<Texture2D>(@Scene.Scene.Bgpath);//mainFrame.Y += 100;
            }
            catch (ContentLoadException)
            {
                EnterErrorState("Ha ocurrido un error a la hora de cargar el contenido del mapa, pulsa Z para volver");
                return;
            }

            StartSceneSynthMusic(content);
            inputmode = s != null ? inputmodes.Talking : inputmodes.Battle;
        }

        private void StartSceneSynthMusic(ContentManager content)
        {
            if (Scene == null || !Scene.Scene.Synth_bgm) return;
            string contentRoot = content != null && !string.IsNullOrEmpty(content.RootDirectory)
                ? content.RootDirectory
                : "Content";
            FmClip clip;
            string error;
            if (!FmClipAssetLoader.TryLoadFile(contentRoot, Scene.SynthClipPath, out clip, out error))
            {
                AppendFeatureDiagnostic("synth_bgm clip unavailable: " + error);
                return;
            }
            if (!NeoRetroAudioEngine.GetHostCapabilities().FmSynthAvailable)
            {
                return;
            }
            NeoRetroAudioEngine.synthengine(clip);
        }

        private void AppendFeatureDiagnostic(string message)
        {
            string[] next = new string[featureDiagnostics.Length + 1];
            for (int i = 0; i < featureDiagnostics.Length; i++)
            {
                next[i] = featureDiagnostics[i];
            }
            next[featureDiagnostics.Length] = message;
            featureDiagnostics = next;
        }

        private static string BuildLoadErrorText(SceneMapLoadResult result) {
            string reason;
            switch (result.Status)
            {
                case SceneMapLoadStatus.MissingMap: reason = "no se ha encontrado el archivo"; break;
                case SceneMapLoadStatus.UnreadableMap: reason = "no se ha podido leer el archivo"; break;
                case SceneMapLoadStatus.UnsupportedMapVersion: reason = "version no soportada"; break;
                case SceneMapLoadStatus.InvalidPath: reason = "ruta no valida"; break;
                case SceneMapLoadStatus.InvalidMap: reason = "formato no valido"; break;
                default: reason = "error desconocido"; break;
            }
            return "Ha ocurrido un error a la hora de cargar el mapa (" + reason + "), pulsa Z para volver";
        }

        private void ClearActiveScene() {
            Scene = null;
            featureDiagnostics = new string[0];
            enemyList = null;
            player = null;
            background = null;
            if (s != null) { s.Dispose(); s = null; }
            if (bulletList != null) bulletList.Clear();
        }

        private void EnterErrorState(string message) {
            ClearActiveScene();
            inputmode = inputmodes.Error;
            s = new Dialog(graphicsDevice, message);
        }

        private void ReturnToMenu() {
            ClearActiveScene();
            GameStateManager.Instance.ChangeScreen(new Menu(graphicsDevice, graphics));
        }

        public override void UnloadContent(){
            ClearActiveScene();
        }

        public override void Dispose(){
            ClearActiveScene();
            base.Dispose();
        }

        public override void Update(GameTime gameTime)
        {
            if (inputmode == inputmodes.Loading)
            {
                return;
            }

            if (inputmode == inputmodes.Error)
            {
                if (s == null)
                {
                    ReturnToMenu();
                    return;
                }
                if (s.Update(gameTime, Keyboard.GetState()))
                {
                    ReturnToMenu();
                }
                return;
            }

            if (player != null) { player.Update(gameTime, debug); }

            if (enemyList != null && enemyList.Count != 0){
                enemyList.ForEach(delegate (Enemy s){
                    //utils.IntersectPixels(player.getBoxZone(), player.getTextureData(), s.getBoxZone(), s.getTextureData());
                });
            }
            switch (inputmode)
            {
                case inputmodes.Battle:
                    if (player == null)
                    {
                        EnterErrorState("Ha ocurrido un error: no hay jugador, pulsa Z para volver");
                        break;
                    }
                    UpdateBattle(gameTime);
                    // if (Keyboard.GetState().IsKeyDown(Keys.Enter)) inputmode = inputmodes.Menu; 
                    break;
                case inputmodes.Talking:
                    if (s == null)
                    {
                        if (player != null) inputmode = inputmodes.Battle;
                        break;
                    }
                    if (s.Update(gameTime, Keyboard.GetState())) inputmode = inputmodes.Battle;
                    break;
                case inputmodes.GameOver:
                    if (player == null)
                    {
                        EnterErrorState("Ha ocurrido un error: no hay jugador, pulsa Z para volver");
                        break;
                    }
                    if (Keyboard.GetState().IsKeyDown(Keys.Z)) { player.life = 4; inputmode = inputmodes.Battle; }
                    else if (Keyboard.GetState().IsKeyDown(Keys.X)) { ReturnToMenu(); return; }
                    break;
            }
            if (player != null && player.life <= 0) inputmode = inputmodes.GameOver;
        }

        protected override void OnViewportChanged(Rectangle frame)
        {
            base.OnViewportChanged(frame);
            if (player != null) player.UpdateViewport(frame);
        }

        private void UpdateBattle(GameTime gameTime)
        {
            int emitterCount = bulletList.Count;
            List<bool> removeEmitters = new List<bool>(emitterCount);
            List<List<bool>> removeEmitterBullets = new List<List<bool>>(emitterCount);

            // Update phase: every existing emitter and projectile updates exactly once.
            for (int i = 0; i < emitterCount; i++)
            {
                BulletEmisor emitter = bulletList[i];
                emitter.Update(gameTime, debug);
                removeEmitters.Add(false);

                List<BulletGeneric> bullets = emitter.bulletsonDisplay;
                List<bool> bulletRemovals = new List<bool>(bullets.Count);
                for (int j = 0; j < bullets.Count; j++)
                {
                    bullets[j].Update(player.getPos(), emitter.getPos(), gameTime);
                    bulletRemovals.Add(false);
                }
                removeEmitterBullets.Add(bulletRemovals);
            }

            // Collision/expiry phase: only mark removals; collections stay stable.
            for (int i = 0; i < emitterCount; i++)
            {
                BulletEmisor emitter = bulletList[i];
                if (utils.Isoutofscreen(emitter.getPos(), mainFrame))
                {
                    removeEmitters[i] = true;
                }

                List<BulletGeneric> bullets = emitter.bulletsonDisplay;
                for (int j = 0; j < bullets.Count; j++)
                {
                    BulletGeneric bullet = bullets[j];
                    if (utils.charactervsbullets(player, bullet))
                    {
                        player.life--;
                        removeEmitterBullets[i][j] = true;
                    }
                    else if (utils.Isoutofscreen(bullet.getpos(), mainFrame))
                    {
                        removeEmitterBullets[i][j] = true;
                    }
                }
            }

            int playerBulletCount = player.bullets.Count;
            List<bool> removePlayerBullets = new List<bool>(playerBulletCount);
            for (int i = 0; i < playerBulletCount; i++)
            {
                removePlayerBullets.Add(false);
            }

            for (int i = 0; i < playerBulletCount; i++)
            {
                PlayerBullet bullet = player.bullets[i];
                for (int j = 0; j < emitterCount; j++)
                {
                    if (removeEmitters[j]) continue;
                    if (utils.charactervsbullets(bulletList[j], bullet))
                    {
                        removeEmitters[j] = true;
                        break;
                    }
                }
                if (utils.Isoutofscreen(bullet.getpos(), mainFrame))
                {
                    removePlayerBullets[i] = true;
                }
            }

            // Removal phase: apply from the end so earlier indices remain valid.
            for (int i = emitterCount - 1; i >= 0; i--)
            {
                if (removeEmitters[i])
                {
                    bulletList.RemoveAt(i);
                    continue;
                }

                List<BulletGeneric> bullets = bulletList[i].bulletsonDisplay;
                List<bool> bulletRemovals = removeEmitterBullets[i];
                for (int j = bullets.Count - 1; j >= 0; j--)
                {
                    if (bulletRemovals[j]) bullets.RemoveAt(j);
                }
            }
            for (int i = playerBulletCount - 1; i >= 0; i--)
            {
                if (removePlayerBullets[i]) player.bullets.RemoveAt(i);
            }
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (inputmode == inputmodes.Loading)
            {
                graphicsDevice.Clear(Color.CornflowerBlue);
                return;
            }

            if (inputmode == inputmodes.Error)
            {
                graphicsDevice.Clear(Color.CornflowerBlue);
                spriteBatch.Begin();
                if (s != null && font != null)
                {
                    s.Draw(new Vector2(400, 400), spriteBatch, font);
                }
                spriteBatch.End();
                return;
            }

            if (inputmode != inputmodes.GameOver)
            {
                graphicsDevice.Clear(Color.CornflowerBlue);

                spriteBatch.Begin();
                // FONDO; NO DEBE HABER NADA ANTES
                if (background != null) { spriteBatch.Draw(background, mainFrame, Color.White); }
                // AQUI EMPIEZAS A DIBUJAR COSAS
                if (player != null) { player.Draw(spriteBatch); }

                if (inputmode == inputmodes.Talking && s != null) s.Draw(new Vector2(400, 400), spriteBatch, font);

                bulletList.ForEach(delegate (BulletEmisor s)
                {
                    s.Draw(spriteBatch);
#if !USAGI_TOOLS
                    if (debug) spriteBatch.DrawString(font, s.bulletsonDisplay.Count.ToString(), new Vector2(s.getPos().X + 10, 120), Color.White);
#endif
                    s.bulletsonDisplay.ForEach(delegate (BulletGeneric bulletg)
                    {
                        bulletg.Draw(spriteBatch);
                    });
                });

#if !USAGI_TOOLS
                if (debug && player != null){
                    spriteBatch.DrawString(font,
                      "Life: "+player.life+
                     "X: " + player.getPos().X +
                    "\nY: " + player.getPos().Y +
                    "\nWidth: " + graphicsDevice.Viewport.Width +
                    "\nHeight:" + graphicsDevice.Viewport.Height +
                    "\nGamestate:" + inputmode.ToString(), new Vector2(50, 50), Color.White);
                }
#endif
                if (featureDiagnostics.Length > 0 && fontDOS != null){
                    spriteBatch.DrawString(fontDOS, featureDiagnostics[0],
                        new Vector2(mainFrame.Left + 10, mainFrame.Bottom - 30), Color.Yellow);
                }
                // TODO: Add your drawing code here
                spriteBatch.End();
            }
            else {
                graphicsDevice.Clear(Color.Black);
                spriteBatch.Begin();
                spriteBatch.DrawString(fontDOS, "GAME OVER", new Vector2(mainFrame.Left + 40, mainFrame.Top + 40), Color.White);
                spriteBatch.DrawString(fontDOS, "Z: Reintentar  X: Menu", new Vector2(mainFrame.Left + 40, mainFrame.Top + 70), Color.White);
                spriteBatch.End();
            }
        }
    }
}