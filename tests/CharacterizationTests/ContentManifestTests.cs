using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using _4thof4th;

namespace CharacterizationTests
{
    internal sealed class ContentManifestEntry
    {
        public string Category;
        public string Path;
        public string LogicalName;
        public string Notes;
    }

    internal static class ContentManifestTests
    {
        public static void Register(List<KeyValuePair<string, Action>> tests)
        {
            tests.AddTest("ContentManifest_classifies_all_assets_and_matches_build_inputs", ClassifiesAllAssetsAndBuildInputs);
            tests.AddTest("ContentManifest_runtime_assets_load_by_logical_name", RuntimeAssetsLoadByLogicalName);
        }

        private static string RepoRoot()
        {
            return RepositoryFixtures.FindRepoRoot();
        }

        private static List<ContentManifestEntry> ReadManifest()
        {
            string manifestPath = Path.Combine(RepoRoot(), "4thof4th", "content-manifest.txt");
            Assert.True(File.Exists(manifestPath), "content manifest exists");
            List<ContentManifestEntry> entries = new List<ContentManifestEntry>();
            string[] lines = File.ReadAllLines(manifestPath);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                string[] parts = line.Split(new char[] { '|' }, 4);
                Assert.True(parts.Length >= 2, "manifest line " + (i + 1) + " has fields");
                entries.Add(new ContentManifestEntry
                {
                    Category = parts[0],
                    Path = parts[1],
                    LogicalName = parts.Length > 2 ? parts[2] : "",
                    Notes = parts.Length > 3 ? parts[3] : ""
                });
            }
            return entries;
        }

        private static void CollectFiles(string directory, string repoRelativePrefix, List<string> results)
        {
            string full = Path.Combine(RepoRoot(), directory);
            foreach (string file in Directory.GetFiles(full, "*", SearchOption.AllDirectories))
            {
                string rel = file.Substring(RepoRoot().Length + 1).Replace('\\', '/');
                if (rel.IndexOf("/bin/", StringComparison.Ordinal) >= 0
                    || rel.IndexOf("/obj/", StringComparison.Ordinal) >= 0
                    || rel.EndsWith("/Content.mgcb", StringComparison.Ordinal))
                {
                    continue;
                }
                results.Add(rel);
            }
        }

