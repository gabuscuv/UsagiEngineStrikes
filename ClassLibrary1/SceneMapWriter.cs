using System;
using System.Collections;
using System.IO;
using System.Text;

namespace Structures
{
    /// <summary>
    /// Deterministic writer for the versioned, data-only binary scene map format.
    /// Used by the deliberate migration tool and round-trip tests.
    /// </summary>
    public static class SceneMapWriter
    {
        public static byte[] Write(SceneMapDocument document)
        {
            if (document == null) throw new ArgumentNullException("document");
            scene sceneData = document.Scene;

            SceneMapValidation.ValidatePath(sceneData.Bgpath, "bgpath", true);
            SceneMapValidation.ValidateText(sceneData.Text);
            SceneMapValidation.ValidateCollection(sceneData.Enemylist);
            SceneMapValidation.ValidateAudioPath(sceneData.Beep_path, "beep_path", sceneData.Beep_bgm);
            SceneMapValidation.ValidateAudioPath(document.SynthClipPath, "synth_path", sceneData.Synth_bgm);

            byte[] payload = BuildPayload(sceneData, document.SynthClipPath);
            if (payload.Length > SceneMapFormat.MaxPayloadBytes)
            {
                throw new SceneMapFormatException(
                    SceneMapErrorCode.OversizedInput,
                    "Encoded map payload exceeds the maximum of " + SceneMapFormat.MaxPayloadBytes + " bytes.");
            }

            byte[] output = new byte[SceneMapFormat.HeaderSize + payload.Length];
            byte[] magic = Encoding.ASCII.GetBytes(SceneMapFormat.MagicText);
            Array.Copy(magic, 0, output, 0, magic.Length);
            output[8] = (byte)(SceneMapFormat.CurrentVersion & 0xFF);
            output[9] = (byte)((SceneMapFormat.CurrentVersion >> 8) & 0xFF);
            WriteUInt32(output, 10, (uint)payload.Length);
            Array.Copy(payload, 0, output, SceneMapFormat.HeaderSize, payload.Length);
            return output;
        }

        public static void WriteFile(string path, SceneMapDocument document)
        {
            if (path == null) throw new ArgumentNullException("path");
            File.WriteAllBytes(path, Write(document));
        }

        private static byte[] BuildPayload(scene sceneData, string synthClipPath)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                WriteBool(stream, sceneData.Player);
                WriteString(stream, sceneData.Bgpath, SceneMapFormat.MaxPathUtf8Bytes, SceneMapErrorCode.InvalidPath);
                WriteBool(stream, sceneData.FX1);
                WriteBool(stream, sceneData.Enemy);

                if (sceneData.Enemylist == null)
                {
                    WriteBool(stream, false);
                }
                else
                {
                    WriteBool(stream, true);
                    WriteUInt32(stream, (uint)sceneData.Enemylist.Count);
                    for (int i = 0; i < sceneData.Enemylist.Count; i++)
                    {
                        WriteString(
                            stream,
                            (string)sceneData.Enemylist[i],
                            SceneMapFormat.MaxCollectionItemUtf8Bytes,
                            SceneMapErrorCode.InvalidCollection);
                    }
                }

                WriteBool(stream, sceneData.Beep_bgm);
                WriteString(stream, sceneData.Beep_path, SceneMapFormat.MaxPathUtf8Bytes, SceneMapErrorCode.InvalidPath);
                WriteBool(stream, sceneData.Synth_bgm);
                WriteString(stream, synthClipPath, SceneMapFormat.MaxPathUtf8Bytes, SceneMapErrorCode.InvalidPath);
                WriteBool(stream, sceneData.Pcm_bgm);
                WriteString(stream, sceneData.Text, SceneMapFormat.MaxTextUtf8Bytes, SceneMapErrorCode.InvalidText);
                return stream.ToArray();
            }
        }

        private static void WriteBool(Stream stream, bool value)
        {
            stream.WriteByte(value ? (byte)1 : (byte)0);
        }

        private static void WriteUInt32(Stream stream, uint value)
        {
            stream.WriteByte((byte)(value & 0xFF));
            stream.WriteByte((byte)((value >> 8) & 0xFF));
            stream.WriteByte((byte)((value >> 16) & 0xFF));
            stream.WriteByte((byte)((value >> 24) & 0xFF));
        }

        private static void WriteUInt32(byte[] buffer, int offset, uint value)
        {
            buffer[offset] = (byte)(value & 0xFF);
            buffer[offset + 1] = (byte)((value >> 8) & 0xFF);
            buffer[offset + 2] = (byte)((value >> 16) & 0xFF);
            buffer[offset + 3] = (byte)((value >> 24) & 0xFF);
        }

        private static void WriteString(Stream stream, string value, int maxBytes, SceneMapErrorCode errorCode)
        {
            byte[] bytes;
            try
            {
                bytes = SceneMapFormat.StrictUtf8.GetBytes(value);
            }
            catch (EncoderFallbackException)
            {
                throw new SceneMapFormatException(errorCode, "Value is not valid UTF-16/UTF-8 text.");
            }

            if (bytes.Length > maxBytes)
            {
                throw new SceneMapFormatException(
                    errorCode,
                    "Encoded string exceeds the maximum of " + maxBytes + " UTF-8 bytes.");
            }

            WriteUInt32(stream, (uint)bytes.Length);
            stream.Write(bytes, 0, bytes.Length);
        }
    }
}
