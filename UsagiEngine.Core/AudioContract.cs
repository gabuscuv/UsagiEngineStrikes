using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace _4thof4th
{
    public enum FmClipEventKind
    {
        Patch,
        NoteOn,
        NoteOff,
        Register
    }

    public sealed class FmClipEvent
    {
        public int Sample;
        public FmClipEventKind Kind;
        public int Voice;
        public int Note;
        public int Level;
        public string PatchName;
        public int Register;
        public int Value;
    }

    public struct FmPatchRegister
    {
        public int Register;
        public int Value;

        public FmPatchRegister(int register, int value)
        {
            Register = register;
            Value = value;
        }
    }

    public sealed class FmClipPatch
    {
        public string Name;
        public List<FmPatchRegister> Registers;
    }

    public sealed class FmClip
    {
        public int SampleRate;
        public int TempoBpm;
        public int TotalSamples;
        public bool Loops;
        public int LoopStart;
        public int LoopEnd;
        public List<string> PatchNames;
        public List<FmClipPatch> Patches;
        public List<FmClipEvent> Events;
    }

    /// <summary>
    /// Versioned contract for legacy note sheets and the planned deterministic
    /// FM clip format. It specifies limits and validation only; playback is
    /// implemented by roadmap 4.4/4.5.
    /// </summary>
    public static class RetroAudioContract
    {
        public const int MinFrequencyHz = 1;
        public const int MaxFrequencyHz = 32767;
        public const int MinNoteDurationMs = 1;
        public const int MaxNoteDurationMs = 60000;
        public const int MaxSheetRows = 1024;
        public const int MaxSheetDurationMs = 300000;

        public const string FmMagic = "USAGIFM";
        public const int FmVersion = 1;
        public const int MaxFmClipBytes = 262144;
        public const int MaxFmEvents = 10000;
        public const int MaxFmPatches = 256;
        public const int MaxFmPatchRegisters = 64;
        public const int MinFmSampleRate = 8000;
        public const int MaxFmSampleRate = 192000;
        public const int MinTempoBpm = 20;
        public const int MaxTempoBpm = 400;
        public const int MaxFmClipSeconds = 600;
        public const int MaxFmVoices = 18;

        public static readonly string[] AudioChannels = new string[] { "beeper", "synth", "pcm" };
        public static readonly string[] LegacyBeepCommands = new string[] { "_us_beep", "_us_beep2" };
        public static readonly string[] PlannedAudioCommands = new string[]
        {
            "_us_audio_play", "_us_audio_stop", "_us_audio_loop",
            "_us_audio_volume", "_us_audio_channel"
        };

        public static bool TryValidateNoteSheet(int[,] sheet, out string error)
        {
            if (sheet == null)
            {
                error = "Note sheet is null.";
                return false;
            }
            if (sheet.Rank != 2 || sheet.GetLength(1) != 2)
            {
                error = "Note sheet must have exactly two columns (frequency, duration).";
                return false;
            }

            int rows = sheet.GetLength(0);
            if (rows > MaxSheetRows)
            {
                error = "Note sheet exceeds maximum row count " + MaxSheetRows + ".";
                return false;
            }

            long totalDuration = 0;
            for (int i = 0; i < rows; i++)
            {
                int frequency = sheet[i, 0];
                int duration = sheet[i, 1];
                if (frequency < MinFrequencyHz || frequency > MaxFrequencyHz)
                {
                    error = "Invalid beep frequency at row " + i + ".";
                    return false;
                }
                if (duration < MinNoteDurationMs || duration > MaxNoteDurationMs)
                {
                    error = "Invalid beep duration at row " + i + ".";
                    return false;
                }
                totalDuration += duration;
                if (totalDuration > MaxSheetDurationMs)
                {
                    error = "Note sheet exceeds maximum total duration " + MaxSheetDurationMs + " ms.";
                    return false;
                }
            }

            error = null;
            return true;
        }

        public static bool TryParseFmClip(string text, out FmClip clip, out string error)
        {
            clip = null;
            error = null;
            if (text == null)
            {
                error = "FM clip is null.";
                return false;
            }
            if (Encoding.UTF8.GetByteCount(text) > MaxFmClipBytes)
            {
                error = "FM clip exceeds maximum size " + MaxFmClipBytes + " bytes.";
                return false;
            }

            string[] lines = text.Split(new char[] { '\r', '\n' }, StringSplitOptions.None);
            bool headerSeen = false;
            bool sampleRateSeen = false;
            bool tempoSeen = false;
            bool endSeen = false;
            bool loopSeen = false;
            int sampleRate = 0;
            int tempo = 0;
            int totalSamples = 0;
            int loopStart = -1;
            int loopEnd = -1;
            int lastSample = 0;
            int eventCount = 0;
            int patchCount = 0;
            HashSet<string> patchNames = new HashSet<string>(StringComparer.Ordinal);
            List<string> patchNamesInOrder = new List<string>();
            List<FmClipPatch> patches = new List<FmClipPatch>();
            bool[] voiceHasPatch = new bool[MaxFmVoices];
            List<FmClipEvent> events = new List<FmClipEvent>();

            for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
            {
                string line = lines[lineIndex].Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                if (endSeen)
                {
                    error = "FM clip has content after end directive at line " + (lineIndex + 1) + ".";
                    return false;
                }

                string[] tokens = line.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (!headerSeen)
                {
                    if (tokens.Length != 2 || tokens[0] != FmMagic || tokens[1] != FmVersion.ToString(CultureInfo.InvariantCulture))
                    {
                        error = "Expected FM clip header " + FmMagic + " " + FmVersion + ".";
                        return false;
                    }
                    headerSeen = true;
                    continue;
                }

                string directive = tokens[0];
                if (directive == "samplerate")
                {
                    if (sampleRateSeen || tokens.Length != 2) { error = "Invalid samplerate directive."; return false; }
                    if (!TryParseInt(tokens[1], out sampleRate) || sampleRate < MinFmSampleRate || sampleRate > MaxFmSampleRate)
                    {
                        error = "Samplerate out of range.";
                        return false;
                    }
                    sampleRateSeen = true;
                }
                else if (directive == "tempo")
                {
                    if (tempoSeen || tokens.Length != 2) { error = "Invalid tempo directive."; return false; }
                    if (!TryParseInt(tokens[1], out tempo) || tempo < MinTempoBpm || tempo > MaxTempoBpm)
                    {
                        error = "Tempo out of range.";
                        return false;
                    }
                    tempoSeen = true;
                }
                else if (directive == "patch")
                {
                    if (tokens.Length < 3) { error = "Patch requires name and at least one register:value."; return false; }
                    if (patchCount >= MaxFmPatches) { error = "Too many FM patches."; return false; }
                    string name = tokens[1];
                    if (!IsValidPatchName(name) || !patchNames.Add(name))
                    {
                        error = "Invalid or duplicate patch name: " + name + ".";
                        return false;
                    }
                    if (tokens.Length - 2 > MaxFmPatchRegisters)
                    {
                        error = "Patch has too many register entries.";
                        return false;
                    }
                    HashSet<int> registers = new HashSet<int>();
                    FmClipPatch patchDefinition = new FmClipPatch();
                    patchDefinition.Name = name;
                    patchDefinition.Registers = new List<FmPatchRegister>();
                    for (int i = 2; i < tokens.Length; i++)
                    {
                        string[] pair = tokens[i].Split(':');
                        int register;
                        int value;
                        if (pair.Length != 2 || !TryParseHexByte(pair[0], out register) || !TryParseHexByte(pair[1], out value))
                        {
                            error = "Invalid patch register:value token at line " + (lineIndex + 1) + ".";
                            return false;
                        }
                        if (!registers.Add(register))
                        {
                            error = "Duplicate patch register at line " + (lineIndex + 1) + ".";
                            return false;
                        }
                        patchDefinition.Registers.Add(new FmPatchRegister(register, value));
                    }
                    patchNamesInOrder.Add(name);
                    patches.Add(patchDefinition);
                    patchCount++;
                }
                else if (directive == "event")
                {
                    if (eventCount >= MaxFmEvents) { error = "Too many FM events."; return false; }
                    if (tokens.Length < 4) { error = "Event is missing fields."; return false; }
                    int sample;
                    if (!TryParseInt(tokens[1], out sample) || sample < 0)
                    {
                        error = "Invalid event sample at line " + (lineIndex + 1) + ".";
                        return false;
                    }
                    if (eventCount > 0 && sample < lastSample)
                    {
                        error = "Events must be ordered by sample position.";
                        return false;
                    }
                    lastSample = sample;
                    FmClipEvent ev = new FmClipEvent { Sample = sample };
                    string kind = tokens[2];
                    if (kind == "patch")
                    {
                        if (tokens.Length != 5) { error = "Patch event requires voice and patch name."; return false; }
                        if (!TryParseVoice(tokens[3], out ev.Voice)) { error = "Invalid event voice."; return false; }
                        if (!patchNames.Contains(tokens[4])) { error = "Event references unknown patch: " + tokens[4] + "."; return false; }
                        ev.Kind = FmClipEventKind.Patch;
                        ev.PatchName = tokens[4];
                        voiceHasPatch[ev.Voice] = true;
                    }
                    else if (kind == "noteon")
                    {
                        if (tokens.Length != 6) { error = "NoteOn event requires voice, note and level."; return false; }
                        if (!TryParseVoice(tokens[3], out ev.Voice)) { error = "Invalid event voice."; return false; }
                        if (!voiceHasPatch[ev.Voice]) { error = "NoteOn requires a selected patch on voice " + ev.Voice + "."; return false; }
                        if (!TryParseInt(tokens[4], out ev.Note) || ev.Note < 0 || ev.Note > 127) { error = "Note out of range."; return false; }
                        if (!TryParseInt(tokens[5], out ev.Level) || ev.Level < 0 || ev.Level > 127) { error = "Level out of range."; return false; }
                        ev.Kind = FmClipEventKind.NoteOn;
                    }
                    else if (kind == "noteoff")
                    {
                        if (tokens.Length != 4) { error = "NoteOff event requires voice."; return false; }
                        if (!TryParseVoice(tokens[3], out ev.Voice)) { error = "Invalid event voice."; return false; }
                        ev.Kind = FmClipEventKind.NoteOff;
                    }
                    else if (kind == "reg")
                    {
                        if (tokens.Length != 5) { error = "Register event requires register and value."; return false; }
                        if (!TryParseHexByte(tokens[3], out ev.Register) || !TryParseHexByte(tokens[4], out ev.Value))
                        {
                            error = "Invalid register event value.";
                            return false;
                        }
                        ev.Kind = FmClipEventKind.Register;
                    }
                    else
                    {
                        error = "Unknown FM event kind: " + kind + ".";
                        return false;
                    }
                    events.Add(ev);
                    eventCount++;
                }
                else if (directive == "loop")
                {
                    if (loopSeen || tokens.Length != 3) { error = "Invalid loop directive."; return false; }
                    if (!TryParseInt(tokens[1], out loopStart) || !TryParseInt(tokens[2], out loopEnd)
                        || loopStart < 0 || loopEnd <= loopStart)
                    {
                        error = "Loop range is invalid.";
                        return false;
                    }
                    loopSeen = true;
                }
                else if (directive == "end")
                {
                    if (tokens.Length != 2) { error = "Invalid end directive."; return false; }
                    if (!TryParseInt(tokens[1], out totalSamples) || totalSamples <= 0)
                    {
                        error = "End sample count must be positive.";
                        return false;
                    }
                    endSeen = true;
                }
                else
                {
                    error = "Unknown FM clip directive at line " + (lineIndex + 1) + ".";
                    return false;
                }
            }

            if (!headerSeen || !sampleRateSeen || !tempoSeen || !endSeen)
            {
                error = "FM clip is missing required header/metadata/end directives.";
                return false;
            }
            if (events.Count == 0)
            {
                error = "FM clip has no events.";
                return false;
            }
            if ((long)totalSamples > (long)sampleRate * MaxFmClipSeconds)
            {
                error = "FM clip exceeds maximum duration.";
                return false;
            }
            if (lastSample > totalSamples)
            {
                error = "Event sample position exceeds clip end.";
                return false;
            }
            if (loopSeen && loopEnd > totalSamples)
            {
                error = "Loop end exceeds clip end.";
                return false;
            }

            FmClip parsed = new FmClip();
            parsed.SampleRate = sampleRate;
            parsed.TempoBpm = tempo;
            parsed.TotalSamples = totalSamples;
            parsed.Loops = loopSeen;
            parsed.LoopStart = loopSeen ? loopStart : -1;
            parsed.LoopEnd = loopSeen ? loopEnd : -1;
            parsed.PatchNames = patchNamesInOrder;
            parsed.Patches = patches;
            parsed.Events = events;
            clip = parsed;
            return true;
        }

        private static bool TryParseInt(string value, out int parsed)
        {
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed);
        }

        private static bool TryParseHexByte(string value, out int parsed)
        {
            parsed = 0;
            if (string.IsNullOrEmpty(value) || value.Length > 2) return false;
            return int.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out parsed)
                && parsed >= 0 && parsed <= 255;
        }

        private static bool TryParseVoice(string value, out int voice)
        {
            if (!TryParseInt(value, out voice)) return false;
            return voice >= 0 && voice < MaxFmVoices;
        }

        private static bool IsValidPatchName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length > 32) return false;
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                bool valid = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')
                    || (c >= '0' && c <= '9') || c == '_' || c == '-';
                if (!valid) return false;
            }
            return true;
        }
    }
}