        private static void ClassifiesAllAssetsAndBuildInputs()
        {
            List<ContentManifestEntry> entries = ReadManifest();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            List<string> runtimeContent = new List<string>();
            List<string> runtimeAudio = new List<string>();
            List<string> runtimeMaps = new List<string>();
            List<string> nonRuntime = new List<string>();

            for (int i = 0; i < entries.Count; i++)
            {
                ContentManifestEntry entry = entries[i];
                Assert.True(seen.Add(entry.Path), "duplicate manifest path " + entry.Path);
                Assert.True(File.Exists(Path.Combine(RepoRoot(), "4thof4th", entry.Path)),
                    "manifest path exists: " + entry.Path);
                Assert.True(
                    entry.Category == "runtime-content"
                    || entry.Category == "runtime-audio"
                    || entry.Category == "runtime-map"
                    || entry.Category == "source-only"
                    || entry.Category == "experimental",
                    "known category: " + entry.Category);
                if (entry.Category == "runtime-content") runtimeContent.Add(entry.Path);
                else if (entry.Category == "runtime-audio") runtimeAudio.Add(entry.Path);
                else if (entry.Category == "runtime-map") runtimeMaps.Add(entry.Path);
                else nonRuntime.Add(entry.Path);
            }

            List<string> actualFiles = new List<string>();
            CollectFiles(Path.Combine("4thof4th", "Content"), "Content", actualFiles);
            CollectFiles(Path.Combine("4thof4th", "maps"), "maps", actualFiles);
            CollectFiles(Path.Combine("4thof4th", "doc (obsoleto e inutil)"), "doc", actualFiles);
            List<string> normalized = new List<string>();
            for (int i = 0; i < actualFiles.Count; i++)
            {
                normalized.Add(actualFiles[i].Substring("4thof4th/".Length));
            }
            normalized.Sort(StringComparer.Ordinal);
            List<string> manifestPaths = new List<string>(seen);
            manifestPaths.Sort(StringComparer.Ordinal);
            Assert.Equal(string.Join("\n", normalized.ToArray()),
                string.Join("\n", manifestPaths.ToArray()),
                "manifest must classify every asset file and no extras");

            Assert.Equal(9, runtimeContent.Count, "authoritative runtime content asset count");
            Assert.Equal(1, runtimeAudio.Count, "authoritative runtime audio asset count");
            Assert.Equal("Content/audio/synth_clip.fmclip", runtimeAudio[0]);
            Assert.Equal(1, runtimeMaps.Count, "authoritative runtime map count");
            Assert.Equal("maps/scenetest.ubm", runtimeMaps[0]);

            string mgcb = File.ReadAllText(Path.Combine(RepoRoot(), "4thof4th", "Content", "Content.mgcb"));
            int buildCount = 0;
            int search = 0;
            while ((search = mgcb.IndexOf("/build:", search, StringComparison.Ordinal)) >= 0)
            {
                buildCount++;
                search += 7;
            }
            Assert.Equal(runtimeContent.Count, buildCount, "Content.mgcb builds exactly runtime content");

            for (int i = 0; i < runtimeContent.Count; i++)
            {
                string relativeBuild = runtimeContent[i].Substring("Content/".Length);
                Assert.Contains("/build:" + relativeBuild, mgcb);
                string expectedLogical = Path.ChangeExtension(relativeBuild, null).Replace('\\', '/');
                bool matched = false;
                for (int j = 0; j < entries.Count; j++)
                {
                    if (entries[j].Path == runtimeContent[i]
                        && entries[j].LogicalName == expectedLogical)
                    {
                        matched = true;
                        break;
                    }
                }
                Assert.True(matched, "runtime content logical name matches path: " + runtimeContent[i]);
            }

            for (int i = 0; i < nonRuntime.Count; i++)
            {
                if (nonRuntime[i].StartsWith("Content/", StringComparison.Ordinal))
                {
                    string relativeBuild = nonRuntime[i].Substring("Content/".Length);
                    Assert.True(mgcb.IndexOf("/build:" + relativeBuild, StringComparison.Ordinal) < 0,
                        "non-runtime asset must not be built: " + relativeBuild);
                }
            }

            string csproj = File.ReadAllText(Path.Combine(RepoRoot(), "4thof4th", "4thof4th.csproj"));
            Assert.Contains("Include=\"maps\\scenetest.ubm\"", csproj);
            Assert.True(csproj.IndexOf("scenetest2", StringComparison.OrdinalIgnoreCase) < 0,
                "secondary fixture map must not be packaged");
            Assert.True(csproj.IndexOf("VHS.fx", StringComparison.OrdinalIgnoreCase) < 0,
                "removed VHS shader must not be a project content item");
            Assert.False(File.Exists(Path.Combine(RepoRoot(), "4thof4th", "Content", "FX", "VHS.fx")),
                "removed VHS shader must not remain in Content");
        }

        private static void RuntimeAssetsLoadByLogicalName()
        {
            ContentManager content = new ContentManager();
            List<ContentManifestEntry> entries = ReadManifest();
            int loaded = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                ContentManifestEntry entry = entries[i];
                if (entry.Category != "runtime-content") continue;
                Assert.False(string.IsNullOrEmpty(entry.LogicalName), "runtime logical name required");
                if (entry.LogicalName.StartsWith("Fonts/", StringComparison.Ordinal))
                {
                    SpriteFont font = content.Load<SpriteFont>(entry.LogicalName);
                    Assert.NotNull(font, "loaded font " + entry.LogicalName);
                }
                else
                {
                    Texture2D texture = content.Load<Texture2D>(entry.LogicalName);
                    Assert.NotNull(texture, "loaded texture " + entry.LogicalName);
                }
                loaded++;
            }
            Assert.Equal(9, loaded, "all runtime content assets loaded");

            FmClip clip;
            string error;
            Assert.True(FmClipAssetLoader.TryLoadFile(
                Path.Combine(RepoRoot(), "4thof4th", "Content"), "audio/synth_clip", out clip, out error), error);
            Assert.Equal(48000, clip.SampleRate);
        }
    }
}
