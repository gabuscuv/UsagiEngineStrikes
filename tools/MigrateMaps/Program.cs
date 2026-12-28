using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Structures;

namespace MigrateMaps
{
    internal static class Program
    {
        // Deliberate migration path for the two trusted repository maps only.
        // Inputs are the Stage 1 JSON exports (migration/fixture data); the
        // originals (.wiml) and JSON exports are left untouched.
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
                    string inputPath = Path.Combine(mapsDir, mapName + ".json");
                    string outputPath = Path.Combine(mapsDir, mapName + ".ubm");

                    if (!File.Exists(inputPath))
                    {
                        Console.Error.WriteLine("JSON fixture not found: " + inputPath);
                        return 1;
                    }

                    string json = new UTF8Encoding(false, true).GetString(File.ReadAllBytes(inputPath));
                    object parsed = JsonParser.Parse(json);
                    Dictionary<string, object> rootObject = parsed as Dictionary<string, object>;
                    if (rootObject == null)
                    {
                        Console.Error.WriteLine("JSON root is not an object: " + inputPath);
                        return 1;
                    }

                    scene sceneData = ConvertScene(rootObject);
                    SceneMapDocument document = new SceneMapDocument(sceneData, "");
                    SceneMapWriter.WriteFile(outputPath, document);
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

        private static scene ConvertScene(Dictionary<string, object> root)
        {
            string[] requiredFields =
            {
                "player", "bgpath", "FX", "enemy", "enemylist",
                "beep_bgm", "beep_path", "synth_bgm", "pcm_bgm", "text"
            };

            for (int i = 0; i < requiredFields.Length; i++)
            {
                if (!root.ContainsKey(requiredFields[i]))
                {
                    throw new InvalidDataException("Missing JSON field: " + requiredFields[i]);
                }
            }

            if (root.Count != requiredFields.Length)
            {
                throw new InvalidDataException("Unexpected JSON field in scene fixture.");
            }

            ArrayList enemyList = null;
            object enemyValue = root["enemylist"];
            if (enemyValue != null)
            {
                List<object> enemyArray = enemyValue as List<object>;
                if (enemyArray == null)
                {
                    throw new InvalidDataException("enemylist must be null or an array.");
                }
                enemyList = new ArrayList();
                for (int i = 0; i < enemyArray.Count; i++)
                {
                    string item = enemyArray[i] as string;
                    if (item == null)
                    {
                        throw new InvalidDataException("enemylist entries must be strings.");
                    }
                    enemyList.Add(item);
                }
            }

            return new scene(
                GetBool(root, "player"),
                GetString(root, "bgpath"),
                GetBool(root, "FX"),
                GetBool(root, "enemy"),
                enemyList,
                GetBool(root, "beep_bgm"),
                GetString(root, "beep_path"),
                GetBool(root, "synth_bgm"),
                GetBool(root, "pcm_bgm"),
                GetString(root, "text"));
        }

        private static bool GetBool(Dictionary<string, object> root, string name)
        {
            object value = root[name];
            if (!(value is bool))
            {
                throw new InvalidDataException("JSON field '" + name + "' must be a boolean.");
            }
            return (bool)value;
        }

        private static string GetString(Dictionary<string, object> root, string name)
        {
            object value = root[name];
            string text = value as string;
            if (text == null)
            {
                throw new InvalidDataException("JSON field '" + name + "' must be a string.");
            }
            return text;
        }

        private sealed class JsonParser
        {
            private readonly string text;
            private int position;

            private JsonParser(string text)
            {
                this.text = text;
            }

            public static object Parse(string text)
            {
                if (text == null) throw new ArgumentNullException("text");
                JsonParser parser = new JsonParser(text);
                parser.SkipWhitespace();
                object value = parser.ParseValue();
                parser.SkipWhitespace();
                if (parser.position != text.Length)
                {
                    throw new InvalidDataException("Trailing data after JSON value.");
                }
                return value;
            }

            private object ParseValue()
            {
                if (position >= text.Length) throw new InvalidDataException("Unexpected end of JSON.");
                char c = text[position];
                if (c == '{') return ParseObject();
                if (c == '[') return ParseArray();
                if (c == '"') return ParseString();
                if (c == 't') { ExpectLiteral("true"); return true; }
                if (c == 'f') { ExpectLiteral("false"); return false; }
                if (c == 'n') { ExpectLiteral("null"); return null; }
                throw new InvalidDataException("Unsupported JSON token at position " + position + ".");
            }

