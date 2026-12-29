using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using _4thof4th;
using _4thof4th.Utils;

namespace CharacterizationTests
{
    internal static class PlatformTests
    {
        public static void Register(List<KeyValuePair<string, Action>> tests)
        {
            tests.AddTest("Platform_GamePaths_uses_portable_map_path_and_rejects_separators", GamePathsUsesPortableMapPath);
            tests.AddTest("Platform_SystemInfoSnapshot_normalizes_missing_and_invalid_values", SystemInfoSnapshotNormalizesValues);
            tests.AddTest("Platform_SystemInfoValueParser_parses_invariant_nonnegative_values", SystemInfoValueParserParsesValues);
            tests.AddTest("Platform_IntroSystemInfoFormatter_preserves_legacy_format", IntroFormatterPreservesLegacyFormat);
            tests.AddTest("Platform_IntroSystemInfoFormatter_handles_unknown_values", IntroFormatterHandlesUnknownValues);
            tests.AddTest("Platform_FallbackSystemInfoProvider_returns_safe_defaults", FallbackProviderReturnsSafeDefaults);
            tests.AddTest("Platform_SystemInfoLoader_returns_fast_provider_result", LoaderReturnsFastResult);
            tests.AddTest("Platform_SystemInfoLoader_falls_back_on_provider_exception", LoaderFallsBackOnException);
            tests.AddTest("Platform_SystemInfoLoader_falls_back_on_timeout", LoaderFallsBackOnTimeout);
            tests.AddTest("Platform_SystemInfoLoader_falls_back_on_null_result", LoaderFallsBackOnNull);
            tests.AddTest("Platform_SystemInfoHardwareMapper_selects_multi_device_records_deterministically", HardwareMapperSelectsMultiDeviceRecords);
            tests.AddTest("Platform_SystemInfoHardwareMapper_handles_missing_null_and_malformed_records", HardwareMapperHandlesMissingAndMalformedRecords);
            tests.AddTest("Platform_GameSource_has_no_direct_SystemManagement_or_RefreshAll", GameSourceHasNoDirectWmiOrRefreshAll);
            tests.AddTest("Platform_DesktopFileService_handles_desktops_counts_and_unicode", DesktopServiceHandlesFiles);
            tests.AddTest("Platform_LegacyConsoleBeepAudioService_validates_and_contains_failures", AudioServiceValidatesAndContainsFailures);
            tests.AddTest("Platform_UnsupportedKeyboardLedService_is_safe_noop", UnsupportedKeyboardServiceIsSafe);
            tests.AddTest("Platform_Dialog_releases_keyboard_control_on_disable_enter_and_dispose", DialogReleasesKeyboardControl);
        }

        private static void GamePathsUsesPortableMapPath()
        {
            Assert.Equal(Path.Combine("maps", "scenetest.ubm"), GamePaths.MapPath("scenetest.ubm"));
            Assert.Throws<ArgumentException>(delegate { GamePaths.MapPath(null); });
            Assert.Throws<ArgumentException>(delegate { GamePaths.MapPath(""); });
            Assert.Throws<ArgumentException>(delegate { GamePaths.MapPath("sub/scenetest.ubm"); });
            Assert.Throws<ArgumentException>(delegate { GamePaths.MapPath("sub\\scenetest.ubm"); });
            Assert.Throws<ArgumentException>(delegate { GamePaths.MapPath(Path.GetFullPath("scenetest.ubm")); });
        }

