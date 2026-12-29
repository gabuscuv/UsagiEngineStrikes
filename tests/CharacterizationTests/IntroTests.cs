using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using _4thof4th;
using _4thof4th.Class;
using _4thof4th.GameStates;

namespace CharacterizationTests
{
    internal sealed class IntroTransitionState : GameState
    {
        public static int CreateCount;
        public static IntroTransitionState Last;
        public int InitializeCount;
        public int LoadContentCount;

        public IntroTransitionState()
            : base(new GraphicsDevice(), new GraphicsDeviceManager())
        {
            CreateCount++;
            Last = this;
        }

        public static void Reset()
        {
            CreateCount = 0;
            Last = null;
        }

        public override void Initialize()
        {
            InitializeCount++;
        }

        public override void LoadContent(ContentManager content)
        {
            LoadContentCount++;
        }

        public override void UnloadContent()
        {
        }

        public override void Update(GameTime gameTime)
        {
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
        }
    }

    internal static class IntroTests
    {
        public static void Register(List<KeyValuePair<string, Action>> tests)
        {
            tests.AddTest("Intro_starts_at_phase0_and_transitions_in_order_with_single_final_screen", StartsAtPhase0AndTransitionsInOrder);
            tests.AddTest("Intro_bios_and_loader_use_their_own_array_lengths_and_consume_entries_once", BiosAndLoaderUseOwnLengths);
            tests.AddTest("Intro_handles_zero_length_boot_loader_and_credit_arrays", HandlesZeroLengthArrays);
            tests.AddTest("Intro_uses_elapsed_time_for_phase_progress", UsesElapsedTimeProgress);
            tests.AddTest("Intro_enter_skips_one_phase_per_update_and_transitions_once", EnterSkipAdvancesOnePhase);
            tests.AddTest("Intro_credits_show_each_entry_for_duration_then_transition", CreditsShowEachEntry);
        }

        private static void ResetManager()
        {
            FieldInfo instanceField = typeof(GameStateManager).GetField(
                "instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(instanceField, "GameStateManager.instance field");
            instanceField.SetValue(null, null);
        }

        private static T GetPrivateField<T>(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(
                name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, "Expected private field " + name);
            return (T)field.GetValue(target);
        }

        private static void SetPrivateField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(
                name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, "Expected private field " + name);
            field.SetValue(target, value);
        }

        private static string Phase(Intro intro)
        {
            return GetPrivateField<object>(intro, "phase").ToString();
        }

        private static string ScreenText(Intro intro)
        {
            return ((StringBuilder)GetPrivateField<object>(intro, "s")).ToString();
        }

        private static bool Transitioned(Intro intro)
        {
            return GetPrivateField<bool>(intro, "transitioned");
        }

        private static GameTime Time(float seconds)
        {
            return new GameTime(TimeSpan.FromSeconds(seconds));
        }

        private static Intro CreateIntro(ContentManager content)
        {
            TestEnvironment.Reset();
            ResetManager();
            IntroTransitionState.Reset();
            Keyboard.Current = new KeyboardState();
            GameStateManager.Instance.SetContent(content);
            Intro intro = new Intro(
                new GraphicsDevice(),
                new GraphicsDeviceManager(),
                delegate { return new IntroTransitionState(); });
            intro.Initialize();
            intro.LoadContent(content);
            return intro;
        }

        private static void DriveToPhase(Intro intro, string targetPhase)
        {
            Keyboard.Current = new KeyboardState();
            for (int i = 0; i < 20; i++)
            {
                if (Phase(intro) == targetPhase) return;
                intro.Update(Time(1000f));
            }
            Assert.Equal(targetPhase, Phase(intro), "Did not reach phase");
        }

        private static int CountOccurrences(string text, string value)
        {
            int count = 0;
            int index = 0;
            while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += value.Length;
            }
            return count;
        }

        private static void StartsAtPhase0AndTransitionsInOrder()
        {
            ContentManager content = new ContentManager();
            Intro intro = CreateIntro(content);
            Assert.Equal("phase0", Phase(intro));
            Assert.False(Transitioned(intro));

            intro.Update(Time(Intro.Phase0Duration - 0.1f));
            Assert.Equal("phase0", Phase(intro));
            intro.Update(Time(0.2f));
            Assert.Equal("phase1", Phase(intro));

            intro.Update(Time(Intro.ClockSweepDuration + 0.1f));
            Assert.Equal("phase2", Phase(intro));

            intro.Update(Time(Intro.Phase2Duration + 0.1f));
            Assert.Equal("phase3", Phase(intro));
            Assert.Equal(1, NeoRetroAudioEngine.BeepSheets.Count);

            intro.Update(Time(1000f));
            Assert.Equal("phase4", Phase(intro));
            intro.Update(Time(1000f));
            Assert.Equal("phase5", Phase(intro));

            string[] credits = GetPrivateField<string[]>(intro, "credits");
            Assert.True(credits.Length > 0);
            Assert.Equal(credits[0], ScreenText(intro));

            intro.Update(Time(1000f));
            Assert.True(Transitioned(intro));
            Assert.Equal(1, IntroTransitionState.CreateCount);
            Assert.NotNull(IntroTransitionState.Last);
            Assert.Equal(1, IntroTransitionState.Last.InitializeCount);
            Assert.Equal(1, IntroTransitionState.Last.LoadContentCount);

            int initialized = IntroTransitionState.Last.InitializeCount;
            intro.Update(Time(1000f));
            intro.Update(Time(0f));
            Assert.Equal(1, IntroTransitionState.CreateCount);
            Assert.Equal(initialized, IntroTransitionState.Last.InitializeCount);
        }

