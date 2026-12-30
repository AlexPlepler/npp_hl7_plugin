using System.Text;
using Hl7.Core;

namespace NppHl7.Hl7
{
    /// <summary>"Format message": one segment per line, in the document's EOL style. One undo step.</summary>
    internal static class FormatCommand
    {
        public static void Run()
        {
            var editor = EditorText.Editor;
            string eol = MessageFormatter.EolFromScintillaMode((int)editor.GetEOLMode());
            Encoding enc = editor.GetCodePage();

            if (!editor.GetSelectionEmpty())
            {
                string selected = editor.GetSelText();
                string formatted = MessageFormatter.SplitSegments(selected, eol);
                if (formatted == selected) return;
                editor.BeginUndoAction();
                try { editor.ReplaceSel(formatted); }
                finally { editor.EndUndoAction(); }
                return;
            }

            long length = editor.GetLength();
            if (length == 0 || length > int.MaxValue - 1) return;
            string text = editor.GetText((int)length + 1);
            string result = MessageFormatter.SplitSegments(text, eol);
            if (result == text) return;

            editor.BeginUndoAction();
            try
            {
                editor.SetTargetRange(0, (int)length);
                editor.ReplaceTarget(enc.GetByteCount(result), result, enc);
            }
            finally { editor.EndUndoAction(); }
        }
    }
}
