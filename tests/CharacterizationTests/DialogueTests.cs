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
            tests.AddTest("Dialogue_enter_skips_immediately_using_supplied_keyboard_state", EnterSkipsImmediatelyUsingSuppliedKeyboardState);
            tests.AddTest("Dialogue_z_is_ignored_while_segment_is_incomplete", ZIsIgnoredWhileSegmentIsIncomplete);
            tests.AddTest("Dialogue_empty_and_trailing_segments_require_z_to_advance", EmptyAndTrailingSegmentsRequireZToAdvance);
            tests.AddTest("Dialogue_auto_wrap_inserts_newline_and_still_types_final_text", AutoWrapInsertsNewlineAndStillTypesFinalText);
            tests.AddTest("Dialogue_auto_wrap_at_final_character_does_not_index_past_end", AutoWrapAtFinalCharacterDoesNotIndexPastEnd);
            tests.AddTest("Dialogue_long_text_does_not_wrap_position_at_256_characters", LongTextDoesNotWrapPositionAt256Characters);
            tests.AddTest("Dialogue_unicode_text_preserves_surrogate_pairs", UnicodeTextPreservesSurrogatePairs);
            tests.AddTest("Dialogue_text_with_underscores_is_not_a_script_command", TextWithUnderscoresIsNotScriptCommand);
            tests.AddTest("Dialogue_known_script_commands_keep_side_effects_separate_from_parsing", KnownScriptCommandsKeepSideEffectsSeparate);
            tests.AddTest("Dialogue_command_only_segments_wait_for_z", CommandOnlySegmentsWaitForZ);
            tests.AddTest("Dialogue_unknown_command_is_stripped_and_waits_for_z", UnknownCommandIsStrippedAndWaitsForZ);
            tests.AddTest("Dialogue_unterminated_commands_are_literal_text", UnterminatedCommandsAreLiteralText);
            tests.AddTest("Dialogue_inline_command_is_processed_when_typewriter_reaches_it", InlineCommandIsProcessedWhenTypewriterReachesIt);
            tests.AddTest("Dialogue_repository_map_text_completes_with_Z_and_runs_commands", RepositoryMapTextCompletesWithZAndRunsCommands);
            tests.AddTest("Dialogue_repository_map_text_is_skipped_immediately_by_enter", RepositoryMapTextIsSkippedImmediatelyByEnter);
            tests.AddTest("Dialogue_repeated_z_and_enter_after_completion_are_safe", RepeatedZAndEnterAfterCompletionAreSafe);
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

        private static int SegmentIndex(Dialog dialog)
        {
            return (int)GetPrivateField(dialog, "segmentIndex");
        }

        private static int SegmentPosition(Dialog dialog)
        {
            return (int)GetPrivateField(dialog, "segmentPosition");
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
            Assert.Equal(1, SegmentPosition(dialog));
            Assert.False(Tick(dialog, 1f));
            Assert.Equal("ab", ScreenText(dialog));
            Assert.Equal(2, SegmentPosition(dialog));

            // Segment is complete, but Z is required to advance.
            Assert.False(Tick(dialog, 1f));
            Assert.Equal("ab", ScreenText(dialog));
            Assert.Equal(0, SegmentIndex(dialog));

            Assert.False(Tick(dialog, 1f, Keys.Z));
            Assert.Equal("", ScreenText(dialog));
            Assert.Equal(1, SegmentIndex(dialog));
            Assert.Equal(0, SegmentPosition(dialog));

            Assert.False(Tick(dialog, 1f));
            Assert.Equal("c", ScreenText(dialog));
            Assert.False(Tick(dialog, 1f));
            Assert.Equal("cd", ScreenText(dialog));

            Assert.True(Tick(dialog, 1f, Keys.Z));
            Assert.Equal(2, SegmentIndex(dialog));
        }

        private static void EnterSkipsImmediatelyUsingSuppliedKeyboardState()
        {
            Dialog dialog = CreateDialog("abc");
            Keyboard.Current = new KeyboardState(Keys.Enter);

            // The static Keyboard.Current is no longer consulted: only the
            // keyboard state passed to Update controls skipping.
            Assert.False(Tick(dialog, 1f));
            Assert.Equal("", ScreenText(dialog));
            Assert.Equal(0, SegmentIndex(dialog));

            Assert.True(Tick(dialog, 1f, Keys.Enter));
            Assert.Equal("", ScreenText(dialog));
            Assert.Equal(0, SegmentIndex(dialog));
        }

        private static void ZIsIgnoredWhileSegmentIsIncomplete()
        {
            Dialog dialog = CreateDialog("abc");
            Assert.False(Tick(dialog, 1f));
            Assert.Equal("", ScreenText(dialog));

            Assert.False(Tick(dialog, 1f, Keys.Z));
            Assert.Equal("a", ScreenText(dialog));
            Assert.Equal(0, SegmentIndex(dialog));
            Assert.Equal(1, SegmentPosition(dialog));
        }

        private static void EmptyAndTrailingSegmentsRequireZToAdvance()
        {
            Dialog dialog = CreateDialog("a;;b");
            Assert.False(Tick(dialog, 1f));
            Assert.False(Tick(dialog, 1f));
            Assert.False(Tick(dialog, 1f));
            Assert.Equal("a", ScreenText(dialog));

            Assert.False(Tick(dialog, 1f, Keys.Z));
            Assert.Equal(1, SegmentIndex(dialog));
            Assert.Equal("", ScreenText(dialog));

            // Empty segment: no typing work, so Z is needed to advance.
            Assert.False(Tick(dialog, 1f));
            Assert.False(Tick(dialog, 1f, Keys.Z));
            Assert.Equal(2, SegmentIndex(dialog));

            Assert.False(Tick(dialog, 1f));
            Assert.Equal("b", ScreenText(dialog));
            Assert.True(Tick(dialog, 1f, Keys.Z));
            Assert.Equal(3, SegmentIndex(dialog));

            Dialog trailing = CreateDialog("a;");
            Assert.False(Tick(trailing, 1f));
            Assert.False(Tick(trailing, 1f));
            Assert.Equal("a", ScreenText(trailing));
            Assert.False(Tick(trailing, 1f, Keys.Z));
            Assert.Equal(1, SegmentIndex(trailing));
            Assert.False(Tick(trailing, 1f));
            Assert.True(Tick(trailing, 1f, Keys.Z));
            Assert.Equal(2, SegmentIndex(trailing));
        }

        private static void AutoWrapInsertsNewlineAndStillTypesFinalText()
        {
            string text = new string('a', 20) + " b";
            Dialog dialog = CreateDialog(text);

            Assert.False(Tick(dialog, 1f));
            for (int i = 0; i < 20; i++)
            {
                Assert.False(Tick(dialog, 1f));
            }
            Assert.Equal(new string('a', 20) + "\n", ScreenText(dialog));
            Assert.Equal(20, SegmentPosition(dialog));

            Assert.False(Tick(dialog, 1f));
            Assert.Equal(new string('a', 20) + "\n ", ScreenText(dialog));
            Assert.Equal(21, SegmentPosition(dialog));

            Assert.False(Tick(dialog, 1f));
            Assert.Equal(new string('a', 20) + "\n b", ScreenText(dialog));
            Assert.Equal(22, SegmentPosition(dialog));

            Assert.False(Tick(dialog, 1f));
            Assert.Equal(new string('a', 20) + "\n b", ScreenText(dialog));
            Assert.True(Tick(dialog, 1f, Keys.Z));
            Assert.Equal(1, SegmentIndex(dialog));
        }

        private static void AutoWrapAtFinalCharacterDoesNotIndexPastEnd()
        {
            string text = new string('a', 20);
            Dialog dialog = CreateDialog(text);

            Assert.False(Tick(dialog, 1f));
            for (int i = 0; i < 20; i++)
            {
                Assert.False(Tick(dialog, 1f));
            }
            Assert.Equal(text, ScreenText(dialog));
            Assert.Equal(20, SegmentPosition(dialog));
            Assert.False(Tick(dialog, 1f));
            Assert.True(Tick(dialog, 1f, Keys.Z));
            Assert.Equal(1, SegmentIndex(dialog));
        }

        private static void LongTextDoesNotWrapPositionAt256Characters()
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
            for (int i = 0; i < text.Length; i++)
            {
                Assert.False(Tick(dialog, 1f));
            }

            // Fourteen spaces trigger the legacy wrap newline; all 300 source
            // characters are still typed because positions are int-based.
            Assert.Equal(300, SegmentPosition(dialog));
            Assert.Equal(314, ScreenText(dialog).Length);
            Assert.True(ScreenText(dialog).EndsWith("bbbbbb"));
            Assert.False(Tick(dialog, 1f));
            Assert.True(Tick(dialog, 1f, Keys.Z));
            Assert.Equal(1, SegmentIndex(dialog));
        }

        private static void UnicodeTextPreservesSurrogatePairs()
        {
            Dialog dialog = CreateDialog("ñ😀x");
            Assert.False(Tick(dialog, 1f));
            Assert.False(Tick(dialog, 1f));
            Assert.Equal("ñ", ScreenText(dialog));
            Assert.Equal(1, SegmentPosition(dialog));

            Assert.False(Tick(dialog, 1f));
            Assert.Equal("ñ😀", ScreenText(dialog));
            Assert.Equal(3, SegmentPosition(dialog));

            Assert.False(Tick(dialog, 1f));
            Assert.Equal("ñ😀x", ScreenText(dialog));
            Assert.True(Tick(dialog, 1f, Keys.Z));
            Assert.Equal(1, SegmentIndex(dialog));
        }

        private static void TextWithUnderscoresIsNotScriptCommand()
        {
            string text = "hello_world_again";
            Dialog dialog = CreateDialog(text);
            Assert.False(Tick(dialog, 1f));
            for (int i = 0; i < text.Length; i++)
            {
                Assert.False(Tick(dialog, 1f));
            }
            Assert.Equal(text, ScreenText(dialog));
            Assert.Equal(0, NeoRetroAudioEngine.BeepSheets.Count);
            Assert.True(Tick(dialog, 1f, Keys.Z));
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

        private static void KnownScriptCommandsKeepSideEffectsSeparate()
        {
            Dialog kbrOn = CreateDialog("");
            Assert.Null(kbrOn.usagiscript("_us_kbr_en"));
            Assert.Equal(true, (bool)GetPrivateField(kbrOn, "kbr"));
            Assert.Equal(0, SegmentIndex(kbrOn));

            Dialog kbrOff = CreateDialog("");
            Assert.Null(kbrOff.usagiscript("_us_kbr_dis"));
            Assert.Equal(false, (bool)GetPrivateField(kbrOff, "kbr"));
            Assert.Equal(0, SegmentIndex(kbrOff));

            Dialog user = CreateDialog("");
            NEIO.UserName = "unit-user";
            Assert.Equal("unit-user", user.usagiscript("_us_get_user"));
            Assert.Equal(0, SegmentIndex(user));

            Dialog files = CreateDialog("");
            NEIO.FilesToReturn = new[] { "one", "two", "three" };
            Assert.Equal("one,two,three,", files.usagiscript("_us_get_files"));
            Assert.Equal(5, NEIO.LastRequestedFileCount);
            Assert.Equal(0, SegmentIndex(files));

            Dialog beep = CreateDialog("");
            Assert.Null(beep.usagiscript("_us_beep"));
            Assert.Equal(1, NeoRetroAudioEngine.BeepSheets.Count);
            AssertBeepSheet(NeoRetroAudioEngine.BeepSheets[0], 1, 32, 32);
            Assert.Equal(0, SegmentIndex(beep));

            TestEnvironment.Reset();
            Dialog beep2 = CreateDialog("");
            Assert.Null(beep2.usagiscript("_us_beep2"));
            Assert.Equal(1, NeoRetroAudioEngine.BeepSheets.Count);
            AssertBeepSheet(NeoRetroAudioEngine.BeepSheets[0], 2, 80, 1000);
            Assert.Equal(0, SegmentIndex(beep2));

            TestEnvironment.Reset();
            Dialog unknown = CreateDialog("");
            Assert.Null(unknown.usagiscript("_us_does_not_exist"));
            Assert.Equal(0, SegmentIndex(unknown));
            Assert.Equal(false, (bool)GetPrivateField(unknown, "kbr"));
            Assert.Equal(0, NeoRetroAudioEngine.BeepSheets.Count);
        }

        private static void CommandOnlySegmentsWaitForZ()
        {
            Dialog kbr = CreateDialog("_us_kbr_en_");
            Assert.False(Tick(kbr, 1f));
            Assert.False(Tick(kbr, 1f));
            Assert.Equal(true, (bool)GetPrivateField(kbr, "kbr"));
            Assert.Equal(0, NeoRetroAudioEngine.BeepSheets.Count);
            Assert.Equal("", ScreenText(kbr));
            Assert.False(Tick(kbr, 1f));
            Assert.True(Tick(kbr, 1f, Keys.Z));
            Assert.Equal(1, SegmentIndex(kbr));

            Dialog beep = CreateDialog("_us_beep2_");
            Assert.False(Tick(beep, 1f));
            Assert.False(Tick(beep, 1f));
            Assert.Equal(1, NeoRetroAudioEngine.BeepSheets.Count);
            AssertBeepSheet(NeoRetroAudioEngine.BeepSheets[0], 2, 80, 1000);
            Assert.Equal("_us_beep2_", TextSegments(beep)[0]);
            Assert.Equal("", ScreenText(beep));
            Assert.False(Tick(beep, 1f));
            Assert.True(Tick(beep, 1f, Keys.Z));
            Assert.Equal(1, SegmentIndex(beep));
        }

        private static void UnknownCommandIsStrippedAndWaitsForZ()
        {
            Dialog dialog = CreateDialog("_us_unknown_");
            Assert.False(Tick(dialog, 1f));
            Assert.False(Tick(dialog, 1f));

            Assert.Equal("_us_unknown_", TextSegments(dialog)[0]);
            Assert.Equal("", ScreenText(dialog));
            Assert.Equal(0, SegmentIndex(dialog));

            Assert.False(Tick(dialog, 1f));
            Assert.True(Tick(dialog, 1f, Keys.Z));
            Assert.Equal(1, SegmentIndex(dialog));

            Dialog underscored = CreateDialog("_us_foo_bar_");
            Assert.False(Tick(underscored, 1f));
            Assert.False(Tick(underscored, 1f));
            Assert.Equal("", ScreenText(underscored));
            Assert.False(Tick(underscored, 1f));
            Assert.True(Tick(underscored, 1f, Keys.Z));
            Assert.Equal(1, SegmentIndex(underscored));
        }

        private static void AssertLiteralDialogue(string input)
        {
            Dialog dialog = CreateDialog(input);
            Assert.False(Tick(dialog, 1f));
            for (int i = 0; i < input.Length; i++)
            {
                Assert.False(Tick(dialog, 1f));
            }
            Assert.Equal(input, ScreenText(dialog));
            Assert.Equal(input.Length, SegmentPosition(dialog));
            Assert.False(Tick(dialog, 1f));
            Assert.True(Tick(dialog, 1f, Keys.Z));
            Assert.Equal(1, SegmentIndex(dialog));
        }

        private static void UnterminatedCommandsAreLiteralText()
        {
            AssertLiteralDialogue("_us_foo_bar");
            AssertLiteralDialogue("_us_foo");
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
            Assert.Equal("hi_us_beep_", TextSegments(dialog)[0]);
            Assert.Equal(1, NeoRetroAudioEngine.BeepSheets.Count);
            AssertBeepSheet(NeoRetroAudioEngine.BeepSheets[0], 1, 32, 32);

            Assert.True(Tick(dialog, 1f, Keys.Z));
            Assert.Equal(1, SegmentIndex(dialog));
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
                Assert.Equal(map.Text.Split(';').Length, SegmentIndex(dialog));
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

                Assert.True(Tick(dialog, 1f, Keys.Enter));
                Assert.Equal("", ScreenText(dialog));
                Assert.Equal(0, SegmentIndex(dialog));
                Assert.Equal(0, NeoRetroAudioEngine.BeepSheets.Count);
                Assert.Equal(false, (bool)GetPrivateField(dialog, "kbr"));
            }
        }

        private static void RepeatedZAndEnterAfterCompletionAreSafe()
        {
            Dialog dialog = CreateDialog("a;b");
            Assert.False(Tick(dialog, 1f));
            Assert.False(Tick(dialog, 1f));
            Assert.False(Tick(dialog, 1f, Keys.Z));
            Assert.False(Tick(dialog, 1f));
            Assert.True(Tick(dialog, 1f, Keys.Z));
            Assert.Equal(2, SegmentIndex(dialog));
            Assert.True(Tick(dialog, 1f, Keys.Z));
            Assert.True(Tick(dialog, 1f, Keys.Enter));
            Assert.True(Tick(dialog, 1f));
            Assert.Equal(2, SegmentIndex(dialog));
        }
    }
}
