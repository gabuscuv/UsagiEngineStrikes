using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security;
using System.Threading.Tasks;

namespace _4thof4th
{
    public interface ISystemInfoProvider
    {
        SystemInfoSnapshot GetSystemInfo();
    }

    public interface IKeyboardLedService
    {
        bool IsSupported { get; }
        bool Toggle(int ledIndex);
        void Restore();
    }

    public interface IDesktopFileService
    {
        string[] GetRandomFileNames(int count);
    }

    public interface IUserInfoProvider
    {
        string GetUserName();
    }

    public interface IRetroAudioService : IDisposable
    {
        bool IsSupported { get; }
        string LastError { get; }
        float Volume { get; set; }
        bool IsMuted { get; set; }
        bool FmSynthAvailable { get; }
        string FmSynthDiagnostic { get; }
        float FmVolume { get; set; }
        bool FmMuted { get; set; }
        void PlayNotes(int[,] sheet);
        void PlayFmClip(FmClip clip);
        void StopFm();
        void Stop();
    }

    /// <summary>
    /// Validated, presentation-independent hardware information used by the
    /// intro. Missing or invalid values are normalised to deterministic
    /// defaults instead of leaking positional WMI strings into the UI.
    /// </summary>
    public sealed class SystemInfoSnapshot
    {
        public const string UnknownText = "Unknown";

        public string BiosVersion { get; private set; }
        public string BiosManufacturer { get; private set; }
        public string BiosReleaseDate { get; private set; }
        public string ProcessorName { get; private set; }
        public int ProcessorCores { get; private set; }
        public int ProcessorMaxClockMHz { get; private set; }
        public long TotalMemoryBytes { get; private set; }
        public string SystemManufacturer { get; private set; }
        public string SystemModel { get; private set; }

        public SystemInfoSnapshot(
            string biosVersion,
            string biosManufacturer,
            string biosReleaseDate,
            string processorName,
            int processorCores,
            int processorMaxClockMHz,
            long totalMemoryBytes,
            string systemManufacturer,
            string systemModel)
        {
            BiosVersion = NormalizeText(biosVersion);
            BiosManufacturer = NormalizeText(biosManufacturer);
            BiosReleaseDate = NormalizeText(biosReleaseDate);
            ProcessorName = NormalizeText(processorName);
            ProcessorCores = processorCores < 0 ? 0 : processorCores;
            ProcessorMaxClockMHz = processorMaxClockMHz < 0 ? 0 : processorMaxClockMHz;
            TotalMemoryBytes = totalMemoryBytes < 0 ? 0 : totalMemoryBytes;
            SystemManufacturer = NormalizeText(systemManufacturer);
            SystemModel = NormalizeText(systemModel);
        }

        public static SystemInfoSnapshot CreateUnknown()
        {
            return new SystemInfoSnapshot(
                UnknownText, UnknownText, UnknownText, UnknownText,
                0, 0, 0, UnknownText, UnknownText);
        }

        public static string NormalizeText(string value)
        {
            if (value == null) return UnknownText;
            string trimmed = value.Trim();
            return trimmed.Length == 0 ? UnknownText : trimmed;
        }
    }

