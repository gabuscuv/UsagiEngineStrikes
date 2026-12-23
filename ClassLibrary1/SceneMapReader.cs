using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Structures
{
    /// <summary>
    /// Safe, data-only reader for the versioned binary scene map format.
    /// No runtime type activation or legacy serializer is used.
    /// </summary>
    public static class SceneMapReader
    {
        public static SceneMapDocument ReadFile(string path)
        {
            if (path == null) throw new ArgumentNullException("path");
            using (FileStream stream = File.OpenRead(path))
            {
                return Read(stream);
            }
        }

        public static SceneMapDocument Read(Stream stream)
        {
            if (stream == null) throw new ArgumentNullException("stream");
            return Read(ReadAllBytesLimited(stream));
        }

        public static SceneMapDocument Read(byte[] data)
        {
            if (data == null) throw new ArgumentNullException("data");

            if (data.Length > SceneMapFormat.MaxFileBytes)
            {
                throw new SceneMapFormatException(
                    SceneMapErrorCode.OversizedInput,
                    "Map input exceeds the maximum of " + SceneMapFormat.MaxFileBytes + " bytes.");
            }

            if (data.Length < SceneMapFormat.HeaderSize)
            {
                throw new SceneMapFormatException(SceneMapErrorCode.Truncated, "Map input is shorter than the v1 header.");
            }

            byte[] magic = Encoding.ASCII.GetBytes(SceneMapFormat.MagicText);
            for (int i = 0; i < magic.Length; i++)
            {
                if (data[i] != magic[i])
                {
                    throw new SceneMapFormatException(SceneMapErrorCode.InvalidMagic, "Map magic does not match USAGIMAP.");
                }
            }

            ushort version = (ushort)(data[8] | (data[9] << 8));
            if (version != SceneMapFormat.CurrentVersion)
            {
                throw new SceneMapFormatException(
                    SceneMapErrorCode.UnsupportedVersion,
                    "Unsupported map format version " + version + "; expected " + SceneMapFormat.CurrentVersion + ".");
            }

            uint payloadLength = (uint)(data[10] | (data[11] << 8) | (data[12] << 16) | (data[13] << 24));
            if (payloadLength > SceneMapFormat.MaxPayloadBytes)
            {
                throw new SceneMapFormatException(
                    SceneMapErrorCode.OversizedInput,
                    "Declared map payload exceeds the maximum of " + SceneMapFormat.MaxPayloadBytes + " bytes.");
            }

            int remaining = data.Length - SceneMapFormat.HeaderSize;
            if (payloadLength < (uint)remaining)
            {
                throw new SceneMapFormatException(SceneMapErrorCode.TrailingData, "Map input contains trailing bytes after its payload.");
            }
            if (payloadLength > (uint)remaining)
            {
                throw new SceneMapFormatException(SceneMapErrorCode.Truncated, "Map input is shorter than its declared payload.");
            }

            MapParser parser = new MapParser(data, SceneMapFormat.HeaderSize, data.Length);

            // Parse and validate every field into locals before constructing
            // any runtime scene object.
            bool player = parser.ReadBool("player");
            string bgpath = parser.ReadString("bgpath", SceneMapFormat.MaxPathUtf8Bytes, SceneMapErrorCode.InvalidPath);
            SceneMapValidation.ValidatePath(bgpath, "bgpath", true);

            bool fx = parser.ReadBool("FX");
            bool enemy = parser.ReadBool("enemy");

            bool hasEnemyList = parser.ReadBool("enemylist.present");
            List<string> parsedEnemyItems = null;
            if (hasEnemyList)
            {
                uint count = parser.ReadUInt32("enemylist.count");
                if (count > SceneMapFormat.MaxCollectionItems)
                {
                    throw new SceneMapFormatException(
                        SceneMapErrorCode.InvalidCollection,
                        "enemylist exceeds the maximum of " + SceneMapFormat.MaxCollectionItems + " items.");
                }

                parsedEnemyItems = new List<string>((int)count);
                for (int i = 0; i < (int)count; i++)
                {
                    string item = parser.ReadString(
                        "enemylist.item", SceneMapFormat.MaxCollectionItemUtf8Bytes, SceneMapErrorCode.InvalidCollection);
                    SceneMapValidation.ValidateCollectionItem(item);
                    parsedEnemyItems.Add(item);
                }
            }

            bool beepBgm = parser.ReadBool("beep_bgm");
            string beepPath = parser.ReadString("beep_path", SceneMapFormat.MaxPathUtf8Bytes, SceneMapErrorCode.InvalidPath);
            bool synthBgm = parser.ReadBool("synth_bgm");
            string synthPath = parser.ReadString("synth_path", SceneMapFormat.MaxPathUtf8Bytes, SceneMapErrorCode.InvalidPath);
            bool pcmBgm = parser.ReadBool("pcm_bgm");
            string text = parser.ReadString("text", SceneMapFormat.MaxTextUtf8Bytes, SceneMapErrorCode.InvalidText);

            SceneMapValidation.ValidateAudioPath(beepPath, "beep_path", beepBgm);
            SceneMapValidation.ValidateAudioPath(synthPath, "synth_path", synthBgm);
            SceneMapValidation.ValidateText(text);

            if (!parser.AtEnd)
            {
                throw new SceneMapFormatException(SceneMapErrorCode.TrailingData, "Map input contains trailing bytes inside its payload.");
            }

            // Construct runtime objects only after the complete input has
            // passed parsing and validation.
            ArrayList enemyList = null;
            if (parsedEnemyItems != null)
            {
                enemyList = new ArrayList(parsedEnemyItems.Count);
                for (int i = 0; i < parsedEnemyItems.Count; i++)
                {
                    enemyList.Add(parsedEnemyItems[i]);
                }
            }

            scene sceneData = new scene(player, bgpath, fx, enemy, enemyList, beepBgm, beepPath, synthBgm, pcmBgm, text);
            return new SceneMapDocument(sceneData, synthPath);
        }

        private static byte[] ReadAllBytesLimited(Stream stream)
        {
            using (MemoryStream buffer = new MemoryStream())
            {
                byte[] chunk = new byte[8192];
                int read;
                while ((read = stream.Read(chunk, 0, chunk.Length)) > 0)
                {
                    if (buffer.Length + read > SceneMapFormat.MaxFileBytes)
                    {
                        throw new SceneMapFormatException(
                            SceneMapErrorCode.OversizedInput,
                            "Map input exceeds the maximum of " + SceneMapFormat.MaxFileBytes + " bytes.");
                    }
                    buffer.Write(chunk, 0, read);
                }
                return buffer.ToArray();
            }
        }

        private sealed class MapParser
        {
            private readonly byte[] data;
            private readonly int end;
            private int position;

            public MapParser(byte[] data, int start, int end)
            {
                this.data = data;
                this.position = start;
                this.end = end;
            }

            public bool AtEnd
            {
                get { return position == end; }
            }

            public bool ReadBool(string fieldName)
            {
                EnsureAvailable(1);
                byte raw = data[position++];
                if (raw > 1)
                {
                    throw new SceneMapFormatException(
                        SceneMapErrorCode.InvalidBoolean,
                        "Field " + fieldName + " has invalid boolean value " + raw + ".");
                }
                return raw == 1;
            }

            public uint ReadUInt32(string fieldName)
            {
                EnsureAvailable(4);
                uint value = (uint)(
                    data[position] |
                    (data[position + 1] << 8) |
                    (data[position + 2] << 16) |
                    (data[position + 3] << 24));
                position += 4;
                return value;
            }

            public string ReadString(string fieldName, int maxBytes, SceneMapErrorCode errorCode)
            {
                uint length = ReadUInt32(fieldName + ".length");
                if (length > (uint)maxBytes)
                {
                    throw new SceneMapFormatException(
                        errorCode,
                        "Field " + fieldName + " exceeds the maximum of " + maxBytes + " UTF-8 bytes.");
                }

                EnsureAvailable((int)length);
                string value;
                try
                {
                    value = SceneMapFormat.StrictUtf8.GetString(data, position, (int)length);
                }
                catch (DecoderFallbackException)
                {
                    throw new SceneMapFormatException(errorCode, "Field " + fieldName + " is not valid UTF-8.");
                }
                position += (int)length;
                return value;
            }

            private void EnsureAvailable(int count)
            {
                if (count < 0 || position > end - count)
                {
                    throw new SceneMapFormatException(SceneMapErrorCode.Truncated, "Map input ended unexpectedly.");
                }
            }
        }
    }
}
