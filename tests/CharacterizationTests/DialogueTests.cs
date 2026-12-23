using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using _4thof4th;

namespace CharacterizationTests
{
    internal static class DialogueTests
    {
        private static readonly BindingFlags PrivateInstance =
            BindingFlags.Instance | BindingFlags.NonPublic;

        public static void Register(List<KeyValuePair<string, Action>> tests)
        {
            tests.AddTest("Dialogue_constructor_splits_on_semicolon_and_rejects_null", ConstructorSplitsOnSemicolonAndRejectsNull);
            tests.AddTest("Dialogue_typewriter_has_initial_delay_and_advances_segments_on_Z", TypewriterHasInitialDelayAndAdvancesSegmentsOnZ);
            tests.AddTest("Dialogue_enter_uses_static_keyboard_and_returns_true_immediately", EnterUsesStaticKeyboardAndReturnsTrueImmediately);
            tests.AddTest("Dialogue_z_is_ignored_while_segment_is_incomplete", ZIsIgnoredWhileSegmentIsIncomplete);
            tests.AddTest("Dialogue_empty_and_trailing_segments_require_Z_to_advance", EmptyAndTrailingSegmentsRequireZToAdvance);
            tests.AddTest("Dialogue_auto_wrap_newline_matches_source_length_one_character_early", AutoWrapNewlineMatchesSourceLengthOneCharacterEarly);
            tests.AddTest("Dialogue_auto_wrap_throws_when_final_character_reaches_wrap_threshold", AutoWrapThrowsWhenFinalCharacterReachesWrapThreshold);
            tests.AddTest("Dialogue_byte_position_wraps_after_256_characters", BytePositionWrapsAfter256Characters);
            tests.AddTest("Dialogue_known_script_commands_characterize_return_and_state_changes", KnownScriptCommandsCharacterizeReturnAndStateChanges);
            tests.AddTest("Dialogue_map_command_segments_have_distinct_completion_behaviour", MapCommandSegmentsHaveDistinctCompletionBehaviour);
            tests.AddTest("Dialogue_unknown_command_is_stripped_and_waits_for_Z", UnknownCommandIsStrippedAndWaitsForZ);
            tests.AddTest("Dialogue_malformed_commands_use_last_underscore_and_leave_tail_text", MalformedCommandsUseLastUnderscoreAndLeaveTailText);
            tests.AddTest("Dialogue_inline_command_is_processed_when_typewriter_reaches_it", InlineCommandIsProcessedWhenTypewriterReachesIt);
            tests.AddTest("Dialogue_repository_map_text_completes_with_Z_and_runs_commands", RepositoryMapTextCompletesWithZAndRunsCommands);
            tests.AddTest("Dialogue_repository_map_text_is_skipped_immediately_by_enter", RepositoryMapTextIsSkippedImmediatelyByEnter);
        }

        private static Dialog CreateDialog(string text)
        {
            return new Dialog(new GraphicsDevice(), text);
        }

        private static object GetPrivateField(Dialog dialog, string name)
        {
            FieldInfo field = typeof(Dialog).GetField(name, PrivateInstance);
            Assert.NotNull(field, "Expected Dialog private field " + name);
            return field.GetValue(dialog);
        }

        private static string ScreenText(Dialog dialog)
        {
            return ((StringBuilder)GetPrivateField(dialog, "textonScreen")).ToString();
        }

        private static byte[] DialogCont(Dialog dialog)
        {
            return (byte[])GetPrivateField(dialog, "dialog_cont");
        }

        private static string[] TextSegments(Dialog dialog)
        {
            return (string[])GetPrivateField(dialog, "text");
        }

        private static bool Tick(Dialog dialog, float seconds, params Keys[] keys)
        {
            return dialog.Update(new GameTime(TimeSpan.FromSeconds(seconds)), new KeyboardState(keys));
        }

