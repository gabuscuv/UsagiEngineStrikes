using System;
using System.Runtime.CompilerServices;

namespace _4thof4th
{
    /// <summary>
    /// Owns the single set of platform boundary services for the process.
    /// Windows gets the legacy WMI/user32/Console.Beep implementations; other
    /// DesktopGL targets get safe no-op/fallback implementations.
    /// </summary>
    public sealed class PlatformHostServices
    {
        private static readonly PlatformHostServices current = CreateDefault();

        public ISystemInfoProvider SystemInfo { get; private set; }
        public IKeyboardLedService KeyboardLeds { get; private set; }
        public IDesktopFileService DesktopFiles { get; private set; }
        public IUserInfoProvider UserInfo { get; private set; }
        public IRetroAudioService Audio { get; private set; }

        public static PlatformHostServices Current { get { return current; } }

        public static bool IsWindows
        {
            get { return Environment.OSVersion.Platform == PlatformID.Win32NT; }
        }

        private PlatformHostServices(
            ISystemInfoProvider systemInfo,
            IKeyboardLedService keyboardLeds,
            IDesktopFileService desktopFiles,
            IUserInfoProvider userInfo,
            IRetroAudioService audio)
        {
            SystemInfo = systemInfo;
            KeyboardLeds = keyboardLeds;
            DesktopFiles = desktopFiles;
            UserInfo = userInfo;
            Audio = audio;
        }

        private static PlatformHostServices CreateDefault()
        {
            if (IsWindows)
            {
                return CreateWindows();
            }

            return new PlatformHostServices(
                new FallbackSystemInfoProvider(),
                new UnsupportedKeyboardLedService(),
                new DesktopFileService(),
                new EnvironmentUserInfoProvider(),
                new SilentRetroAudioService());
        }

        // Kept out of line so non-Windows runtimes do not need to resolve the
        // System.Management/user32-backed implementation types.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static PlatformHostServices CreateWindows()
        {
            return new PlatformHostServices(
                new LegacyWmiSystemInfoProvider(),
                new WindowsKeyboardLedService(),
                new DesktopFileService(),
                new EnvironmentUserInfoProvider(),
                new LegacyConsoleBeepAudioService());
        }
    }
}
