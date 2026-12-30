namespace Hl7.Core
{
    public static class MessageFormatter
    {
        /// <summary>Puts each segment on its own line: every \r\n, \r or \n becomes eol. Nothing else changes.</summary>
        public static string SplitSegments(string text, string eol) =>
            text == null ? null : string.Join(eol, Hl7Parser.SplitLines(text));
    }
}