        private static void ConstructorSplitsOnSemicolonAndRejectsNull()
        {
            Dialog dialog = CreateDialog("a;b;c");
            string[] segments = TextSegments(dialog);
            Assert.Equal(3, segments.Length);
            Assert.Equal("a", segments[0]);
            Assert.Equal("b", segments[1]);
            Assert.Equal("c", segments[2]);

            Dialog empty = CreateDialog("");
            string[] emptySegments = TextSegments(empty);
            Assert.Equal(1, emptySegments.Length);
            Assert.Equal("", emptySegments[0]);

            Assert.Throws<NullReferenceException>(delegate { CreateDialog(null); });
        }

        private static void TypewriterHasInitialDelayAndAdvancesSegmentsOnZ()
        {
            Dialog dialog = CreateDialog("ab;cd");
            Assert.False(Tick(dialog, 1f));
            Assert.Equal("", ScreenText(dialog));

            Assert.False(Tick(dialog, 1f));
            Assert.Equal("a", ScreenText(dialog));
            Assert.False(Tick(dialog, 1f));
            Assert.Equal("ab", ScreenText(dialog));

            // Segment is complete, but Z is required to advance.
            Assert.False(Tick(dialog, 1f));
            Assert.Equal("ab", ScreenText(dialog));
            Assert.Equal((byte)0, DialogCont(dialog)[0]);

            Assert.False(Tick(dialog, 1f, Keys.Z));
            Assert.Equal("", ScreenText(dialog));
            Assert.Equal((byte)1, DialogCont(dialog)[0]);
            Assert.Equal((byte)0, DialogCont(dialog)[1]);

            Assert.False(Tick(dialog, 1f));
            Assert.Equal("c", ScreenText(dialog));
            Assert.False(Tick(dialog, 1f));
            Assert.Equal("cd", ScreenText(dialog));

            Assert.True(Tick(dialog, 1f, Keys.Z));
            Assert.Equal((byte)2, DialogCont(dialog)[0]);
        }

        private static void EnterUsesStaticKeyboardAndReturnsTrueImmediately()
        {
            Dialog dialog = CreateDialog("abc");
            Keyboard.Current = new KeyboardState(Keys.Enter);

            // The parameter keyboard state is not consulted for Enter: the
            // static Keyboard.GetState() inside Dialog.Update is used instead.
            bool completed = Tick(dialog, 1f);
            Assert.True(completed);
            Assert.Equal("", ScreenText(dialog));
            Assert.Equal((byte)0, DialogCont(dialog)[0]);
            Assert.Equal((byte)0, DialogCont(dialog)[1]);
        }

        private static void ZIsIgnoredWhileSegmentIsIncomplete()
        {
            Dialog dialog = CreateDialog("abc");
            Assert.False(Tick(dialog, 1f));
            Assert.Equal("", ScreenText(dialog));

            Assert.False(Tick(dialog, 1f, Keys.Z));
            Assert.Equal("a", ScreenText(dialog));
            Assert.Equal((byte)0, DialogCont(dialog)[0]);
            Assert.Equal((byte)1, DialogCont(dialog)[1]);
        }

        private static void EmptyAndTrailingSegmentsRequireZToAdvance()
        {
            Dialog dialog = CreateDialog("a;;b");
            Assert.False(Tick(dialog, 1f));
            Assert.False(Tick(dialog, 1f));
            Assert.False(Tick(dialog, 1f));
            Assert.Equal("a", ScreenText(dialog));

            Assert.False(Tick(dialog, 1f));
            Assert.Equal("a", ScreenText(dialog));
            Assert.False(Tick(dialog, 1f, Keys.Z));
            Assert.Equal((byte)1, DialogCont(dialog)[0]);
            Assert.Equal("", ScreenText(dialog));

            // Empty segment: lengths are equal (0 == 0), so Z is needed to skip it.
            Assert.False(Tick(dialog, 1f));
            Assert.False(Tick(dialog, 1f, Keys.Z));
            Assert.Equal((byte)2, DialogCont(dialog)[0]);

            Assert.False(Tick(dialog, 1f));
            Assert.False(Tick(dialog, 1f));
            Assert.Equal("b", ScreenText(dialog));
            Assert.True(Tick(dialog, 1f, Keys.Z));
            Assert.Equal((byte)3, DialogCont(dialog)[0]);

            Dialog trailing = CreateDialog("a;");
            Assert.False(Tick(trailing, 1f));
            Assert.False(Tick(trailing, 1f));
            Assert.False(Tick(trailing, 1f, Keys.Z));
            Assert.Equal((byte)1, DialogCont(trailing)[0]);
            Assert.False(Tick(trailing, 1f));
            Assert.True(Tick(trailing, 1f, Keys.Z));
            Assert.Equal((byte)2, DialogCont(trailing)[0]);
        }

