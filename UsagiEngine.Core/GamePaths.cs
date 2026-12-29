using System;
using System.IO;

namespace _4thof4th.Utils
{
    public static class GamePaths
    {
        public static string MapPath(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                throw new ArgumentException("Map file name is required.", "fileName");
            }
            if (Path.IsPathRooted(fileName)
                || fileName.IndexOf('/') >= 0
                || fileName.IndexOf('\\') >= 0)
            {
                throw new ArgumentException("Map file name must not contain directory separators.", "fileName");
            }
            return Path.Combine("maps", fileName);
        }
    }
}
