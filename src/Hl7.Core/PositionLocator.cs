namespace Hl7.Core
{
    /// <summary>Maps a caret column on a segment line to its HL7 path.</summary>
    public static class PositionLocator
    {
        /// <summary>True for lines like "PID|..." or a bare "EVN": an upper-case letter, two upper-case letters or digits, then the field separator or end of line.</summary>
        /// <summary>True if the line starts with something shaped like a segment name (e.g. "PID").</summary>
        public static bool StartsWithSegmentName(string line) =>
            line != null && line.Length >= 3 && IsUpper(line[0]) && IsUpperOrDigit(line[1]) && IsUpperOrDigit(line[2]);

        /// <summary>
        /// Cheap pre-check before knowing the separators: a segment name followed by end of line, or by a
        /// separator-like character (not a letter, digit or space). Rejects "INFO ...", "SELECT ...", "ERROR: ...".
        /// </summary>
        public static bool CouldBeSegmentLine(string line) =>
            StartsWithSegmentName(line)
            && (line.Length == 3 || line.StartsWith("MSH") || (!char.IsLetterOrDigit(line[3]) && line[3] != ' '));

        public static bool IsSegmentLine(string line, Delimiters d)
        {
            if (line == null || line.Length < 3)
                return false;
            if (!IsUpper(line[0]) || !IsUpperOrDigit(line[1]) || !IsUpperOrDigit(line[2]))
                return false;
            if (line.Length == 3)
                return true;
            // MSH declares its own separator, so any character may follow it.
            return line.StartsWith("MSH") || line[3] == d.Field;
        }

        /// <summary>
        /// Returns the path of the value the caret is in, or null if the line is not a segment.
        /// The caret belongs to whatever value the separators before it put it in.
        /// </summary>
        public static Hl7Path Locate(string line, int column, Delimiters d)
        {
            if (!IsSegmentLine(line, d))
                return null;

            if (column < 0) column = 0;
            if (column > line.Length) column = line.Length;

            string segment = line.Substring(0, 3);
            bool isMsh = segment == "MSH";
            char fieldSep = isMsh && line.Length > 3 ? line[3] : d.Field;

            if (isMsh)
            {
                if (column < 3) return new Hl7Path(segment, 0, 0, 0, 0);
                if (column == 3) return new Hl7Path(segment, 1, 0, 0, 0);
            }

            int separatorsBefore = Count(line, 0, column, fieldSep);
            int field = isMsh ? separatorsBefore + 1 : separatorsBefore;
            if (field == 0)
                return new Hl7Path(segment, 0, 0, 0, 0);
            if (isMsh && field == 2)
                return new Hl7Path(segment, 2, 0, 0, 0);

            int fieldStart = line.LastIndexOf(fieldSep, column - 1) + 1;
            int fieldEnd = IndexOrEnd(line, fieldSep, column);
            string fieldText = line.Substring(fieldStart, fieldEnd - fieldStart);
            int caret = column - fieldStart;

            int repetition = Level(ref fieldText, ref caret, d.Repetition);
            int component = Level(ref fieldText, ref caret, d.Component);
            int subcomponent = Level(ref fieldText, ref caret, d.Subcomponent);
            if (subcomponent > 0 && component == 0)
                component = 1; // "A&B" is component 1 split into subcomponents

            return new Hl7Path(segment, field, repetition, component, subcomponent);
        }

        /// <summary>
        /// Narrows text to the part the caret is in, split on sep. Returns the 1-based part
        /// number, or 0 when the text has no sep (the level is then not shown).
        /// </summary>
        private static int Level(ref string text, ref int caret, char sep)
        {
            if (text.IndexOf(sep) < 0)
                return 0;

            int index = Count(text, 0, caret, sep) + 1;
            int start = caret == 0 ? 0 : text.LastIndexOf(sep, caret - 1) + 1;
            int end = IndexOrEnd(text, sep, caret);
            text = text.Substring(start, end - start);
            caret -= start;
            return index;
        }

        private static int Count(string s, int start, int end, char c)
        {
            int n = 0;
            for (int i = start; i < end; i++)
                if (s[i] == c) n++;
            return n;
        }

        private static int IndexOrEnd(string s, char c, int from)
        {
            int i = s.IndexOf(c, from);
            return i < 0 ? s.Length : i;
        }

        private static bool IsUpper(char c) => c >= 'A' && c <= 'Z';
        private static bool IsUpperOrDigit(char c) => IsUpper(c) || (c >= '0' && c <= '9');
    }
}
