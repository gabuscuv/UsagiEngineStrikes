using System;

namespace _4thof4th
{
    internal enum DialogueTokenKind
    {
        Text,
        Command
    }

    internal struct DialogueToken
    {
        public DialogueTokenKind Kind;
        public string Value;
        public int Start;
        public int End;
    }

    /// <summary>
    /// Bounds-safe reader for dialogue segment tokens. Text units preserve
    /// surrogate pairs; script commands are complete _us_name_ tokens with
    /// internal underscores allowed in the name.
    /// </summary>
    internal static class DialogueParser
    {
        public static bool TryReadToken(string segment, int position, out DialogueToken token)
        {
            token = new DialogueToken();
            if (string.IsNullOrEmpty(segment) || position < 0 || position >= segment.Length)
            {
                return false;
            }

            if (StartsUsCommand(segment, position))
            {
                int closing;
                if (TryFindCommandEnd(segment, position, out closing))
                {
                    token.Kind = DialogueTokenKind.Command;
                    token.Start = position;
                    token.End = closing + 1;
                    token.Value = segment.Substring(position, closing - position);
                    return true;
                }
            }

            int length = 1;
            if (char.IsHighSurrogate(segment[position])
                && position + 1 < segment.Length
                && char.IsLowSurrogate(segment[position + 1]))
            {
                length = 2;
            }

            token.Kind = DialogueTokenKind.Text;
            token.Start = position;
            token.End = position + length;
            token.Value = segment.Substring(position, length);
            return true;
        }

        public static bool ReadTextUnit(string source, ref int position, out string unit)
        {
            unit = null;
            if (string.IsNullOrEmpty(source) || position < 0 || position >= source.Length)
            {
                return false;
            }

            int length = 1;
            if (char.IsHighSurrogate(source[position])
                && position + 1 < source.Length
                && char.IsLowSurrogate(source[position + 1]))
            {
                length = 2;
            }
            unit = source.Substring(position, length);
            position += length;
            return true;
        }

        private static bool StartsUsCommand(string segment, int position)
        {
            return position + 4 <= segment.Length
                && segment[position] == '_'
                && segment[position + 1] == 'u'
                && segment[position + 2] == 's'
                && segment[position + 3] == '_';
        }

        private static bool TryFindCommandEnd(string segment, int start, out int closing)
        {
            closing = -1;
            int nameStart = start + 4;
            if (nameStart >= segment.Length) return false;

            for (int i = nameStart; i < segment.Length; i++)
            {
                char c = segment[i];
                if (c == '_')
                {
                    if (i == nameStart) return false;
                    bool nextIsNameChar = i + 1 < segment.Length
                        && IsAsciiLetterOrDigit(segment[i + 1]);
                    if (!nextIsNameChar)
                    {
                        closing = i;
                        return true;
                    }
                    continue;
                }
                if (!IsAsciiLetterOrDigit(c))
                {
                    return false;
                }
            }
            return false;
        }

        private static bool IsAsciiLetterOrDigit(char c)
        {
            return (c >= 'a' && c <= 'z')
                || (c >= 'A' && c <= 'Z')
                || (c >= '0' && c <= '9');
        }
    }
}
