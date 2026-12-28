using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace _4thof4th
{
    /// <summary>
    /// Windows implementation of the intentional keyboard-lock effect. Captures
    /// each LED's original state before the first toggle and restores it when
    /// the dialogue script finishes, disables the effect or leaves the scene.
    /// </summary>
    internal sealed class WindowsKeyboardLedService : IKeyboardLedService
    {
        private const byte VkNumLock = 0x90;
        private const byte VkCapsLock = 0x14;
        private const byte VkScrollLock = 0x91;
        private const byte ScanCode = 0x45;
        private const uint KeyEventExtendedKey = 0x1;
        private const uint KeyEventKeyUp = 0x2;

        private readonly Dictionary<int, bool> originalStates = new Dictionary<int, bool>();
        private readonly object sync = new object();

        public bool IsSupported { get { return true; } }

        [DllImport("user32.dll")]
        private static extern void keybd_event(
            byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll")]
        private static extern short GetKeyState(int nVirtKey);

        public bool Toggle(int ledIndex)
        {
            byte virtualKey;
            if (!TryMapLed(ledIndex, out virtualKey)) return false;

            lock (sync)
            {
                try
                {
                    if (!originalStates.ContainsKey(ledIndex))
                    {
                        originalStates[ledIndex] = IsToggledOn(virtualKey);
                    }
                    PressVirtualKey(virtualKey);
                    return true;
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        public void Restore()
        {
            lock (sync)
            {
                foreach (KeyValuePair<int, bool> entry in originalStates)
                {
                    byte virtualKey;
                    if (!TryMapLed(entry.Key, out virtualKey)) continue;
                    try
                    {
                        if (IsToggledOn(virtualKey) != entry.Value)
                        {
                            PressVirtualKey(virtualKey);
                        }
                    }
                    catch (Exception)
                    {
                        // Keep attempting the remaining LEDs if a host call fails.
                    }
                }
                originalStates.Clear();
            }
        }

        private static bool TryMapLed(int ledIndex, out byte virtualKey)
        {
            switch (ledIndex)
            {
                case 0: virtualKey = VkNumLock; return true;
                case 1: virtualKey = VkCapsLock; return true;
                case 2: virtualKey = VkScrollLock; return true;
                default: virtualKey = 0; return false;
            }
        }

        private static bool IsToggledOn(byte virtualKey)
        {
            return (GetKeyState(virtualKey) & 1) != 0;
        }

        private static void PressVirtualKey(byte virtualKey)
        {
            keybd_event(virtualKey, ScanCode, KeyEventExtendedKey, UIntPtr.Zero);
            keybd_event(
                virtualKey,
                ScanCode,
                KeyEventExtendedKey | KeyEventKeyUp,
                UIntPtr.Zero);
        }
    }
}
