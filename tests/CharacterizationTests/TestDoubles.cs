using System.Collections.Generic;
using Microsoft.Xna.Framework.Input;

// Test doubles for the host OS / audio boundary used by Dialog. They replace
// only the side-effecting production classes, which are not compiled into the
// test assembly (no user32, WMI, Console.Beep or filesystem access).

namespace _4thof4th
{
    public class NEIO
    {
        public static string UserName = "test-user";
        public static string[] FilesToReturn = { "alpha", "beta", "gamma", "delta", "epsilon" };
        public static int LastRequestedFileCount = -1;
        public static List<int> KeyboardLedRequests = new List<int>();
        public static int KeyboardLedRestoreCount = 0;
        public static SystemInfoLoadResult SystemInfoResult = CreateDefaultSystemInfo();

        public static SystemInfoLoadResult CreateDefaultSystemInfo()
        {
            return SystemInfoLoadResult.Success(new SystemInfoSnapshot(
                "1.2.3", "BIOS Corp", "20240102030405.000000+000", "Test CPU",
                4, 2400, 8L * 1024L * 1024L * 1024L, "PC Corp", "Model X"));
        }

        public SystemInfoLoadResult GetSystemInfo()
        {
            return SystemInfoResult;
        }

        public void KeyboardLedsController(int s)
        {
            KeyboardLedRequests.Add(s);
        }

        public void RestoreKeyboardLeds()
        {
            KeyboardLedRestoreCount++;
        }

        public string getUser()
        {
            return UserName;
        }

        public string[] getRandomNameFiles(int z)
        {
            LastRequestedFileCount = z;
            return (string[])FilesToReturn.Clone();
        }

        public void VoiceGamePadInput()
        {
        }
    }

    internal static class NeoRetroAudioEngine
    {
        public static List<int[,]> BeepSheets = new List<int[,]>();
        public static int StopCount = 0;
        public static int ShutdownCount = 0;

        public static void beeperengine(int[,] sheet)
        {
            BeepSheets.Add(sheet);
        }

        public static void Stop()
        {
            StopCount++;
        }

        public static void Shutdown()
        {
            ShutdownCount++;
        }
    }
}

namespace CharacterizationTests
{
    internal static class TestEnvironment
    {
        public static void Reset()
        {
            Keyboard.Current = new KeyboardState();
            _4thof4th.NEIO.UserName = "test-user";
            _4thof4th.NEIO.FilesToReturn = new[] { "alpha", "beta", "gamma", "delta", "epsilon" };
            _4thof4th.NEIO.LastRequestedFileCount = -1;
            _4thof4th.NEIO.KeyboardLedRequests.Clear();
            _4thof4th.NEIO.KeyboardLedRestoreCount = 0;
            _4thof4th.NEIO.SystemInfoResult = _4thof4th.NEIO.CreateDefaultSystemInfo();
            _4thof4th.Utils.CollisionSettings.Mode = _4thof4th.Utils.CollisionMode.Circle;
            _4thof4th.NeoRetroAudioEngine.BeepSheets.Clear();
            _4thof4th.NeoRetroAudioEngine.StopCount = 0;
            _4thof4th.NeoRetroAudioEngine.ShutdownCount = 0;
        }
    }
}
