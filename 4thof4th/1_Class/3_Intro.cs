using System;
using System.Text;
using _4thof4th.GameStates;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using _4thof4th.Utils;

namespace _4thof4th.Class
{
    class Intro : GameState
    {
        internal const float Phase0Duration = 3f;
        internal const float ClockSweepDuration = 2f;
        internal const float Phase2Duration = 0.25f;
        internal const float BootLineDelay = 0.4f;
        internal const float MemoryDuration = 1.5f;
        internal const float BootPostDelay = 0.5f;
        internal const float LoaderLineDelay = 1f;
        internal const float LoaderHoldDuration = 5f;
        internal const float CreditDuration = 2f;
        internal const float SpinnerFps = 8f;
        private const int ClockTarget = 4096;

        private char[] loading = { '-', '\u005C', '|', '/' };
        private int cont = 0;
        private int[] mb;
        private int ver;
        private int ver_min;
        private StringBuilder s;
        private StringBuilder biosText;
        private string[] tmp;
        private string[] SysInfo;
        private string[] credits;
        private Color colorbgRuntime;
        private Color colorfontRuntime;
        private SpriteFont fontRuntime;
        private SpriteFont fontdebug;
        private SpriteFont DOSfont;
        private SpriteFont kawaiifont;

        private int phase1StartClock;
        private int biosLineIndex;
        private int tmpLineIndex;
        private int creditIndex;
        private int memoryMegabytesShown;
        private bool memoryDone;
        private float phaseElapsed;
        private bool transitioned;

        //Effect Aberration;

        Texture2D player;

        //FX:VHS
        //phase0=title delay and warm-up
        //phase1=clock sweep
        //phase2=glitch beat
        //phase3=Bios POST
        //phase4=OpenBSD Loader
        //phase5=credits then load scene
        enum Phases { phase0, phase1, phase2, phase3, phase4, phase5 };
        Phases phase;

        private readonly Func<GameState> finalScreenFactory;

        public Intro(GraphicsDevice graphicsdevice, GraphicsDeviceManager graphics)
            : this(graphicsdevice, graphics, delegate
            {
                return new sceneLoader(GamePaths.MapPath("scenetest.ubm"), false, graphicsdevice, graphics);
            })
        {
        }

        internal Intro(
            GraphicsDevice graphicsdevice,
            GraphicsDeviceManager graphics,
            Func<GameState> finalScreenFactory)
            : base(graphicsdevice, graphics)
        {
            if (finalScreenFactory == null) throw new ArgumentNullException("finalScreenFactory");
            this.finalScreenFactory = finalScreenFactory;
        }

        public override void Initialize()
        {
            s = new StringBuilder();
            biosText = new StringBuilder();
            SystemInfoLoadResult systemInfoResult = neio.GetSystemInfo();
            IntroSystemInfo introSystemInfo = IntroSystemInfoFormatter.Format(systemInfoResult.Info);
            SysInfo = introSystemInfo.BootLines;
            ver = introSystemInfo.ClockValue;
            ver_min = introSystemInfo.RecommendedClockValue;
            mb = new int[] { 0, introSystemInfo.MemoryMegabytes };
            tmp = new string[] { "/boot/kernel/kernel", " text=", "0xEA43C0", " data=", "0xE0E38+0xC72F0", " syms=", "[0x4+0xDE570+0x4+0x5E51C]", "\nBooting..." };
            credits = new String[] { "_4thof4th", " Un Juego de Gabriel Bustillo del Cuvillo", "Realizado con Usagi Engine\nDesarrollado por Gabriel Bustillo del Cuvillo",
            "Musica, Codigo, y mucho más por Gabriel Bustillo del Cuvillo", "Ilustrado por Carlos Ruiz Santiago para _4thof4th " };
            transitioned = false;
            phase = Phases.phase0;
            phaseElapsed = 0f;
            ApplyVisualsForPhase();
        }

        public override void LoadContent(ContentManager content)
        {
            fontdebug = content.Load<SpriteFont>("Fonts/debug");
            kawaiifont = content.Load<SpriteFont>("Fonts/KTEGAKI");
            DOSfont = content.Load<SpriteFont>("Fonts/FontDOS");
            player = content.Load<Texture2D>(@"Sprites/characters/player");
            ApplyVisualsForPhase();
        }