        private static void AutoWrapNewlineMatchesSourceLengthOneCharacterEarly()
        {
            string text = new string('a', 20) + " b";
            Dialog dialog = CreateDialog(text);

            Assert.False(Tick(dialog, 1f));
            for (int i = 0; i < 20; i++)
            {
                Assert.False(Tick(dialog, 1f));
            }
            Assert.Equal(new string('a', 20) + "\n", ScreenText(dialog));
            Assert.Equal((byte)20, DialogCont(dialog)[1]);
            Assert.Equal((byte)0, DialogCont(dialog)[2]);

            Assert.False(Tick(dialog, 1f));
            Assert.Equal(new string('a', 20) + "\n ", ScreenText(dialog));

            // The inserted newline makes the screen length (22) equal the
            // source length (22) one character early, so the final 'b' is
            // never typed and the segment waits for Z (KI-07).
            Assert.Equal((byte)21, DialogCont(dialog)[1]);
            Assert.False(Tick(dialog, 1f));
            Assert.Equal(new string('a', 20) + "\n ", ScreenText(dialog));
            Assert.True(Tick(dialog, 1f, Keys.Z));
            Assert.Equal((byte)1, DialogCont(dialog)[0]);
        }

        private static void AutoWrapThrowsWhenFinalCharacterReachesWrapThreshold()
        {
            string text = new string('a', 20);
            Dialog dialog = CreateDialog(text);

            Assert.False(Tick(dialog, 1f));
            for (int i = 0; i < 19; i++)
            {
                Assert.False(Tick(dialog, 1f));
            }
            Assert.Equal(new string('a', 19), ScreenText(dialog));
            Assert.Equal((byte)19, DialogCont(dialog)[1]);

            // Appending the 20th character increments dialog_cont[1] to the
            // string length, then the wrap check indexes text[0][20] (KI-07).
            Assert.Throws<IndexOutOfRangeException>(delegate { Tick(dialog, 1f); });
        }

        private static void BytePositionWrapsAfter256Characters()
        {
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < 14; i++)
            {
                builder.Append(new string('a', 20));
                builder.Append(' ');
            }
            builder.Append("bbbbbb");
            string text = builder.ToString();
            Assert.Equal(300, text.Length);

            Dialog dialog = CreateDialog(text);
            Assert.False(Tick(dialog, 1f));
            for (int i = 0; i < 256; i++)
            {
                Assert.False(Tick(dialog, 1f));
            }

            // Source length (300) is still longer than the screen, so the
            // dialogue does not complete early; after 256 typed characters the
            // byte character position wrapped from 255 back to 0. The first
            // 256 source characters contain 12 wrap newlines: 256 + 12 = 268.
            Assert.Equal((byte)0, DialogCont(dialog)[0]);
            Assert.Equal((byte)0, DialogCont(dialog)[1]);
            Assert.Equal(268, ScreenText(dialog).Length);

            // Because screen length (268) != source length (300), the next
            // update re-types from source index 0 rather than completing.
            Assert.False(Tick(dialog, 1f));
            Assert.Equal((byte)1, DialogCont(dialog)[1]);
            Assert.Equal(269, ScreenText(dialog).Length);
        }

        private static void AssertBeepSheet(int[,] sheet, int rows, int col0, int col1)
        {
            Assert.NotNull(sheet);
            Assert.Equal(rows, sheet.GetLength(0));
            Assert.Equal(2, sheet.GetLength(1));
            for (int i = 0; i < rows; i++)
            {
                Assert.Equal(col0, sheet[i, 0]);
                Assert.Equal(col1, sheet[i, 1]);
            }
        }

