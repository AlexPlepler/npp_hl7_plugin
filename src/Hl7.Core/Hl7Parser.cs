using System.Collections.Generic;

namespace Hl7.Core
{
    /// <summary>Splits document text into HL7 messages. Each MSH line starts a new message.</summary>
    public static class Hl7Parser
    {
        public static IReadOnlyList<Hl7Message> Parse(string text)
        {
            var messages = new List<Hl7Message>();
            if (string.IsNullOrEmpty(text))
                return messages;

            Delimiters current = null;
            List<Hl7Segment> segments = null;
            string[] lines = SplitLines(text);

            for (int lineNo = 0; lineNo < lines.Length; lineNo++)
            {
                string line = lines[lineNo];
                Delimiters d;
                if (Delimiters.TryParse(line, out d))
                {
                    if (segments != null)
                        messages.Add(new Hl7Message(current, segments));
                    current = d;
                    segments = new List<Hl7Segment>();
                }
                else if (segments == null || !PositionLocator.IsSegmentLine(line, current))
                {
                    continue;
                }

                segments.Add(ParseSegment(line, lineNo, current));
            }

            if (segments != null)
                messages.Add(new Hl7Message(current, segments));
            return messages;
        }

        internal static string[] SplitLines(string text) =>
            text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

        private static Hl7Segment ParseSegment(string line, int lineNo, Delimiters d)
        {
            string name = line.Substring(0, 3);
            var fields = new List<Hl7Field>();
            bool isMsh = name == "MSH";

            if (isMsh && line.Length < 4)
                return new Hl7Segment(name, lineNo, fields); // bare "MSH" while typing: no fields yet

            if (isMsh)
            {
                // MSH-1 is the separator itself; MSH-2 holds the encoding characters and is never split.
                fields.Add(Plain(1, 3, line.Substring(3, 1)));
                int msh2End = IndexOrEnd(line, d.Field, 4);
                fields.Add(Plain(2, 4, line.Substring(4, msh2End - 4)));
                AddFields(fields, line, msh2End, 3, d);
            }
            else
            {
                AddFields(fields, line, 3, 1, d);
            }

            return new Hl7Segment(name, lineNo, fields);
        }

        /// <summary>Adds fields that each start after the separator at sepIndex, numbering from firstNumber.</summary>
        private static void AddFields(List<Hl7Field> fields, string line, int sepIndex, int firstNumber, Delimiters d)
        {
            int number = firstNumber;
            while (sepIndex < line.Length)
            {
                int start = sepIndex + 1;
                int end = IndexOrEnd(line, d.Field, start);
                string value = line.Substring(start, end - start);
                fields.Add(new Hl7Field(number++, start, end, value, Repetitions(value, start, d)));
                sepIndex = end;
            }
        }

        private static IReadOnlyList<Hl7Repetition> Repetitions(string fieldValue, int offset, Delimiters d)
        {
            var reps = new List<Hl7Repetition>();
            int index = 1;
            foreach (var part in Split(fieldValue, d.Repetition))
            {
                int start = offset + part.Key;
                var comps = new List<Hl7Component>();
                int ci = 1;
                foreach (var c in Split(part.Value, d.Component))
                    comps.Add(new Hl7Component(ci++, start + c.Key, start + c.Key + c.Value.Length, c.Value));
                reps.Add(new Hl7Repetition(index++, start, start + part.Value.Length, part.Value, comps));
            }
            return reps;
        }

        private static Hl7Field Plain(int number, int start, string value)
        {
            var comp = new Hl7Component(1, start, start + value.Length, value);
            var rep = new Hl7Repetition(1, start, start + value.Length, value, new[] { comp });
            return new Hl7Field(number, start, start + value.Length, value, new[] { rep });
        }

        /// <summary>Splits s on sep, yielding (start index, part) pairs.</summary>
        private static IEnumerable<KeyValuePair<int, string>> Split(string s, char sep)
        {
            int start = 0;
            while (true)
            {
                int end = IndexOrEnd(s, sep, start);
                yield return new KeyValuePair<int, string>(start, s.Substring(start, end - start));
                if (end >= s.Length) yield break;
                start = end + 1;
            }
        }

        private static int IndexOrEnd(string s, char c, int from)
        {
            if (from >= s.Length) return s.Length;
            int i = s.IndexOf(c, from);
            return i < 0 ? s.Length : i;
        }
    }
}
