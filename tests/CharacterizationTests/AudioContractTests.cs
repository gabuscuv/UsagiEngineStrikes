using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using _4thof4th;

namespace CharacterizationTests
{
    internal static class AudioContractTests
    {
        public static void Register(List<KeyValuePair<string, Action>> tests)
        {
            tests.AddTest("AudioContract_note_sheet_ranges_and_reference_sequences", NoteSheetRangesAndReferences);
            tests.AddTest("AudioContract_reference_fm_clip_parses", ReferenceFmClipParses);
            tests.AddTest("AudioContract_invalid_note_sheets_and_fm_clips_are_rejected", InvalidInputsRejected);
            tests.AddTest("AudioContract_channels_and_commands_cover_existing_flags", ChannelsAndCommandsCoverage);
        }

        private static string ReferenceAudioPath(string name)
        {
            return Path.Combine(RepositoryFixtures.FindRepoRoot(), "docs", "audio", name);
        }

        private static int[,] ParseSheet(string text)
        {
            string[] rows = text.Split(';');
            int[,] sheet = new int[rows.Length, 2];
            for (int i = 0; i < rows.Length; i++)
            {
                string[] parts = rows[i].Split(',');
                sheet[i, 0] = int.Parse(parts[0]);
                sheet[i, 1] = int.Parse(parts[1]);
            }
            return sheet;
        }

        private static void NoteSheetRangesAndReferences()
        {
            string[] lines = File.ReadAllLines(ReferenceAudioPath("reference-notes.txt"));
            int count = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                string[] parts = line.Split(new char[] { '|' }, 2);
                string referenceError;
                Assert.True(RetroAudioContract.TryValidateNoteSheet(ParseSheet(parts[1]), out referenceError), line + " " + referenceError);
                count++;
            }
            Assert.Equal(3, count, "reference note sequences");

            int[,] boundary = new int[,] { { 1, 60000 }, { 32767, 1 } };
            string boundaryError;
            Assert.True(RetroAudioContract.TryValidateNoteSheet(boundary, out boundaryError));

            string error;
            Assert.False(RetroAudioContract.TryValidateNoteSheet(new int[,] { { 0, 10 } }, out error), "rest not in legacy sheet");
            Assert.False(RetroAudioContract.TryValidateNoteSheet(new int[,] { { 32768, 10 } }, out error));
            Assert.False(RetroAudioContract.TryValidateNoteSheet(new int[,] { { 80, 0 } }, out error));
            Assert.False(RetroAudioContract.TryValidateNoteSheet(new int[,] { { 80, 60001 } }, out error));
            int[,] tooLong = new int[6, 2];
            for (int i = 0; i < 6; i++) { tooLong[i, 0] = 80; tooLong[i, 1] = 60000; }
            Assert.False(RetroAudioContract.TryValidateNoteSheet(tooLong, out error), "total duration limit");
            int[,] tooMany = new int[RetroAudioContract.MaxSheetRows + 1, 2];
            for (int i = 0; i < tooMany.GetLength(0); i++) { tooMany[i, 0] = 80; tooMany[i, 1] = 1; }
            Assert.False(RetroAudioContract.TryValidateNoteSheet(tooMany, out error), "row limit");
            Assert.False(RetroAudioContract.TryValidateNoteSheet(null, out error));
            Assert.False(RetroAudioContract.TryValidateNoteSheet(new int[1, 3], out error));
        }

        private static void ReferenceFmClipParses()
        {
            string text = File.ReadAllText(ReferenceAudioPath("reference.fmclip"));
            FmClip clip;
            string error;
            Assert.True(RetroAudioContract.TryParseFmClip(text, out clip, out error), error);
            Assert.NotNull(clip);
            Assert.Equal(48000, clip.SampleRate);
            Assert.Equal(120, clip.TempoBpm);
            Assert.Equal(48000, clip.TotalSamples);
            Assert.True(clip.Loops);
            Assert.Equal(0, clip.LoopStart);
            Assert.Equal(48000, clip.LoopEnd);
            Assert.Equal(1, clip.PatchNames.Count);
            Assert.Equal("lead", clip.PatchNames[0]);
            Assert.Equal(4, clip.Events.Count);
            Assert.Equal(FmClipEventKind.Patch, clip.Events[0].Kind);
            Assert.Equal(FmClipEventKind.NoteOn, clip.Events[1].Kind);
            Assert.Equal(60, clip.Events[1].Note);
            Assert.Equal(FmClipEventKind.Register, clip.Events[2].Kind);
            Assert.Equal(0x08, clip.Events[2].Register);
            Assert.Equal(FmClipEventKind.NoteOff, clip.Events[3].Kind);
        }