        private static void BiosAndLoaderUseOwnLengths()
        {
            ContentManager content = new ContentManager();
            Intro intro = CreateIntro(content);
            DriveToPhase(intro, "phase3");
            Assert.Equal(1, NeoRetroAudioEngine.BeepSheets.Count);

            string[] shortBoot = new string[] { "LINE-ONE\n", "LINE-TWO\n" };
            SetPrivateField(intro, "SysInfo", shortBoot);
            SetPrivateField(intro, "mb", new int[] { 0, 100 });

            float total = shortBoot.Length * Intro.BootLineDelay
                + Intro.MemoryDuration + Intro.BootPostDelay;
            intro.Update(Time(total - 0.1f));
            Assert.Equal("phase3", Phase(intro));
            string biosScreen = ScreenText(intro);
            Assert.Equal(1, CountOccurrences(biosScreen, "LINE-ONE\n"));
            Assert.Equal(1, CountOccurrences(biosScreen, "LINE-TWO\n"));
            Assert.Contains("100 OK", biosScreen);

            intro.Update(Time(0.2f));
            Assert.Equal("phase4", Phase(intro));
            Assert.Equal(2, GetPrivateField<int>(intro, "biosLineIndex"));

            string[] tmp = GetPrivateField<string[]>(intro, "tmp");
            Assert.Equal(8, tmp.Length);
            intro.Update(Time(Intro.LoaderLineDelay + 0.01f));
            Assert.Equal(1, GetPrivateField<int>(intro, "tmpLineIndex"));
            intro.Update(Time(1000f));
            Assert.Equal("phase5", Phase(intro));
            Assert.Equal(tmp.Length, GetPrivateField<int>(intro, "tmpLineIndex"));
        }

        private static void HandlesZeroLengthArrays()
        {
            ContentManager content = new ContentManager();
            Intro intro = CreateIntro(content);
            SetPrivateField(intro, "SysInfo", new string[0]);
            SetPrivateField(intro, "tmp", new string[0]);
            SetPrivateField(intro, "credits", new string[0]);
            SetPrivateField(intro, "mb", new int[] { 0, 0 });

            intro.Update(Time(1000f));
            Assert.Equal("phase1", Phase(intro));
            intro.Update(Time(1000f));
            Assert.Equal("phase2", Phase(intro));
            intro.Update(Time(1000f));
            Assert.Equal("phase3", Phase(intro));
            intro.Update(Time(1000f));
            Assert.Equal("phase4", Phase(intro));
            intro.Update(Time(1000f));
            Assert.Equal("phase5", Phase(intro));
            intro.Update(Time(0f));
            Assert.True(Transitioned(intro));
            Assert.Equal(1, IntroTransitionState.CreateCount);
        }

        private static List<string> RunTimeline(float step, out int beepCount)
        {
            ContentManager content = new ContentManager();
            Intro intro = CreateIntro(content);
            List<string> transitions = new List<string>();
            string last = Phase(intro);
            transitions.Add(last);
            int guard = 0;
            while (!Transitioned(intro) && guard++ < 5000)
            {
                intro.Update(Time(step));
                string current = Phase(intro);
                if (current != last)
                {
                    transitions.Add(current);
                    last = current;
                }
                Assert.True(Transitioned(intro) || guard < 5000, "Intro timeline did not complete");
            }
            transitions.Add("transitioned");
            beepCount = NeoRetroAudioEngine.BeepSheets.Count;
            return transitions;
        }

        private static void UsesElapsedTimeProgress()
        {
            int smallBeeps;
            List<string> small = RunTimeline(0.1f, out smallBeeps);
            int largeBeeps;
            List<string> large = RunTimeline(1.3f, out largeBeeps);

            Assert.Equal(
                string.Join(",", small.ToArray()),
                string.Join(",", large.ToArray()));
            Assert.Equal("phase0,phase1,phase2,phase3,phase4,phase5,transitioned",
                string.Join(",", small.ToArray()));
            Assert.Equal(1, smallBeeps);
            Assert.Equal(1, largeBeeps);
        }