        public override void Update(GameTime gameTime)
        {
            if (transitioned) return;

            float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (float.IsNaN(elapsed) || elapsed < 0f) elapsed = 0f;

            if (Keyboard.GetState().IsKeyDown(Keys.Enter))
            {
                AdvancePhase();
                return;
            }

            phaseElapsed += elapsed;
            switch (phase)
            {
                case Phases.phase0:
                    if (phaseElapsed >= Phase0Duration) AdvancePhase();
                    break;

                case Phases.phase1:
                    UpdatePhase1();
                    break;

                case Phases.phase2:
                    if (phaseElapsed >= Phase2Duration) AdvancePhase();
                    break;

                case Phases.phase3:
                    UpdatePhase3();
                    break;

                case Phases.phase4:
                    UpdatePhase4();
                    break;

                case Phases.phase5:
                    UpdatePhase5();
                    break;
            }
        }

        private void UpdatePhase1()
        {
            if (phase1StartClock >= ClockTarget || phaseElapsed >= ClockSweepDuration)
            {
                ver = ClockTarget;
                AdvancePhase();
                return;
            }

            float progress = phaseElapsed / ClockSweepDuration;
            if (progress < 0f) progress = 0f;
            if (progress > 1f) progress = 1f;
            int span = ClockTarget - phase1StartClock;
            int value = phase1StartClock + (int)(span * progress);
            ver = Math.Min(ClockTarget, value);
        }

        private void UpdatePhase3()
        {
            float lineDuration = (SysInfo == null ? 0 : SysInfo.Length) * BootLineDelay;
            int dueLines = Math.Min(
                SysInfo == null ? 0 : SysInfo.Length,
                (int)(phaseElapsed / BootLineDelay));

            while (biosLineIndex < dueLines)
            {
                biosText.Append(SysInfo[biosLineIndex]);
                biosLineIndex++;
            }

            float memoryElapsed = phaseElapsed - lineDuration;
            if (memoryElapsed < 0f) memoryElapsed = 0f;
            int memoryTarget = mb == null ? 0 : mb[1];
            float memoryProgress = MemoryDuration <= 0f ? 1f : memoryElapsed / MemoryDuration;
            if (memoryProgress < 0f) memoryProgress = 0f;
            if (memoryProgress > 1f) memoryProgress = 1f;
            memoryDone = memoryProgress >= 1f;
            memoryMegabytesShown = memoryDone
                ? memoryTarget
                : (memoryTarget <= 0 ? 0 : Math.Min(memoryTarget, (int)(memoryTarget * memoryProgress)));

            s.Clear();
            s.Append(biosText);
            s.Append(memoryMegabytesShown);
            if (memoryDone) s.Append(" OK");

            if (phaseElapsed >= lineDuration + MemoryDuration + BootPostDelay)
            {
                AdvancePhase();
            }
        }

        private void UpdatePhase4()
        {
            float lineDuration = (tmp == null ? 0 : tmp.Length) * LoaderLineDelay;
            int dueLines = Math.Min(
                tmp == null ? 0 : tmp.Length,
                (int)(phaseElapsed / LoaderLineDelay));

            while (tmpLineIndex < dueLines)
            {
                s.Append(tmp[tmpLineIndex]);
                tmpLineIndex++;
            }

            cont = loading.Length == 0 ? 0 : ((int)(phaseElapsed * SpinnerFps)) % loading.Length;

            if (phaseElapsed >= lineDuration + LoaderHoldDuration)
            {
                AdvancePhase();
            }
        }

        private void UpdatePhase5()
        {
            if (credits == null || credits.Length == 0)
            {
                CompleteIntro();
                return;
            }

            float totalDuration = credits.Length * CreditDuration;
            if (phaseElapsed >= totalDuration)
            {
                CompleteIntro();
                return;
            }

            int index = (int)(phaseElapsed / CreditDuration);
            if (index < 0) index = 0;
            if (index >= credits.Length) index = credits.Length - 1;
            if (index != creditIndex)
            {
                creditIndex = index;
                s.Clear();
                s.Append(credits[creditIndex]);
            }
        }