            private Dictionary<string, object> ParseObject()
            {
                Dictionary<string, object> result = new Dictionary<string, object>();
                position++;
                SkipWhitespace();
                if (position < text.Length && text[position] == '}')
                {
                    position++;
                    return result;
                }

                while (true)
                {
                    SkipWhitespace();
                    if (position >= text.Length || text[position] != '"')
                    {
                        throw new InvalidDataException("Expected JSON object key.");
                    }
                    string key = ParseString();
                    SkipWhitespace();
                    if (position >= text.Length || text[position] != ':')
                    {
                        throw new InvalidDataException("Expected ':' after JSON key.");
                    }
                    position++;
                    SkipWhitespace();
                    object value = ParseValue();
                    if (result.ContainsKey(key))
                    {
                        throw new InvalidDataException("Duplicate JSON key: " + key);
                    }
                    result.Add(key, value);
                    SkipWhitespace();
                    if (position >= text.Length) throw new InvalidDataException("Unterminated JSON object.");
                    if (text[position] == ',')
                    {
                        position++;
                        continue;
                    }
                    if (text[position] == '}')
                    {
                        position++;
                        return result;
                    }
                    throw new InvalidDataException("Expected ',' or '}' in JSON object.");
                }
            }

            private List<object> ParseArray()
            {
                List<object> result = new List<object>();
                position++;
                SkipWhitespace();
                if (position < text.Length && text[position] == ']')
                {
                    position++;
                    return result;
                }

                while (true)
                {
                    SkipWhitespace();
                    result.Add(ParseValue());
                    SkipWhitespace();
                    if (position >= text.Length) throw new InvalidDataException("Unterminated JSON array.");
                    if (text[position] == ',')
                    {
                        position++;
                        continue;
                    }
                    if (text[position] == ']')
                    {
                        position++;
                        return result;
                    }
                    throw new InvalidDataException("Expected ',' or ']' in JSON array.");
                }
            }

            private string ParseString()
            {
                if (position >= text.Length || text[position] != '"')
                {
                    throw new InvalidDataException("Expected JSON string.");
                }
                position++;
                StringBuilder builder = new StringBuilder();
                while (position < text.Length)
                {
                    char c = text[position++];
                    if (c == '"') return builder.ToString();
                    if (c < 0x20) throw new InvalidDataException("Unescaped control character in JSON string.");
                    if (c != '\\')
                    {
                        builder.Append(c);
                        continue;
                    }

                    if (position >= text.Length) throw new InvalidDataException("Unterminated JSON escape.");
                    char escape = text[position++];
                    switch (escape)
                    {
                        case '"': builder.Append('"'); break;
                        case '\\': builder.Append('\\'); break;
                        case '/': builder.Append('/'); break;
                        case 'b': builder.Append('\b'); break;
                        case 'f': builder.Append('\f'); break;
                        case 'n': builder.Append('\n'); break;
                        case 'r': builder.Append('\r'); break;
                        case 't': builder.Append('\t'); break;
                        case 'u':
                            if (position > text.Length - 4) throw new InvalidDataException("Incomplete unicode escape.");
                            int code = 0;
                            for (int i = 0; i < 4; i++)
                            {
                                int digit = HexValue(text[position++]);
                                if (digit < 0) throw new InvalidDataException("Invalid unicode escape.");
                                code = (code << 4) | digit;
                            }
                            builder.Append((char)code);
                            break;
                        default:
                            throw new InvalidDataException("Invalid JSON escape.");
                    }
                }
                throw new InvalidDataException("Unterminated JSON string.");
            }

            private static int HexValue(char c)
            {
                if (c >= '0' && c <= '9') return c - '0';
                if (c >= 'a' && c <= 'f') return c - 'a' + 10;
                if (c >= 'A' && c <= 'F') return c - 'A' + 10;
                return -1;
            }

            private void ExpectLiteral(string literal)
            {
                if (position > text.Length - literal.Length ||
                    string.CompareOrdinal(text, position, literal, 0, literal.Length) != 0)
                {
                    throw new InvalidDataException("Invalid JSON literal.");
                }
                position += literal.Length;
            }

            private void SkipWhitespace()
            {
                while (position < text.Length)
                {
                    char c = text[position];
                    if (c != ' ' && c != '\t' && c != '\r' && c != '\n') return;
                    position++;
                }
            }
        }
    }
}