        private static void KnownScriptCommandsCharacterizeReturnAndStateChanges()
        {
            Dialog kbrOn = CreateDialog("");
            Assert.Null(kbrOn.usagiscript("_us_kbr_en"));
            Assert.Equal(true, (bool)GetPrivateField(kbrOn, "kbr"));
            Assert.Equal((byte)1, DialogCont(kbrOn)[0]);

            Dialog kbrOff = CreateDialog("");
            Assert.Null(kbrOff.usagiscript("_us_kbr_dis"));
            Assert.Equal(false, (bool)GetPrivateField(kbrOff, "kbr"));
            Assert.Equal((byte)1, DialogCont(kbrOff)[0]);

            Dialog user = CreateDialog("");
            NEIO.UserName = "unit-user";
            Assert.Equal("unit-user", user.usagiscript("_us_get_user"));
            Assert.Equal((byte)0, DialogCont(user)[0], "get_user segment index");

            Dialog files = CreateDialog("");
            NEIO.FilesToReturn = new[] { "one", "two", "three" };
            Assert.Equal("one,two,three,", files.usagiscript("_us_get_files"));
            Assert.Equal(5, NEIO.LastRequestedFileCount);
            Assert.Equal((byte)0, DialogCont(files)[0], "get_files segment index");

            Dialog beep = CreateDialog("");
            Assert.Null(beep.usagiscript("_us_beep"));
            Assert.Equal(1, NeoRetroAudioEngine.BeepSheets.Count);
            AssertBeepSheet(NeoRetroAudioEngine.BeepSheets[0], 1, 32, 32);
            Assert.Equal((byte)0, DialogCont(beep)[0], "beep segment index");

            TestEnvironment.Reset();
            Dialog beep2 = CreateDialog("");
            Assert.Null(beep2.usagiscript("_us_beep2"));
            Assert.Equal(1, NeoRetroAudioEngine.BeepSheets.Count);
            AssertBeepSheet(NeoRetroAudioEngine.BeepSheets[0], 2, 80, 1000);
            Assert.Equal((byte)0, DialogCont(beep2)[0], "beep2 segment index");

            TestEnvironment.Reset();
            Dialog unknown = CreateDialog("");
            Assert.Null(unknown.usagiscript("_us_does_not_exist"));
            Assert.Equal((byte)0, DialogCont(unknown)[0], "unknown command segment index");
            Assert.Equal(false, (bool)GetPrivateField(unknown, "kbr"));
            Assert.Equal(0, NeoRetroAudioEngine.BeepSheets.Count);
        }

        private static void MapCommandSegmentsHaveDistinctCompletionBehaviour()
        {
            Dialog kbr = CreateDialog("_us_kbr_en_");
            Assert.False(Tick(kbr, 1f));
            Assert.True(Tick(kbr, 1f));
            Assert.Equal(true, (bool)GetPrivateField(kbr, "kbr"));
            Assert.Equal(0, NeoRetroAudioEngine.BeepSheets.Count);

            Dialog beep = CreateDialog("_us_beep2_");
            Assert.False(Tick(beep, 1f));
            Assert.False(Tick(beep, 1f));
            Assert.Equal(1, NeoRetroAudioEngine.BeepSheets.Count);
            Assert.Equal("", TextSegments(beep)[0]);
            Assert.Equal((byte)0, DialogCont(beep)[0]);
            Assert.False(Tick(beep, 1f));
            Assert.True(Tick(beep, 1f, Keys.Z));
        }

        private static void UnknownCommandIsStrippedAndWaitsForZ()
        {
            Dialog dialog = CreateDialog("_us_unknown_");
            Assert.False(Tick(dialog, 1f));
            Assert.False(Tick(dialog, 1f));

            Assert.Equal("", TextSegments(dialog)[0]);
            Assert.Equal("", ScreenText(dialog));
            Assert.Equal((byte)0, DialogCont(dialog)[0]);

            Assert.False(Tick(dialog, 1f));
            Assert.True(Tick(dialog, 1f, Keys.Z));
            Assert.Equal((byte)1, DialogCont(dialog)[0]);
        }