        private static void InvalidInputsRejected()
        {
            string valid = "USAGIFM 1\nsamplerate 48000\ntempo 120\npatch lead 20:C0\nevent 0 patch 0 lead\nevent 0 noteon 0 60 100\nend 48000\n";
            FmClip clip;
            string error;

            Assert.False(RetroAudioContract.TryParseFmClip(null, out clip, out error));
            Assert.False(RetroAudioContract.TryParseFmClip("", out clip, out error));
            Assert.False(RetroAudioContract.TryParseFmClip(valid.Replace("USAGIFM 1", "USAGIFM 2"), out clip, out error));
            Assert.False(RetroAudioContract.TryParseFmClip(valid.Replace("end 48000\n", ""), out clip, out error));
            Assert.False(RetroAudioContract.TryParseFmClip(valid.Replace("samplerate 48000", "samplerate 100"), out clip, out error));
            Assert.False(RetroAudioContract.TryParseFmClip(valid.Replace("event 0 noteon 0 60 100", "event 48001 noteon 0 60 100"), out clip, out error));
            Assert.False(RetroAudioContract.TryParseFmClip(valid.Replace("event 0 noteon 0 60 100", "event 20 noteon 0 60 100\nevent 10 noteoff 0"), out clip, out error));
            Assert.False(RetroAudioContract.TryParseFmClip(valid.Replace("event 0 patch 0 lead\n", ""), out clip, out error));
            Assert.False(RetroAudioContract.TryParseFmClip(valid.Replace("event 0 noteon 0 60 100", "event 0 noteon 18 60 100"), out clip, out error));
            Assert.False(RetroAudioContract.TryParseFmClip(valid.Replace("event 0 noteon 0 60 100", "event 0 noteon 0 128 100"), out clip, out error));
            Assert.False(RetroAudioContract.TryParseFmClip(valid.Replace("patch lead 20:C0", "patch lead ZZ:C0"), out clip, out error));
            Assert.False(RetroAudioContract.TryParseFmClip(valid + "end 48000\n", out clip, out error));
            Assert.False(RetroAudioContract.TryParseFmClip(valid.Replace("end 48000", "loop 200 100\nend 48000"), out clip, out error));
            Assert.False(RetroAudioContract.TryParseFmClip(valid.Replace("end 48000", "loop 0 48001\nend 48000"), out clip, out error));
            Assert.False(RetroAudioContract.TryParseFmClip(valid + "event 0 noteoff 0\n", out clip, out error));

            StringBuilder huge = new StringBuilder("USAGIFM 1\n");
            huge.Append('x', RetroAudioContract.MaxFmClipBytes + 1);
            Assert.False(RetroAudioContract.TryParseFmClip(huge.ToString(), out clip, out error));
        }

        private static void ChannelsAndCommandsCoverage()
        {
            Assert.Equal("beeper,synth,pcm", string.Join(",", RetroAudioContract.AudioChannels));
            Assert.Equal(2, RetroAudioContract.LegacyBeepCommands.Length);
            Assert.True(Array.IndexOf(RetroAudioContract.LegacyBeepCommands, "_us_beep") >= 0);
            Assert.True(Array.IndexOf(RetroAudioContract.LegacyBeepCommands, "_us_beep2") >= 0);
            Assert.Equal(5, RetroAudioContract.PlannedAudioCommands.Length);
            for (int i = 0; i < RetroAudioContract.PlannedAudioCommands.Length; i++)
            {
                Assert.True(RetroAudioContract.PlannedAudioCommands[i].StartsWith("_us_audio_", StringComparison.Ordinal));
            }
        }
    }
}