        private void AdvancePhase()
        {
            switch (phase)
            {
                case Phases.phase0: EnterPhase(Phases.phase1); break;
                case Phases.phase1: EnterPhase(Phases.phase2); break;
                case Phases.phase2: EnterPhase(Phases.phase3); break;
                case Phases.phase3: EnterPhase(Phases.phase4); break;
                case Phases.phase4: EnterPhase(Phases.phase5); break;
                case Phases.phase5: CompleteIntro(); break;
            }
        }

        private void EnterPhase(Phases nextPhase)
        {
            phase = nextPhase;
            phaseElapsed = 0f;
            ApplyVisualsForPhase();

            switch (nextPhase)
            {
                case Phases.phase0:
                    break;
                case Phases.phase1:
                    phase1StartClock = Math.Min(ClockTarget, ver);
                    ver = phase1StartClock;
                    break;
                case Phases.phase2:
                    break;
                case Phases.phase3:
                    biosText.Length = 0;
                    s.Clear();
                    biosLineIndex = 0;
                    memoryMegabytesShown = 0;
                    memoryDone = false;
                    NeoRetroAudioEngine.beeperengine(new int[,] { {98,500},{130,1000},{130,200}, { 130, 200 },{ 146, 200 },{155,200}, {130,200 } });
                    break;
                case Phases.phase4:
                    s.Clear();
                    tmpLineIndex = 0;
                    cont = 0;
                    break;
                case Phases.phase5:
                    creditIndex = 0;
                    s.Clear();
                    if (credits != null && credits.Length > 0) s.Append(credits[0]);
                    break;
            }
        }

        private void CompleteIntro()
        {
            if (transitioned) return;
            transitioned = true;
            GameStateManager.Instance.ChangeScreen(finalScreenFactory());
        }

        private void ApplyVisualsForPhase()
        {
            switch (phase)
            {
                case Phases.phase0:
                    fontRuntime = kawaiifont;
                    colorbgRuntime = new Color(253, 172, 62);
                    colorfontRuntime = new Color(253, 220, 159);
                    break;
                case Phases.phase1:
                    fontRuntime = fontdebug;
                    colorbgRuntime = Color.Black;
                    colorfontRuntime = Color.Red;
                    break;
                case Phases.phase2:
                    fontRuntime = DOSfont;
                    colorbgRuntime = Color.Black;
                    colorfontRuntime = Color.White;
                    break;
                case Phases.phase3:
                case Phases.phase4:
                case Phases.phase5:
                    fontRuntime = DOSfont;
                    colorbgRuntime = Color.Black;
                    colorfontRuntime = Color.White;
                    break;
            }
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            graphicsDevice.Clear(colorbgRuntime);
            spriteBatch.Begin();

            switch (phase)
            {
                case Phases.phase0:
                case Phases.phase1:
                    spriteBatch.DrawString(fontRuntime, "Frecuencia de Reloj recomendada: " + ver_min.ToString().Insert(1, ".") + "Ghz", new Vector2(400, 200), colorfontRuntime);
                    if (ver < 400)
                    {
                        spriteBatch.DrawString(fontRuntime, "La Frequencia de reloj que actualmente tiene es:" + ver.ToString().Insert(1, ".0") + "Ghz", new Vector2(400, 400), colorfontRuntime);
                    }
                    else
                    {
                        spriteBatch.DrawString(fontRuntime, "La Frequencia de reloj que actualmente tiene es:" + ver.ToString("X").Insert(1, ".") + "Ghz", new Vector2(400, 400), colorfontRuntime);
                    }
                    break;
                case Phases.phase2:
                    break;
                case Phases.phase3:
                    spriteBatch.DrawString(fontRuntime, s.ToString(), new Vector2(mainFrame.Left, mainFrame.Top), colorfontRuntime);
                    break;
                case Phases.phase4:
                    spriteBatch.DrawString(fontRuntime, s.ToString() + loading[cont].ToString(), new Vector2(mainFrame.Left, mainFrame.Top), colorfontRuntime);
                    break;
                case Phases.phase5:
                    spriteBatch.DrawString(fontRuntime, s.ToString(), new Vector2(mainFrame.Left, mainFrame.Top), colorfontRuntime);
                    break;
            }
            spriteBatch.End();
        }

        public override void UnloadContent()
        {
        }
    }
}