        private static void AssertMalformedCommandLeavesTail(string input, string expectedTail)
        {
            Dialog dialog = CreateDialog(input);
            Assert.False(Tick(dialog, 1f));
            Assert.False(Tick(dialog, 1f));
            Assert.Equal(expectedTail, TextSegments(dialog)[0]);

            for (int i = 0; i < expectedTail.Length; i++)
            {
                Assert.False(Tick(dialog, 1f));
            }
            Assert.Equal(expectedTail, ScreenText(dialog));
            Assert.True(Tick(dialog, 1f, Keys.Z));
        }

        private static void MalformedCommandsUseLastUnderscoreAndLeaveTailText()
        {
            AssertMalformedCommandLeavesTail("_us_foo_bar", "bar");
            AssertMalformedCommandLeavesTail("_us_foo", "foo");
        }

        private static void InlineCommandIsProcessedWhenTypewriterReachesIt()
        {
            Dialog dialog = CreateDialog("hi_us_beep_");
            Assert.False(Tick(dialog, 1f));
            Assert.False(Tick(dialog, 1f));
            Assert.Equal("h", ScreenText(dialog));
            Assert.False(Tick(dialog, 1f));
            Assert.Equal("hi", ScreenText(dialog));
            Assert.Equal(0, NeoRetroAudioEngine.BeepSheets.Count);

            Assert.False(Tick(dialog, 1f));
            Assert.Equal("hi", ScreenText(dialog));
            Assert.Equal("hi", TextSegments(dialog)[0]);
            Assert.Equal(1, NeoRetroAudioEngine.BeepSheets.Count);
            AssertBeepSheet(NeoRetroAudioEngine.BeepSheets[0], 1, 32, 32);

            Assert.True(Tick(dialog, 1f, Keys.Z));
        }

        private static void RepositoryMapTextCompletesWithZAndRunsCommands()
        {
            string[] names = { "scenetest", "scenetest2" };
            for (int i = 0; i < names.Length; i++)
            {
                TestEnvironment.Reset();
                scene map = RepositoryFixtures.LoadScene(names[i]);
                Assert.NotNull(map);
                Dialog dialog = CreateDialog(map.Text);

                bool completed = false;
                for (int update = 0; update < 5000; update++)
                {
                    if (Tick(dialog, 1f, Keys.Z))
                    {
                        completed = true;
                        break;
                    }
                }

                Assert.True(completed, "Dialogue did not complete for " + names[i]);
                Assert.Equal((byte)map.Text.Split(';').Length, DialogCont(dialog)[0]);
                if (names[i] == "scenetest")
                {
                    Assert.Equal(true, (bool)GetPrivateField(dialog, "kbr"));
                    Assert.Equal(1, NeoRetroAudioEngine.BeepSheets.Count);
                    AssertBeepSheet(NeoRetroAudioEngine.BeepSheets[0], 2, 80, 1000);
                }
                else
                {
                    Assert.Equal(false, (bool)GetPrivateField(dialog, "kbr"));
                    Assert.Equal(0, NeoRetroAudioEngine.BeepSheets.Count);
                }
            }
        }

        private static void RepositoryMapTextIsSkippedImmediatelyByEnter()
        {
            string[] names = { "scenetest", "scenetest2" };
            for (int i = 0; i < names.Length; i++)
            {
                TestEnvironment.Reset();
                scene map = RepositoryFixtures.LoadScene(names[i]);
                Dialog dialog = CreateDialog(map.Text);
                Keyboard.Current = new KeyboardState(Keys.Enter);

                Assert.True(Tick(dialog, 1f));
                Assert.Equal("", ScreenText(dialog));
                Assert.Equal((byte)0, DialogCont(dialog)[0]);
                Assert.Equal(0, NeoRetroAudioEngine.BeepSheets.Count);
                Assert.Equal(false, (bool)GetPrivateField(dialog, "kbr"));
            }
        }
    }
}
