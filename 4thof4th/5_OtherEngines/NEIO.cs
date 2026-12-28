using System;

namespace _4thof4th
{
    // NEIO - No-Ethical Input and Output
    public class NEIO
    {
        private readonly PlatformHostServices services;

        public NEIO() : this(PlatformHostServices.Current)
        {
        }

        internal NEIO(PlatformHostServices services)
        {
            if (services == null) throw new ArgumentNullException("services");
            this.services = services;
        }

        // No implementado en esta version
        public void VoiceGamePadInput()
        {
        }

        public void KeyboardLedsController(int s)
        {
            services.KeyboardLeds.Toggle(s);
        }

        public void RestoreKeyboardLeds()
        {
            services.KeyboardLeds.Restore();
        }

        public SystemInfoLoadResult GetSystemInfo()
        {
            return SystemInfoLoader.LoadWithTimeout(
                services.SystemInfo,
                SystemInfoLoader.DefaultTimeoutMilliseconds);
        }

        public String getUser()
        {
            return services.UserInfo.GetUserName();
        }

        public String[] getRandomNameFiles(int z)
        {
            return services.DesktopFiles.GetRandomFileNames(z);
        }
    }
}
