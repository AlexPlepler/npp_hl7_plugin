namespace Hl7.Core
{
    /// <summary>The five HL7 v2 separators, as declared in MSH-1 and MSH-2.</summary>
    public sealed class Delimiters
    {
        public Delimiters(char field, char component, char repetition, char escape, char subcomponent)
        {
            Field = field;
            Component = component;
            Repetition = repetition;
            Escape = escape;
            Subcomponent = subcomponent;
        }

        public char Field { get; }
        public char Component { get; }
        public char Repetition { get; }
        public char Escape { get; }
        public char Subcomponent { get; }

        public static Delimiters Default { get; } = new Delimiters('|', '^', '~', '\\', '&');

        /// <summary>
        /// Reads the separators from an MSH line. Encoding characters run from index 4 up to the
        /// next field separator; any that are missing fall back to the defaults.
        /// </summary>
        public static bool TryParse(string mshLine, out Delimiters delimiters)
        {
            delimiters = null;
            if (mshLine == null || mshLine.Length < 4 || !mshLine.StartsWith("MSH"))
                return false;

            char field = mshLine[3];
            var enc = new char[] { Default.Component, Default.Repetition, Default.Escape, Default.Subcomponent };
            for (int i = 0; i < enc.Length; i++)
            {
                int pos = 4 + i;
                if (pos >= mshLine.Length || mshLine[pos] == field)
                    break;
                enc[i] = mshLine[pos];
            }

            delimiters = new Delimiters(field, enc[0], enc[1], enc[2], enc[3]);
            return true;
        }
    }
}
