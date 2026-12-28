using System;
using System.IO;
using System.Security;

namespace Structures
{
    public enum SceneMapLoadStatus
    {
        Success,
        MissingMap,
        UnreadableMap,
        InvalidMap,
        UnsupportedMapVersion,
        InvalidPath
    }

    /// <summary>
    /// Explicit result of loading a runtime map file. Failure results carry a
    /// presentation-safe diagnostic message and, for format errors, the
    /// underlying schema error code. They never expose a partial document.
    /// </summary>
    public sealed class SceneMapLoadResult
    {
        public SceneMapLoadStatus Status { get; private set; }
        public SceneMapDocument Document { get; private set; }
        public string ErrorMessage { get; private set; }
        public SceneMapErrorCode? FormatErrorCode { get; private set; }

        public bool Succeeded
        {
            get { return Status == SceneMapLoadStatus.Success && Document != null; }
        }

        private SceneMapLoadResult(
            SceneMapLoadStatus status,
            SceneMapDocument document,
            string errorMessage,
            SceneMapErrorCode? formatErrorCode)
        {
            Status = status;
            Document = document;
            ErrorMessage = errorMessage;
            FormatErrorCode = formatErrorCode;
        }

        internal static SceneMapLoadResult Success(SceneMapDocument document)
        {
            if (document == null) throw new ArgumentNullException("document");
            return new SceneMapLoadResult(SceneMapLoadStatus.Success, document, null, null);
        }

        internal static SceneMapLoadResult Failure(
            SceneMapLoadStatus status,
            string errorMessage,
            SceneMapErrorCode? formatErrorCode)
        {
            if (status == SceneMapLoadStatus.Success)
            {
                throw new ArgumentException("Failure status must not be Success.", "status");
            }
            if (string.IsNullOrEmpty(errorMessage))
            {
                throw new ArgumentException("Failure result must carry diagnostic information.", "errorMessage");
            }
            return new SceneMapLoadResult(status, null, errorMessage, formatErrorCode);
        }
    }

    /// <summary>
    /// Loads a versioned binary map file and translates expected filesystem
    /// and format failures into explicit results. Unexpected exceptions are
    /// not caught here.
    /// </summary>
    public static class SceneMapLoader
    {
        public static SceneMapLoadResult LoadFile(string path)
        {
            if (string.IsNullOrEmpty(path) || path.Trim().Length == 0)
            {
                return SceneMapLoadResult.Failure(
                    SceneMapLoadStatus.InvalidPath,
                    "Map path is empty.",
                    null);
            }

            try
            {
                SceneMapDocument document = SceneMapReader.ReadFile(path);
                return SceneMapLoadResult.Success(document);
            }
            catch (SceneMapFormatException ex)
            {
                if (ex.Code == SceneMapErrorCode.UnsupportedVersion)
                {
                    return SceneMapLoadResult.Failure(
                        SceneMapLoadStatus.UnsupportedMapVersion,
                        ex.Message,
                        ex.Code);
                }
                return SceneMapLoadResult.Failure(
                    SceneMapLoadStatus.InvalidMap,
                    ex.Message,
                    ex.Code);
            }
            catch (FileNotFoundException ex)
            {
                return SceneMapLoadResult.Failure(
                    SceneMapLoadStatus.MissingMap,
                    "Map file was not found: " + ex.Message,
                    null);
            }
            catch (DirectoryNotFoundException ex)
            {
                return SceneMapLoadResult.Failure(
                    SceneMapLoadStatus.MissingMap,
                    "Map directory was not found: " + ex.Message,
                    null);
            }
            catch (PathTooLongException ex)
            {
                return SceneMapLoadResult.Failure(
                    SceneMapLoadStatus.InvalidPath,
                    "Map path is too long: " + ex.Message,
                    null);
            }
            catch (UnauthorizedAccessException ex)
            {
                return SceneMapLoadResult.Failure(
                    SceneMapLoadStatus.UnreadableMap,
                    "Map file could not be read: " + ex.Message,
                    null);
            }
            catch (SecurityException ex)
            {
                return SceneMapLoadResult.Failure(
                    SceneMapLoadStatus.UnreadableMap,
                    "Map file access was denied: " + ex.Message,
                    null);
            }
            catch (IOException ex)
            {
                return SceneMapLoadResult.Failure(
                    SceneMapLoadStatus.UnreadableMap,
                    "Map file could not be read: " + ex.Message,
                    null);
            }
            catch (NotSupportedException ex)
            {
                return SceneMapLoadResult.Failure(
                    SceneMapLoadStatus.InvalidPath,
                    "Map path is not valid: " + ex.Message,
                    null);
            }
            catch (ArgumentException ex)
            {
                return SceneMapLoadResult.Failure(
                    SceneMapLoadStatus.InvalidPath,
                    "Map path is not valid: " + ex.Message,
                    null);
            }
        }
    }
}
