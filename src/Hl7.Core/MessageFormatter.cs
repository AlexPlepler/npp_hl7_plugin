namespace Hl7.Core
{
    public static class MessageFormatter
    {
        /// <summary>Puts each segment on its own line: every \r\n, \r or \n becomes eol. Nothing else changes.</summary>
        public static string SplitSegments(string text, string eol) =>
            text == null ? null : string.Join(eol, Hl7Parser.SplitLines(text));

        /// <summary>Scintilla EOL mode (SCI_GETEOLMODE): 0 = CRLF, 1 = CR, 2 = LF. Anything else is treated as CRLF.</summary>
        public static string EolFromScintillaMode(int mode) => mode == 1 ? "\r" : mode == 2 ? "\n" : "\r\n";
    }
}