        private static void SystemInfoSnapshotNormalizesValues()
        {
            SystemInfoSnapshot snapshot = new SystemInfoSnapshot(
                null, "  ", "", " Test CPU ",
                -2, -3, -4, "  PC Corp ", null);
            Assert.Equal(SystemInfoSnapshot.UnknownText, snapshot.BiosVersion);
            Assert.Equal(SystemInfoSnapshot.UnknownText, snapshot.BiosManufacturer);
            Assert.Equal(SystemInfoSnapshot.UnknownText, snapshot.BiosReleaseDate);
            Assert.Equal("Test CPU", snapshot.ProcessorName);
            Assert.Equal(0, snapshot.ProcessorCores);
            Assert.Equal(0, snapshot.ProcessorMaxClockMHz);
            Assert.Equal(0L, snapshot.TotalMemoryBytes);
            Assert.Equal("PC Corp", snapshot.SystemManufacturer);
            Assert.Equal(SystemInfoSnapshot.UnknownText, snapshot.SystemModel);

            SystemInfoSnapshot unknown = SystemInfoSnapshot.CreateUnknown();
            Assert.Equal(SystemInfoSnapshot.UnknownText, unknown.BiosVersion);
            Assert.Equal(0, unknown.ProcessorCores);
            Assert.Equal(0, unknown.ProcessorMaxClockMHz);
            Assert.Equal(0L, unknown.TotalMemoryBytes);
        }

        private static void SystemInfoValueParserParsesValues()
        {
            Assert.Equal(2400, SystemInfoValueParser.ParseNonNegativeInt(" 2400 "));
            Assert.Equal(0, SystemInfoValueParser.ParseNonNegativeInt(""));
            Assert.Equal(0, SystemInfoValueParser.ParseNonNegativeInt("not-a-number"));
            Assert.Equal(0, SystemInfoValueParser.ParseNonNegativeInt("-5"));
            Assert.Equal(0, SystemInfoValueParser.ParseNonNegativeInt("999999999999999999999"));
            Assert.Equal(1073741824L, SystemInfoValueParser.ParseNonNegativeLong("1073741824"));
            Assert.Equal(0L, SystemInfoValueParser.ParseNonNegativeLong("-1"));
            Assert.Equal("alpha", SystemInfoValueParser.SelectOrdinalMinimum("beta", "alpha"));
            Assert.Equal("beta", SystemInfoValueParser.SelectOrdinalMinimum("beta", null));
            Assert.Equal("alpha", SystemInfoValueParser.SelectOrdinalMinimum(null, "alpha"));
        }

        private static void IntroFormatterPreservesLegacyFormat()
        {
            SystemInfoSnapshot snapshot = new SystemInfoSnapshot(
                "1.2.3",
                "BIOS Corp",
                "20240102030405.000000+000",
                "Test CPU",
                4,
                2400,
                8L * 1024L * 1024L * 1024L,
                "PC Corp",
                "Model X");

            IntroSystemInfo info = IntroSystemInfoFormatter.Format(snapshot);
            Assert.Equal(240, info.ClockValue);
            Assert.Equal(310, info.RecommendedClockValue);
            Assert.Equal(8192, info.MemoryMegabytes);
            Assert.Equal(8, info.BootLines.Length);
            Assert.Equal("(C)2024 BIOS Corp\n", info.BootLines[0]);
            Assert.Equal("PC Corp Model X ACPI BIOS Revision: 1.2.3\n", info.BootLines[1]);
            Assert.Equal("CPU: Test CPU\tCount : 4\n", info.BootLines[2]);
            Assert.Equal("Press DEL for run Setup\nPress F8 for BIOS POPUP\n", info.BootLines[3]);
            Assert.Equal("Initializing USB Controller", info.BootLines[4]);
            Assert.Equal(".", info.BootLines[5]);
            Assert.Equal(".", info.BootLines[6]);
            Assert.Equal("Done.\n", info.BootLines[7]);
        }

        private static void IntroFormatterHandlesUnknownValues()
        {
            IntroSystemInfo info = IntroSystemInfoFormatter.Format(null);
            Assert.Equal(0, info.ClockValue);
            Assert.Equal(70, info.RecommendedClockValue);
            Assert.Equal(0, info.MemoryMegabytes);
            Assert.Equal(8, info.BootLines.Length);
            Assert.Equal("(C)Unknown Unknown\n", info.BootLines[0]);
            Assert.Contains("Unknown", info.BootLines[2]);
        }