        private static void EnterSkipAdvancesOnePhase()
        {
            ContentManager content = new ContentManager();
            Intro intro = CreateIntro(content);
            Keyboard.Current = new KeyboardState(Keys.Enter);

            intro.Update(Time(0f));
            Assert.Equal("phase1", Phase(intro));
            intro.Update(Time(0f));
            Assert.Equal("phase2", Phase(intro));
            intro.Update(Time(0f));
            Assert.Equal("phase3", Phase(intro));
            intro.Update(Time(0f));
            Assert.Equal("phase4", Phase(intro));
            intro.Update(Time(0f));
            Assert.Equal("phase5", Phase(intro));
            intro.Update(Time(0f));
            Assert.True(Transitioned(intro));
            Assert.Equal(1, IntroTransitionState.CreateCount);

            intro.Update(Time(0f));
            Assert.Equal(1, IntroTransitionState.CreateCount);
            Keyboard.Current = new KeyboardState();
        }

        private static int ParseCharacterReference(string value)
        {
            string trimmed = value.Trim();
            if (trimmed.StartsWith("&#", StringComparison.Ordinal) && trimmed.EndsWith(";", StringComparison.Ordinal))
            {
                return int.Parse(trimmed.Substring(2, trimmed.Length - 3));
            }
            if (trimmed.Length == 1) return trimmed[0];
            throw new AssertionException("Unsupported character reference: " + trimmed);
        }

        private static void AssertCreditsCoveredByFont(Intro intro)
        {
            string[] defaultCredits = GetPrivateField<string[]>(intro, "credits");
            string fontPath = Path.Combine(
                RepositoryFixtures.FindRepoRoot(), "4thof4th", "Content", "Fonts", "FontDOS.spritefont");
            string xml = File.ReadAllText(fontPath);
            Assert.True(xml.Contains("<DefaultCharacter>?</DefaultCharacter>"), "FontDOS needs a default fallback character");

            List<int[]> ranges = new List<int[]>();
            int position = 0;
            while ((position = xml.IndexOf("<CharacterRegion>", position, StringComparison.Ordinal)) >= 0)
            {
                int startIndex = xml.IndexOf("<Start>", position, StringComparison.Ordinal);
                int startEnd = xml.IndexOf("</Start>", startIndex, StringComparison.Ordinal);
                int endIndex = xml.IndexOf("<End>", startEnd, StringComparison.Ordinal);
                int endEnd = xml.IndexOf("</End>", endIndex, StringComparison.Ordinal);
                Assert.True(startIndex >= 0 && endIndex >= 0 && endEnd >= 0, "Malformed FontDOS character region");
                int start = ParseCharacterReference(xml.Substring(startIndex + 7, startEnd - startIndex - 7));
                int end = ParseCharacterReference(xml.Substring(endIndex + 5, endEnd - endIndex - 5));
                ranges.Add(new int[] { start, end });
                position = endEnd;
            }

            foreach (string credit in defaultCredits)
            {
                foreach (char character in credit)
                {
                    int code = character;
                    bool covered = false;
                    foreach (int[] range in ranges)
                    {
                        if (code >= range[0] && code <= range[1])
                        {
                            covered = true;
                            break;
                        }
                    }
                    Assert.True(covered, "FontDOS does not declare character U+" + code.ToString("X4") + " used in intro credits");
                }
            }
        }

        private static void CreditsShowEachEntry()
        {
            ContentManager content = new ContentManager();
            Intro intro = CreateIntro(content);
            AssertCreditsCoveredByFont(intro);
            SetPrivateField(intro, "credits", new string[] { "credit-one", "credit-two", "credit-three" });
            DriveToPhase(intro, "phase5");
            Assert.Equal("phase5", Phase(intro));
            Assert.Equal("credit-one", ScreenText(intro));

            intro.Update(Time(Intro.CreditDuration - 0.1f));
            Assert.Equal("phase5", Phase(intro));
            Assert.Equal("credit-one", ScreenText(intro));

            intro.Update(Time(0.2f));
            Assert.Equal("phase5", Phase(intro));
            Assert.Equal("credit-two", ScreenText(intro));

            intro.Update(Time(Intro.CreditDuration));
            Assert.Equal("phase5", Phase(intro));
            Assert.Equal("credit-three", ScreenText(intro));

            intro.Update(Time(1.0f));
            Assert.False(Transitioned(intro));
            Assert.Equal("credit-three", ScreenText(intro));

            intro.Update(Time(1.0f));
            Assert.True(Transitioned(intro));
            Assert.Equal(1, IntroTransitionState.CreateCount);
        }
    }
}
