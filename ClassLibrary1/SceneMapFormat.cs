using System;
using System.Collections;
using System.Text;

namespace Structures
{
    /// <summary>
    /// Defines the versioned, data-only binary scene map format (v1).
    /// The file layout and validation policy are documented in docs/map-format.md.
    /// </summary>
    public static class SceneMapFormat
    {
        public const string MagicText = "USAGIMAP";
        public const ushort CurrentVersion = 1;

        // 8-byte magic + 2-byte version + 4-byte payload length (little endian).
        public const int HeaderSize = 14;

        public const int MaxFileBytes = 1024 * 1024;
        public const int MaxPayloadBytes = MaxFileBytes - HeaderSize;
        public const int MaxPathUtf8Bytes = 260;
        public const int MaxTextUtf8Bytes = 65536;
        public const int MaxCollectionItems = 256;
        public const int MaxCollectionItemUtf8Bytes = 256;

        internal static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);
    }

    public enum SceneMapErrorCode
    {
        InvalidMagic,
        UnsupportedVersion,
        Truncated,
        TrailingData,
        OversizedInput,
        InvalidBoolean,
        InvalidPath,
        InvalidText,
        InvalidCollection,
        InvalidAudioReference
    }

    public sealed class SceneMapFormatException : Exception
    {
        public SceneMapErrorCode Code { get; private set; }

        public SceneMapFormatException(SceneMapErrorCode code, string message)
            : base(message)
        {
            Code = code;
        }
    }

    /// <summary>
    /// Runtime map document. The legacy <see cref="scene"/> layout remains
    /// unchanged for fixture compatibility; the explicit synth-clip reference
    /// lives alongside it and is never overloaded onto beep_path.
    /// </summary>
    public sealed class SceneMapDocument
    {
        private readonly scene sceneData;
        private readonly string synthClipPath;

        public SceneMapDocument(scene sceneData, string synthClipPath)
        {
            if (sceneData == null) throw new ArgumentNullException("sceneData");
            if (synthClipPath == null) throw new ArgumentNullException("synthClipPath");
            this.sceneData = sceneData;
            this.synthClipPath = synthClipPath;
        }

        public scene Scene
        {
            get { return sceneData; }
        }

        public string SynthClipPath
        {
            get { return synthClipPath; }
        }
    }

    internal static class SceneMapValidation
    {
        internal static void ValidatePath(string value, string fieldName, bool allowEmpty)
        {
            if (value == null)
            {
                throw new SceneMapFormatException(SceneMapErrorCode.InvalidPath, fieldName + " must not be null.");
            }

            if (value.Length == 0)
            {
                if (allowEmpty) return;
                throw new SceneMapFormatException(SceneMapErrorCode.InvalidPath, fieldName + " must not be empty.");
            }

            int byteCount;
            try
            {
                byteCount = SceneMapFormat.StrictUtf8.GetByteCount(value);
            }
            catch (EncoderFallbackException)
            {
                throw new SceneMapFormatException(SceneMapErrorCode.InvalidPath, fieldName + " is not valid UTF-16/UTF-8 text.");
            }

            if (byteCount > SceneMapFormat.MaxPathUtf8Bytes)
            {
                throw new SceneMapFormatException(
                    SceneMapErrorCode.InvalidPath,
                    fieldName + " exceeds the maximum path length of " + SceneMapFormat.MaxPathUtf8Bytes + " UTF-8 bytes.");
            }

            if (value[0] == '/' || value[0] == '\\')
            {
                throw new SceneMapFormatException(SceneMapErrorCode.InvalidPath, fieldName + " must be a relative content path.");
            }

            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c == '\0' || char.IsControl(c) || c == ':')
                {
                    throw new SceneMapFormatException(SceneMapErrorCode.InvalidPath, fieldName + " contains an invalid path character.");
                }
            }

            string[] segments = value.Split(new char[] { '/', '\\' });
            for (int i = 0; i < segments.Length; i++)
            {
                string segment = segments[i];
                if (segment.Length == 0 || segment == "." || segment == "..")
                {
                    throw new SceneMapFormatException(
                        SceneMapErrorCode.InvalidPath,
                        fieldName + " contains an empty or traversal path segment.");
                }
            }
        }

        internal static void ValidateAudioPath(string value, string fieldName, bool enabled)
        {
            if (value == null)
            {
                throw new SceneMapFormatException(SceneMapErrorCode.InvalidPath, fieldName + " must not be null.");
            }

            if (value.Length == 0)
            {
                if (enabled)
                {
                    throw new SceneMapFormatException(
                        SceneMapErrorCode.InvalidAudioReference,
                        fieldName + " is required when its audio flag is enabled.");
                }
                return;
            }

            ValidatePath(value, fieldName, false);
        }

        internal static void ValidateText(string value)
        {
            if (value == null)
            {
                throw new SceneMapFormatException(SceneMapErrorCode.InvalidText, "text must not be null.");
            }

            int byteCount;
            try
            {
                byteCount = SceneMapFormat.StrictUtf8.GetByteCount(value);
            }
            catch (EncoderFallbackException)
            {
                throw new SceneMapFormatException(SceneMapErrorCode.InvalidText, "text is not valid UTF-16/UTF-8 text.");
            }

            if (byteCount > SceneMapFormat.MaxTextUtf8Bytes)
            {
                throw new SceneMapFormatException(
                    SceneMapErrorCode.InvalidText,
                    "text exceeds the maximum length of " + SceneMapFormat.MaxTextUtf8Bytes + " UTF-8 bytes.");
            }

            if (value.IndexOf('\0') >= 0)
            {
                throw new SceneMapFormatException(SceneMapErrorCode.InvalidText, "text must not contain NUL characters.");
            }
        }

        internal static void ValidateCollection(ArrayList list)
        {
            if (list == null) return;

            if (list.Count > SceneMapFormat.MaxCollectionItems)
            {
                throw new SceneMapFormatException(
                    SceneMapErrorCode.InvalidCollection,
                    "enemylist exceeds the maximum of " + SceneMapFormat.MaxCollectionItems + " items.");
            }

            for (int i = 0; i < list.Count; i++)
            {
                string item = list[i] as string;
                if (item == null)
                {
                    throw new SceneMapFormatException(
                        SceneMapErrorCode.InvalidCollection,
                        "enemylist v1 only supports string entries.");
                }
                ValidateCollectionItem(item);
            }
        }

        internal static void ValidateCollectionItem(string value)
        {
            if (value == null)
            {
                throw new SceneMapFormatException(SceneMapErrorCode.InvalidCollection, "enemylist item must not be null.");
            }

            int byteCount;
            try
            {
                byteCount = SceneMapFormat.StrictUtf8.GetByteCount(value);
            }
            catch (EncoderFallbackException)
            {
                throw new SceneMapFormatException(SceneMapErrorCode.InvalidCollection, "enemylist item is not valid UTF-16/UTF-8 text.");
            }

            if (byteCount > SceneMapFormat.MaxCollectionItemUtf8Bytes)
            {
                throw new SceneMapFormatException(
                    SceneMapErrorCode.InvalidCollection,
                    "enemylist item exceeds the maximum of " + SceneMapFormat.MaxCollectionItemUtf8Bytes + " UTF-8 bytes.");
            }

            if (value.IndexOf('\0') >= 0)
            {
                throw new SceneMapFormatException(SceneMapErrorCode.InvalidCollection, "enemylist item must not contain NUL characters.");
            }
        }
    }
}
