using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;

namespace WimlToJson
{
    internal static class Program
    {
        // Stage 1 migration is restricted to the two trusted repository maps.
        private static readonly string[] MapNames = { "scenetest", "scenetest2" };

        private static int Main(string[] args)
        {
            string root = args.Length == 0 ? Directory.GetCurrentDirectory() : Path.GetFullPath(args[0]);
            string mapsDir = Path.Combine(root, "4thof4th", "maps");

            if (!Directory.Exists(mapsDir))
            {
                Console.Error.WriteLine("Maps directory not found: " + mapsDir);
                return 1;
            }

            try
            {
                foreach (string mapName in MapNames)
                {
                    string inputPath = Path.Combine(mapsDir, mapName + ".wiml");
                    string outputPath = Path.Combine(mapsDir, mapName + ".json");

                    if (!File.Exists(inputPath))
                    {
                        Console.Error.WriteLine("Map not found: " + inputPath);
                        return 1;
                    }

                    scene map;
                    using (FileStream stream = File.OpenRead(inputPath))
                    {
                        map = new BinaryFormatter().Deserialize(stream) as scene;
                    }

                    if (map == null)
                    {
                        Console.Error.WriteLine("Unexpected payload type in: " + inputPath);
                        return 1;
                    }

                    string json = JsonSerializer.Serialize(map) + "\n";
                    File.WriteAllText(outputPath, json, new UTF8Encoding(false));
                    Console.WriteLine("{0} -> {1}", inputPath, outputPath);
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return 1;
            }

            return 0;
        }
    }

    internal static class JsonSerializer
    {
        public static string Serialize(object value)
        {
            StringBuilder sb = new StringBuilder();
            WriteValue(sb, value, 0);
            return sb.ToString();
        }

        private static void WriteValue(StringBuilder sb, object value, int indent)
        {
            if (value == null)
            {
                sb.Append("null");
                return;
            }

            if (value is bool)
            {
                sb.Append((bool)value ? "true" : "false");
                return;
            }

            if (value is string)
            {
                WriteString(sb, (string)value);
                return;
            }

            if (value is char)
            {
                WriteString(sb, value.ToString());
                return;
            }

            if (value is sbyte || value is byte || value is short || value is ushort ||
                value is int || value is uint || value is long || value is ulong ||
                value is float || value is double || value is decimal)
            {
                sb.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
                return;
            }

            IEnumerable enumerable = value as IEnumerable;
            if (enumerable != null)
            {
                WriteArray(sb, enumerable, indent);
                return;
            }

            WriteObject(sb, value, indent);
        }

        private static void WriteArray(StringBuilder sb, IEnumerable values, int indent)
        {
            sb.Append("[\n");
            bool first = true;
            foreach (object item in values)
            {
                if (!first)
                {
                    sb.Append(",\n");
                }
                first = false;
                sb.Append(' ', (indent + 1) * 2);
                WriteValue(sb, item, indent + 1);
            }
            if (!first)
            {
                sb.Append('\n');
            }
            sb.Append(' ', indent * 2);
            sb.Append(']');
        }

        private static void WriteObject(StringBuilder sb, object value, int indent)
        {
            FieldInfo[] fields = value.GetType().GetFields(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            sb.Append("{\n");
            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo field = fields[i];
                sb.Append(' ', (indent + 1) * 2);
                WriteString(sb, field.Name);
                sb.Append(": ");
                WriteValue(sb, field.GetValue(value), indent + 1);
                if (i < fields.Length - 1)
                {
                    sb.Append(',');
                }
                sb.Append('\n');
            }
            sb.Append(' ', indent * 2);
            sb.Append('}');
        }

        private static void WriteString(StringBuilder sb, string value)
        {
            sb.Append('"');
            foreach (char c in value)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                        {
                            sb.Append("\\u");
                            sb.Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