        private static void FallbackProviderReturnsSafeDefaults()
        {
            SystemInfoSnapshot snapshot = new FallbackSystemInfoProvider().GetSystemInfo();
            Assert.NotNull(snapshot);
            Assert.Equal(SystemInfoSnapshot.UnknownText, snapshot.BiosVersion);
            Assert.Equal(SystemInfoSnapshot.UnknownText, snapshot.ProcessorName);
            Assert.Equal(SystemInfoSnapshot.UnknownText, snapshot.SystemModel);
            Assert.Equal(0, snapshot.ProcessorMaxClockMHz);
            Assert.Equal(0L, snapshot.TotalMemoryBytes);
            Assert.True(snapshot.ProcessorCores >= 1);
        }

        private sealed class DelegateSystemInfoProvider : ISystemInfoProvider
        {
            private readonly Func<SystemInfoSnapshot> action;

            public DelegateSystemInfoProvider(Func<SystemInfoSnapshot> action)
            {
                this.action = action;
            }

            public SystemInfoSnapshot GetSystemInfo()
            {
                return action();
            }
        }

        private static void LoaderReturnsFastResult()
        {
            SystemInfoSnapshot expected = new SystemInfoSnapshot(
                "v", "m", "2020", "cpu", 2, 2000, 1024L, "sys", "model");
            SystemInfoLoadResult result = SystemInfoLoader.LoadWithTimeout(
                new DelegateSystemInfoProvider(delegate { return expected; }), 500);
            Assert.True(result.Succeeded);
            Assert.Null(result.Diagnostic);
            Assert.Equal("cpu", result.Info.ProcessorName);
        }

        private static void LoaderFallsBackOnException()
        {
            SystemInfoLoadResult result = SystemInfoLoader.LoadWithTimeout(
                new DelegateSystemInfoProvider(delegate { throw new InvalidOperationException("boom"); }), 500);
            Assert.False(result.Succeeded);
            Assert.NotNull(result.Diagnostic);
            Assert.Contains("boom", result.Diagnostic);
            Assert.Equal(SystemInfoSnapshot.UnknownText, result.Info.BiosVersion);
        }

        private static void LoaderFallsBackOnTimeout()
        {
            SystemInfoLoadResult result = SystemInfoLoader.LoadWithTimeout(
                new DelegateSystemInfoProvider(delegate
                {
                    Thread.Sleep(300);
                    return SystemInfoSnapshot.CreateUnknown();
                }), 25);
            Assert.False(result.Succeeded);
            Assert.NotNull(result.Diagnostic);
            Assert.Contains("timed out", result.Diagnostic);
            Assert.Equal(SystemInfoSnapshot.UnknownText, result.Info.SystemModel);
        }

        private static void LoaderFallsBackOnNull()
        {
            SystemInfoLoadResult result = SystemInfoLoader.LoadWithTimeout(
                new DelegateSystemInfoProvider(delegate { return null; }), 500);
            Assert.False(result.Succeeded);
            Assert.NotNull(result.Diagnostic);
            Assert.Contains("no data", result.Diagnostic);
        }