    public static class SystemInfoValueParser
    {
        public static int ParseNonNegativeInt(string value)
        {
            if (string.IsNullOrEmpty(value)) return 0;
            int parsed;
            if (!int.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
            {
                return 0;
            }
            return parsed < 0 ? 0 : parsed;
        }

        public static long ParseNonNegativeLong(string value)
        {
            if (string.IsNullOrEmpty(value)) return 0;
            long parsed;
            if (!long.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
            {
                return 0;
            }
            return parsed < 0 ? 0 : parsed;
        }

        public static string SelectOrdinalMinimum(string current, string candidate)
        {
            if (string.IsNullOrEmpty(current)) return candidate;
            if (string.IsNullOrEmpty(candidate)) return current;
            return string.CompareOrdinal(candidate, current) < 0 ? candidate : current;
        }
    }

    public sealed class FallbackSystemInfoProvider : ISystemInfoProvider
    {
        public SystemInfoSnapshot GetSystemInfo()
        {
            int cores = Environment.ProcessorCount;
            if (cores < 1) cores = 1;
            return new SystemInfoSnapshot(
                SystemInfoSnapshot.UnknownText,
                SystemInfoSnapshot.UnknownText,
                SystemInfoSnapshot.UnknownText,
                SystemInfoSnapshot.UnknownText,
                cores,
                0,
                0,
                SystemInfoSnapshot.UnknownText,
                SystemInfoSnapshot.UnknownText);
        }
    }

    public sealed class SystemInfoLoadResult
    {
        public SystemInfoSnapshot Info { get; private set; }
        public bool Succeeded { get; private set; }
        public string Diagnostic { get; private set; }

        private SystemInfoLoadResult(SystemInfoSnapshot info, bool succeeded, string diagnostic)
        {
            Info = info;
            Succeeded = succeeded;
            Diagnostic = diagnostic;
        }

        internal static SystemInfoLoadResult Success(SystemInfoSnapshot info)
        {
            return new SystemInfoLoadResult(info, true, null);
        }

        internal static SystemInfoLoadResult Failure(string diagnostic)
        {
            return new SystemInfoLoadResult(SystemInfoSnapshot.CreateUnknown(), false, diagnostic);
        }
    }

    /// <summary>
    /// Runs hardware discovery off the caller thread with a bounded wait so a
    /// slow or failing provider cannot block startup indefinitely. Expected
    /// provider failures produce deterministic fallback data plus a diagnostic.
    /// </summary>
    public static class SystemInfoLoader
    {
        public const int DefaultTimeoutMilliseconds = 1500;

        public static SystemInfoLoadResult LoadWithTimeout(
            ISystemInfoProvider provider,
            int timeoutMilliseconds)
        {
            if (timeoutMilliseconds <= 0)
            {
                throw new ArgumentOutOfRangeException("timeoutMilliseconds");
            }
            if (provider == null)
            {
                return SystemInfoLoadResult.Failure("No system information provider is configured.");
            }

            Task<SystemInfoSnapshot> task;
            try
            {
                task = Task.Run<SystemInfoSnapshot>(delegate { return provider.GetSystemInfo(); });
            }
            catch (Exception ex)
            {
                return SystemInfoLoadResult.Failure(
                    "System information provider could not be started: " + ex.Message);
            }

            try
            {
                if (!task.Wait(timeoutMilliseconds))
                {
                    return SystemInfoLoadResult.Failure(
                        "System information provider timed out after " + timeoutMilliseconds + " ms.");
                }
            }
            catch (AggregateException ex)
            {
                return SystemInfoLoadResult.Failure(
                    "System information provider failed: " + ex.GetBaseException().Message);
            }

            try
            {
                SystemInfoSnapshot snapshot = task.Result;
                if (snapshot == null)
                {
                    return SystemInfoLoadResult.Failure("System information provider returned no data.");
                }
                return SystemInfoLoadResult.Success(snapshot);
            }
            catch (AggregateException ex)
            {
                return SystemInfoLoadResult.Failure(
                    "System information provider failed: " + ex.GetBaseException().Message);
            }
        }
    }

    public sealed class IntroSystemInfo
    {
        public string[] BootLines { get; private set; }
        public int ClockValue { get; private set; }
        public int RecommendedClockValue { get; private set; }
        public int MemoryMegabytes { get; private set; }

        internal IntroSystemInfo(
            string[] bootLines,
            int clockValue,
            int recommendedClockValue,
            int memoryMegabytes)
        {
            BootLines = bootLines;
            ClockValue = clockValue;
            RecommendedClockValue = recommendedClockValue;
            MemoryMegabytes = memoryMegabytes;
        }
    }

    /// <summary>
    /// Converts validated system information into the legacy intro text and
    /// numeric values. Truncation and parsing quirks live here rather than in
    /// the OS provider.
    /// </summary>
    public static class IntroSystemInfoFormatter
    {
        public static IntroSystemInfo Format(SystemInfoSnapshot info)
        {
            if (info == null) info = SystemInfoSnapshot.CreateUnknown();

            string biosYear = ExtractBiosYear(info.BiosReleaseDate);
            int clockValue = info.ProcessorMaxClockMHz / 10;
            int recommendedClock = clockValue + 70;
            long memoryMegabytes = info.TotalMemoryBytes / (1024L * 1024L);
            int memory = memoryMegabytes > int.MaxValue ? int.MaxValue : (int)memoryMegabytes;

            string[] bootLines = new string[]
            {
                "(C)" + biosYear + " " + info.BiosManufacturer + "\n",
                info.SystemManufacturer + " " + info.SystemModel +
                    " ACPI BIOS Revision: " + info.BiosVersion + "\n",
                "CPU: " + info.ProcessorName + "\tCount : " + info.ProcessorCores + "\n",
                "Press DEL for run Setup\nPress F8 for BIOS POPUP\n",
                "Initializing USB Controller",
                ".",
                ".",
                "Done.\n"
            };

            return new IntroSystemInfo(bootLines, clockValue, recommendedClock, memory);
        }

        public static string ExtractBiosYear(string releaseDate)
        {
            if (string.IsNullOrEmpty(releaseDate) || releaseDate.Length < 4)
            {
                return SystemInfoSnapshot.UnknownText;
            }
            for (int i = 0; i < 4; i++)
            {
                if (!char.IsDigit(releaseDate[i]))
                {
                    return SystemInfoSnapshot.UnknownText;
                }
            }
            return releaseDate.Substring(0, 4);
        }
    }

    public sealed class UnsupportedKeyboardLedService : IKeyboardLedService
    {
        public bool IsSupported { get { return false; } }
        public bool Toggle(int ledIndex) { return false; }
        public void Restore() { }
    }

    public sealed class EnvironmentUserInfoProvider : IUserInfoProvider
    {
        public string GetUserName()
        {
            string user = Environment.UserName;
            return string.IsNullOrEmpty(user) ? SystemInfoSnapshot.UnknownText : user;
        }
    }

    /// <summary>
    /// Reads desktop file names only when an explicit dialogue script command
    /// requests them. Returns base names (never full paths), deterministic
    /// directory ordering, and an empty array on missing/inaccessible folders.
    /// </summary>
    public sealed class DesktopFileService : IDesktopFileService
    {
        private readonly Func<string> desktopDirectoryProvider;
        private readonly Random random;

        public DesktopFileService()
            : this(GetDefaultDesktopDirectory, new Random())
        {
        }

        public DesktopFileService(Func<string> desktopDirectoryProvider, Random random)
        {
            if (desktopDirectoryProvider == null) throw new ArgumentNullException("desktopDirectoryProvider");
            if (random == null) throw new ArgumentNullException("random");
            this.desktopDirectoryProvider = desktopDirectoryProvider;
            this.random = random;
        }

        private static string GetDefaultDesktopDirectory()
        {
            string path = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (string.IsNullOrEmpty(path))
            {
                path = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            }
            return path;
        }

        public string[] GetRandomFileNames(int count)
        {
            if (count <= 0) return new string[0];

            string directory;
            try
            {
                directory = desktopDirectoryProvider();
            }
            catch (Exception ex)
            {
                if (IsFilesystemFailure(ex)) return new string[0];
                throw;
            }
            if (string.IsNullOrEmpty(directory)) return new string[0];

            string[] files;
            try
            {
                files = Directory.GetFiles(directory);
            }
            catch (Exception ex)
            {
                if (IsFilesystemFailure(ex)) return new string[0];
                throw;
            }

            List<string> names = new List<string>();
            for (int i = 0; i < files.Length; i++)
            {
                string name = Path.GetFileName(files[i]);
                if (!string.IsNullOrEmpty(name)) names.Add(name);
            }
            if (names.Count == 0) return new string[0];
            names.Sort(StringComparer.Ordinal);

            string[] result = new string[count];
            for (int i = 0; i < count; i++)
            {
                result[i] = names[random.Next(names.Count)];
            }
            return result;
        }

        private static bool IsFilesystemFailure(Exception ex)
        {
            return ex is IOException
                || ex is UnauthorizedAccessException
                || ex is SecurityException
                || ex is ArgumentException
                || ex is NotSupportedException;
        }
    }

    public static class NoteSheetValidator
    {
        public static bool TryValidate(int[,] sheet, out string error)
        {
            return RetroAudioContract.TryValidateNoteSheet(sheet, out error);
        }
    }

    public sealed class SilentRetroAudioService : IRetroAudioService
    {
        public bool IsSupported { get { return false; } }
        public string LastError { get { return null; } }
        public float Volume { get; set; }
        public bool IsMuted { get; set; }
        public bool FmSynthAvailable { get { return false; } }
        public string FmSynthDiagnostic { get { return "FM synthesis stubbed (silent) on this host."; } }
        public float FmVolume { get; set; }
        public bool FmMuted { get; set; }
        public void PlayNotes(int[,] sheet) { }
        public void PlayFmClip(FmClip clip) { }
        public void StopFm() { }
        public void Stop() { }
        public void Dispose() { }
    }
}
