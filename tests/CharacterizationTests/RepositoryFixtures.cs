using System;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization.Formatters.Binary;

namespace CharacterizationTests
{
    internal static class RepositoryFixtures
    {
        public static string FindRepoRoot()
        {
            string fromCurrent = WalkUp(Environment.CurrentDirectory);
            if (fromCurrent != null) return fromCurrent;

            string assemblyDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string fromAssembly = WalkUp(assemblyDir);
            if (fromAssembly != null) return fromAssembly;

            throw new InvalidOperationException("Could not locate repository root containing 4thof4th.sln.");
        }

        private static string WalkUp(string start)
        {
            string dir = start;
            while (!string.IsNullOrEmpty(dir))
            {
                if (File.Exists(Path.Combine(dir, "4thof4th.sln")) &&
                    File.Exists(Path.Combine(dir, "4thof4th", "maps", "scenetest.wiml")))
                {
                    return dir;
                }
                DirectoryInfo parent = Directory.GetParent(dir);
                dir = parent == null ? null : parent.FullName;
            }
            return null;
        }

        public static string MapPath(string mapName)
        {
            return Path.Combine(FindRepoRoot(), "4thof4th", "maps", mapName + ".wiml");
        }

        public static byte[] ReadMapBytes(string mapName)
        {
            return File.ReadAllBytes(MapPath(mapName));
        }

        public static scene LoadScene(string mapName)
        {
            using (FileStream stream = File.OpenRead(MapPath(mapName)))
            {
                BinaryFormatter formatter = new BinaryFormatter();
                return formatter.Deserialize(stream) as scene;
            }
        }
    }
}
