using System;
using System.Runtime.CompilerServices;

namespace _4thof4th
{
    /// <summary>
    /// Owns the single set of platform boundary services for the process.
    /// All platforms use the Hardware.Info system-info provider and the shared
    /// PC Speaker mixer through MonoGame streaming audio; Windows adds the
    /// user32 keyboard-LED adapter with a safe no-op elsewhere.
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
                new HardwareInfoSystemInfoProvider(),
                new UnsupportedKeyboardLedService(),
                new DesktopFileService(),
                new EnvironmentUserInfoProvider(),
                new MonoGameRetroAudioService());
        }

        // Kept out of line so non-Windows runtimes do not need to resolve the
        // Windows user32 adapter types.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static PlatformHostServices CreateWindows()
        {
            return new PlatformHostServices(
                new HardwareInfoSystemInfoProvider(),
                new WindowsKeyboardLedService(),
                new DesktopFileService(),
                new EnvironmentUserInfoProvider(),
                new MonoGameRetroAudioService());
        }
    }
}
