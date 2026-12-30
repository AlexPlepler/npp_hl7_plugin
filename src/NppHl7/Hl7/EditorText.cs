using System.Text;
using Hl7.Core;
using Kbg.NppPluginNET.PluginInfrastructure;

namespace NppHl7.Hl7
{
    /// <summary>Reads and selects text in the current Scintilla view, converting Scintilla byte positions to char columns.</summary>
    internal static class EditorText
    {
        public static ScintillaGateway Editor => new ScintillaGateway(PluginBase.GetCurrentScintilla());

        public static Encoding DocEncoding() => Editor.GetCodePage();

        /// <summary>Text of a 0-based line, without its line ending.</summary>
        public static string LineText(int lineNo) => Editor.GetLine(lineNo).TrimEnd('\r', '\n');

        public static void CurrentLine(out int lineNo, out string text, out int charCol)
        {
            var editor = Editor;
            int pos = editor.GetCurrentPos();
            lineNo = editor.LineFromPosition(pos);
            text = editor.GetLine(lineNo).TrimEnd('\r', '\n');
            int byteCol = pos - editor.PositionFromLine(lineNo);
            charCol = ByteOffsets.ToCharColumn(text, byteCol, editor.GetCodePage());
        }

        /// <summary>Selects [startCol, endCol) on a line (char columns) and scrolls it into view.</summary>
        public static void Select(int lineNo, int startCol, int endCol)
        {
            var editor = Editor;
            string text = LineText(lineNo);
            Encoding enc = editor.GetCodePage();
            int lineStart = editor.PositionFromLine(lineNo);
            editor.SetSel(lineStart + ByteOffsets.ToByteColumn(text, startCol, enc),
                          lineStart + ByteOffsets.ToByteColumn(text, endCol, enc));
            editor.ScrollCaret();
        }
    }
}
