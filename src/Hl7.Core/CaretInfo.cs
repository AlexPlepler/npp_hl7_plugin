using System;

namespace Hl7.Core
{
    /// <summary>Builds the status-bar text for a caret position, e.g. "PID-5.1  Patient Name – Family Name".</summary>
    public static class CaretInfo
    {
        /// <summary>How far back to look for the MSH that declares the separators.</summary>
        public const int MaxMshScanLines = 5000;

        /// <param name="getLine">Returns the text of a 0-based document line (line endings are ignored).</param>
        /// <returns>The status text, or null when the caret line is not an HL7 segment.</returns>
        public static string StatusText(Func<int, string> getLine, int lineNo, int charColumn, Hl7Dictionary dictionary)
        {
            string line = TrimEol(getLine(lineNo));
            // Cheap check first, so non-HL7 files never pay for the backward MSH scan.
            if (!PositionLocator.StartsWithSegmentName(line))
                return null;
            Delimiters d = FindDelimiters(getLine, lineNo);

            Hl7Path path = PositionLocator.Locate(line, charColumn, d);
            if (path == null)
                return null;

            string description = dictionary == null ? null : dictionary.Describe(path);
            return string.IsNullOrEmpty(description) ? path.ToString() : path + "  " + description;
        }

        private static Delimiters FindDelimiters(Func<int, string> getLine, int lineNo)
        {
            int stop = Math.Max(0, lineNo - MaxMshScanLines);
            for (int i = lineNo; i >= stop; i--)
            {
                Delimiters d;
                if (Delimiters.TryParse(TrimEol(getLine(i)), out d))
                    return d;
            }
            return Delimiters.Default;
        }

        internal static string TrimEol(string s) => s == null ? string.Empty : s.TrimEnd('\r', '\n');
    }
}
