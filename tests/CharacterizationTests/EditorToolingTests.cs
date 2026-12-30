using System;
using System.Collections.Generic;
using System.IO;

namespace CharacterizationTests
{
    internal static class EditorToolingTests
    {
        public static void Register(List<KeyValuePair<string, Action>> tests)
        {
            tests.AddTest("EditorTooling_projects_adapters_allowlists_and_notices_are_wired", ProjectsAdaptersAllowlistsAndNotices);
        }

        private static string RepoRoot()
        {
            return RepositoryFixtures.FindRepoRoot();
        }

        private static string ReadRepoFile(string relativePath)
        {
            string path = Path.Combine(RepoRoot(), relativePath.Replace('\\', '/'));
            Assert.True(File.Exists(path), "expected repository file: " + relativePath);
            return File.ReadAllText(path);
        }

        private static void ProjectsAdaptersAllowlistsAndNotices()
        {
            string coreProject = ReadRepoFile("UsagiEngine.Core/UsagiEngine.Core.csproj");
            Assert.True(coreProject.IndexOf("MonoGame", StringComparison.OrdinalIgnoreCase) < 0,
                "Core must not reference MonoGame");
            Assert.True(coreProject.IndexOf("ImGui", StringComparison.OrdinalIgnoreCase) < 0,
                "Core must not reference ImGui");

            string toolsProject = ReadRepoFile("UsagiEngine.Tools/UsagiEngine.Tools.csproj");
            Assert.Contains("<TargetFramework>netstandard2.0</TargetFramework>", toolsProject);
            Assert.Contains("Include=\"ImGui.NET\" Version=\"1.91.6.1\"", toolsProject);
            Assert.True(toolsProject.IndexOf("MonoGame", StringComparison.OrdinalIgnoreCase) < 0,
                "shared tools UI must not reference MonoGame");

            string modernProject = ReadRepoFile("4thof4th.Modern/4thof4th.Modern.csproj");
            Assert.Contains("Condition=\"'$(UsagiTools)' == 'true'\"", modernProject);
            Assert.Contains("USAGI_TOOLS", modernProject);
            Assert.Contains("UsagiEngine.MonoGame38", modernProject);
            Assert.Contains("UsagiEngine.Tools", modernProject);
            Assert.Contains("ImGui.NET", modernProject);
            Assert.Contains("bin-tools", modernProject);

            string legacyProject = ReadRepoFile("4thof4th/4thof4th.csproj");
            Assert.Contains("Condition=\"'$(UsagiTools)' == 'true'\"", legacyProject);
            Assert.Contains("USAGI_TOOLS", legacyProject);
            Assert.Contains("UsagiEngine.MonoGame36", legacyProject);
            Assert.Contains("UsagiEngine.Tools", legacyProject);
            Assert.Contains("ImGui.NET", legacyProject);
            Assert.Contains("CopyEditorToolsRuntime", legacyProject);
            Assert.Contains("bin-tools", legacyProject);

            string modernAdapter = ReadRepoFile("UsagiEngine.MonoGame38/ImGuiHostAdapter.cs");
            string legacyAdapter = ReadRepoFile("UsagiEngine.MonoGame36/ImGuiHostAdapter.cs");
            Assert.Contains("MonoGame 3.8", modernAdapter);
            Assert.Contains("MonoGame 3.6", legacyAdapter);
            Assert.True(modernAdapter.IndexOf("IniFilename", StringComparison.Ordinal) >= 0,
                "host adapter disables imgui.ini side effects");
            Assert.True(modernAdapter.IndexOf("DeviceReset", StringComparison.Ordinal) >= 0,
                "host renderer handles device reset resource rebuild");
            Assert.True(modernAdapter.IndexOf("BlendState.NonPremultiplied", StringComparison.Ordinal) >= 0,
                "host renderer sets explicit blend/draw state");
            Assert.True(modernAdapter.IndexOf("savedViewport", StringComparison.Ordinal) >= 0,
                "host renderer saves and restores graphics state");
            Assert.True(legacyAdapter.IndexOf("savedViewport", StringComparison.Ordinal) >= 0,
                "legacy host renderer saves and restores graphics state");
            Assert.True(modernAdapter.IndexOf("IsMouseVisible", StringComparison.Ordinal) >= 0,
                "modern host shows the cursor while the editor overlay is open");
            Assert.True(legacyAdapter.IndexOf("IsMouseVisible", StringComparison.Ordinal) >= 0,
                "legacy host shows the cursor while the editor overlay is open");
            Assert.True(modernAdapter.IndexOf("previousMouseVisible", StringComparison.Ordinal) >= 0,
                "modern host restores previous cursor visibility");
            Assert.True(legacyAdapter.IndexOf("previousMouseVisible", StringComparison.Ordinal) >= 0,
                "legacy host restores previous cursor visibility");
            Assert.True(modernAdapter.IndexOf("RuntimeHost", StringComparison.Ordinal) >= 0,
                "modern host wires the runtime debug host into the overlay");
            Assert.True(legacyAdapter.IndexOf("RuntimeHost", StringComparison.Ordinal) >= 0,
                "legacy host wires the runtime debug host into the overlay");
            string overlayUi = ReadRepoFile("UsagiEngine.Tools/EditorOverlayUi.cs");
            Assert.Contains("Runtime Debug (Tools)", overlayUi);
            Assert.Contains("Load map in game", overlayUi);
            Assert.Contains("Override game status", overlayUi);
            string sceneLoaderSource = ReadRepoFile("4thof4th/1_Class/4_sceneLoader.cs");
            Assert.Contains("#if !USAGI_TOOLS", sceneLoaderSource);
            Assert.Contains("TryReplaceScreenWithMap", sceneLoaderSource);
            Assert.Contains("TryOverrideGameStatus", sceneLoaderSource);
            string runtimeHost = ReadRepoFile("4thof4th/5_OtherEngines/EditorRuntimeHost.cs");
            Assert.Contains("ISceneRuntimeHost", runtimeHost);
            Assert.Contains("LoadMap", runtimeHost);
            Assert.Contains("ListAvailableMaps", runtimeHost);

            string verifyScript = ReadRepoFile("tools/verify-output.sh");
            Assert.Contains("legacy-tools", verifyScript);
            Assert.Contains("modern-tools", verifyScript);
            Assert.Contains("modern-linux-tools", verifyScript);
            Assert.Contains("modern-windows-tools", verifyScript);
            Assert.Contains("modern-macos-tools", verifyScript);
            Assert.Contains("UsagiEngine.Tools.dll", verifyScript);
            Assert.Contains("libcimgui.so", verifyScript);
            Assert.Contains("cimgui.dll", verifyScript);

            string packageScript = ReadRepoFile("tools/package-release.sh");
            Assert.Contains("include_imgui", packageScript);
            Assert.Contains("ImGui.NET-MIT.txt", packageScript);
            Assert.Contains("Dear-ImGui-MIT.txt", packageScript);
            Assert.Contains("cimgui-MIT.txt", packageScript);
            Assert.Contains("-tools-", packageScript);

            string testScript = ReadRepoFile("tests/run-tests.sh");
            Assert.Contains("CharacterizationTests", testScript);

            string notices = ReadRepoFile("THIRD_PARTY_NOTICES.md");
            Assert.Contains("ImGui.NET 1.91.6.1", notices);
            Assert.Contains("Dear ImGui", notices);
            Assert.Contains("cimgui", notices);
            Assert.True(File.Exists(Path.Combine(RepoRoot(), "LICENSES", "ImGui.NET-MIT.txt")),
                "ImGui.NET license text exists");
            Assert.True(File.Exists(Path.Combine(RepoRoot(), "LICENSES", "Dear-ImGui-MIT.txt")),
                "Dear ImGui license text exists");
            Assert.True(File.Exists(Path.Combine(RepoRoot(), "LICENSES", "cimgui-MIT.txt")),
                "cimgui license text exists");
            Assert.False(File.Exists(Path.Combine(RepoRoot(), "imgui.ini")),
                "tools editor must not create imgui.ini in the repository");
        }
    }
}