        private static void HardwareMapperSelectsMultiDeviceRecords()
        {
            SystemInfoBiosRecord[] bios =
            {
                new SystemInfoBiosRecord { Version = "2.0", Manufacturer = "Zeta", ReleaseDate = "2030" },
                new SystemInfoBiosRecord { Version = "1.0", Manufacturer = "Alpha", ReleaseDate = "2019" }
            };
            SystemInfoProcessorRecord[] cpus =
            {
                new SystemInfoProcessorRecord
                {
                    DeviceId = "CPU1", Name = "Slow CPU", NumberOfCores = "8", MaxClockSpeedMHz = "3200"
                },
                new SystemInfoProcessorRecord
                {
                    DeviceId = "CPU0", Name = "Fast CPU", NumberOfCores = "4", MaxClockSpeedMHz = "2400"
                }
            };
            SystemInfoComputerSystemRecord[] systems =
            {
                new SystemInfoComputerSystemRecord { Manufacturer = "Zeta", Model = "Model Z" },
                new SystemInfoComputerSystemRecord { Manufacturer = "Alpha", Model = "Model A" }
            };

            SystemInfoSnapshot snapshot = SystemInfoHardwareMapper.Map(
                bios, cpus, systems, "8589934592");

            Assert.Equal("1.0", snapshot.BiosVersion);
            Assert.Equal("Alpha", snapshot.BiosManufacturer);
            Assert.Equal("2019", snapshot.BiosReleaseDate);
            Assert.Equal("Fast CPU", snapshot.ProcessorName);
            Assert.Equal(4, snapshot.ProcessorCores);
            Assert.Equal(2400, snapshot.ProcessorMaxClockMHz);
            Assert.Equal(8589934592L, snapshot.TotalMemoryBytes);
            Assert.Equal("Alpha", snapshot.SystemManufacturer);
            Assert.Equal("Model A", snapshot.SystemModel);

            // Reversing enumeration order must not change selection.
            List<SystemInfoProcessorRecord> reversedCpus = new List<SystemInfoProcessorRecord>(cpus);
            reversedCpus.Reverse();
            SystemInfoSnapshot reversed = SystemInfoHardwareMapper.Map(
                null, reversedCpus, null, "8589934592");
            Assert.Equal("Fast CPU", reversed.ProcessorName);
            Assert.Equal(4, reversed.ProcessorCores);
        }

        private static void HardwareMapperHandlesMissingAndMalformedRecords()
        {
            SystemInfoBiosRecord[] bios =
            {
                null,
                new SystemInfoBiosRecord { Version = null, Manufacturer = "  ", ReleaseDate = "20" }
            };
            SystemInfoProcessorRecord[] cpus =
            {
                null,
                new SystemInfoProcessorRecord
                {
                    DeviceId = "CPU0", Name = null, NumberOfCores = "not-a-number", MaxClockSpeedMHz = "-5"
                }
            };
            SystemInfoComputerSystemRecord[] systems =
            {
                null,
                new SystemInfoComputerSystemRecord { Manufacturer = "", Model = "  " }
            };

            SystemInfoSnapshot snapshot = SystemInfoHardwareMapper.Map(
                bios, cpus, systems, "not-bytes");

            Assert.Equal(SystemInfoSnapshot.UnknownText, snapshot.BiosVersion);
            Assert.Equal(SystemInfoSnapshot.UnknownText, snapshot.BiosManufacturer);
            Assert.Equal("20", snapshot.BiosReleaseDate);
            Assert.Equal("(C)Unknown Unknown\n",
                IntroSystemInfoFormatter.Format(snapshot).BootLines[0]);
            Assert.Equal(SystemInfoSnapshot.UnknownText, snapshot.ProcessorName);
            Assert.Equal(0, snapshot.ProcessorCores);
            Assert.Equal(0, snapshot.ProcessorMaxClockMHz);
            Assert.Equal(0L, snapshot.TotalMemoryBytes);
            Assert.Equal(SystemInfoSnapshot.UnknownText, snapshot.SystemManufacturer);
            Assert.Equal(SystemInfoSnapshot.UnknownText, snapshot.SystemModel);

            SystemInfoSnapshot empty = SystemInfoHardwareMapper.Map(null, null, null, null);
            Assert.Equal(SystemInfoSnapshot.UnknownText, empty.BiosVersion);
            Assert.Equal(0, empty.ProcessorCores);
            Assert.Equal(0L, empty.TotalMemoryBytes);
            Assert.Equal("(C)Unknown Unknown\n",
                IntroSystemInfoFormatter.Format(empty).BootLines[0]);
        }

        private static void GameSourceHasNoDirectWmiOrRefreshAll()
        {
            string root = RepositoryFixtures.FindRepoRoot();
            string[] sourceRoots =
            {
                Path.Combine(root, "4thof4th"),
                Path.Combine(root, "UsagiEngine.Core"),
                Path.Combine(root, "UsagiEngine.Platform")
            };
            string[] bannedTokens = { "System.Management", "ManagementObject", "RefreshAll" };
            foreach (string sourceRoot in sourceRoots)
            {
                foreach (string file in Directory.GetFiles(sourceRoot, "*.cs", SearchOption.AllDirectories))
                {
                    string normalized = file.Replace('\\', '/');
                    if (normalized.IndexOf("/bin/", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        normalized.IndexOf("/obj/", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        continue;
                    }
                    string text = File.ReadAllText(file);
                    for (int i = 0; i < bannedTokens.Length; i++)
                    {
                        Assert.False(
                            text.IndexOf(bannedTokens[i], StringComparison.OrdinalIgnoreCase) >= 0,
                            "Unexpected token '" + bannedTokens[i] + "' in " + normalized);
                    }
                }
            }

            string legacyProject = File.ReadAllText(Path.Combine(root, "4thof4th", "4thof4th.csproj"));
            string modernProject = File.ReadAllText(
                Path.Combine(root, "4thof4th.Modern", "4thof4th.Modern.csproj"));
            string platformProject = File.ReadAllText(
                Path.Combine(root, "UsagiEngine.Platform", "UsagiEngine.Platform.csproj"));
            Assert.False(legacyProject.IndexOf("System.Management", StringComparison.OrdinalIgnoreCase) >= 0);
            Assert.False(modernProject.IndexOf("System.Management", StringComparison.OrdinalIgnoreCase) >= 0);
            Assert.Contains("UsagiEngine.Platform", legacyProject);
            Assert.Contains("UsagiEngine.Platform", modernProject);
            Assert.Contains("Hardware.Info", platformProject);
            Assert.Contains("110.0.0.1", platformProject);

            string provider = File.ReadAllText(
                Path.Combine(root, "UsagiEngine.Platform", "HardwareInfoSystemInfoProvider.cs"));
            Assert.Contains("RefreshBIOSList", provider);
            Assert.Contains("RefreshCPUList", provider);
            Assert.Contains("RefreshComputerSystemList", provider);
            Assert.Contains("RefreshMemoryStatus", provider);
            Assert.False(provider.IndexOf("RefreshAll", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static void DesktopServiceHandlesFiles()
        {
            string root = Path.Combine(Path.GetTempPath(), "usagi-platform-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                int seed = 12345;
                DesktopFileService service = new DesktopFileService(delegate { return root; }, new Random(seed));
                Assert.Equal(0, service.GetRandomFileNames(3).Length);
                Assert.Equal(0, service.GetRandomFileNames(0).Length);
                Assert.Equal(0, service.GetRandomFileNames(-1).Length);

                File.WriteAllText(Path.Combine(root, "alpha.txt"), "");
                File.WriteAllText(Path.Combine(root, "archivo ñandú.txt"), "");
                string[] names = service.GetRandomFileNames(5);
                Assert.Equal(5, names.Length);
                for (int i = 0; i < names.Length; i++)
                {
                    Assert.True(names[i] == "alpha.txt" || names[i] == "archivo ñandú.txt",
                        "Unexpected desktop file name: " + names[i]);
                    Assert.True(names[i].Length > 0);
                }

                string notDirectory = Path.Combine(root, "alpha.txt");
                DesktopFileService invalidService = new DesktopFileService(
                    delegate { return notDirectory; }, new Random(seed));
                Assert.Equal(0, invalidService.GetRandomFileNames(2).Length);

                DesktopFileService emptyPathService = new DesktopFileService(
                    delegate { return ""; }, new Random(seed));
                Assert.Equal(0, emptyPathService.GetRandomFileNames(2).Length);
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        private static bool WaitUntil(Func<bool> condition, int timeoutMilliseconds)
        {
            long deadline = Environment.TickCount + timeoutMilliseconds;
            while (Environment.TickCount < deadline)
            {
                if (condition()) return true;
                Thread.Sleep(5);
            }
            return condition();
        }

        private static void AudioServiceValidatesAndContainsFailures()
        {
            int calls = 0;
            LegacyConsoleBeepAudioService invalid = new LegacyConsoleBeepAudioService(
                true, delegate(int f, int d) { calls++; });
            invalid.PlayNotes(null);
            Assert.NotNull(invalid.LastError);
            invalid.PlayNotes(new int[1, 3]);
            Assert.NotNull(invalid.LastError);
            invalid.PlayNotes(new int[,] { { 0, 10 } });
            Assert.NotNull(invalid.LastError);
            invalid.PlayNotes(new int[,] { { 80, 0 } });
            Assert.NotNull(invalid.LastError);
            Assert.Equal(0, calls);

            bool called = false;
            LegacyConsoleBeepAudioService success = new LegacyConsoleBeepAudioService(
                true, delegate(int f, int d)
                {
                    if (f == 80 && d == 100) called = true;
                });
            success.PlayNotes(new int[,] { { 80, 100 } });
            Assert.True(WaitUntil(delegate { return called; }, 2000));
            Assert.Null(success.LastError);

            bool failedCalled = false;
            LegacyConsoleBeepAudioService failing = new LegacyConsoleBeepAudioService(
                true, delegate(int f, int d)
                {
                    failedCalled = true;
                    throw new InvalidOperationException("device failed");
                });
            failing.PlayNotes(new int[,] { { 80, 100 } });
            Assert.True(WaitUntil(delegate { return failedCalled && failing.LastError != null; }, 2000));
            Assert.Contains("device failed", failing.LastError);

            int unsupportedCalls = 0;
            LegacyConsoleBeepAudioService unsupported = new LegacyConsoleBeepAudioService(
                false, delegate(int f, int d) { unsupportedCalls++; });
            Assert.False(unsupported.IsSupported);
            unsupported.PlayNotes(new int[,] { { 80, 100 } });
            Assert.Equal(0, unsupportedCalls);
            Assert.NotNull(unsupported.LastError);

            SilentRetroAudioService silent = new SilentRetroAudioService();
            Assert.False(silent.IsSupported);
            silent.PlayNotes(null);
        }

        private static void UnsupportedKeyboardServiceIsSafe()
        {
            UnsupportedKeyboardLedService service = new UnsupportedKeyboardLedService();
            Assert.False(service.IsSupported);
            Assert.False(service.Toggle(0));
            Assert.False(service.Toggle(99));
            service.Restore();
        }

        private static void DialogReleasesKeyboardControl()
        {
            NEIO.KeyboardLedRestoreCount = 0;
            Dialog disabled = new Dialog(new GraphicsDevice(), "");
            disabled.usagiscript("_us_kbr_en");
            Assert.Equal(0, NEIO.KeyboardLedRestoreCount);
            disabled.usagiscript("_us_kbr_dis");
            Assert.Equal(1, NEIO.KeyboardLedRestoreCount);
            disabled.usagiscript("_us_kbr_dis");
            Assert.Equal(1, NEIO.KeyboardLedRestoreCount);

            Dialog disposed = new Dialog(new GraphicsDevice(), "");
            disposed.usagiscript("_us_kbr_en");
            disposed.Dispose();
            Assert.Equal(2, NEIO.KeyboardLedRestoreCount);
            disposed.Dispose();
            Assert.Equal(2, NEIO.KeyboardLedRestoreCount);

            Dialog skipped = new Dialog(new GraphicsDevice(), "");
            skipped.usagiscript("_us_kbr_en");
            Assert.True(skipped.Update(
                new GameTime(TimeSpan.FromSeconds(1)), new KeyboardState(Keys.Enter)));
            Assert.Equal(3, NEIO.KeyboardLedRestoreCount);
        }
    }
}
