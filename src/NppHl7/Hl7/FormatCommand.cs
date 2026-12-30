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
            long length = editor.GetLength();
            if (length == 0 || length > int.MaxValue - 1) return;

            string eol = MessageFormatter.EolFromScintillaMode((int)editor.GetEOLMode());
            Encoding enc = editor.GetCodePage();

            // Work on byte positions throughout and replace through the target with an explicit
            // byte count: the gateway's ReplaceSel/GetSelText do not NUL-terminate their buffers.
            int start = 0, end = (int)length;
            if (!editor.GetSelectionEmpty())
            {
                start = editor.GetSelectionStart();
                end = editor.GetSelectionEnd();
            }

            byte[] docBytes = enc.GetBytes(editor.GetText((int)length + 1));
            if (end > docBytes.Length) end = docBytes.Length;
            if (start >= end) return;

            string original = enc.GetString(docBytes, start, end - start);
            string formatted = MessageFormatter.SplitSegments(original, eol);
            if (formatted == original) return;

            editor.BeginUndoAction();
            try
            {
                editor.SetTargetRange(start, end);
                editor.ReplaceTarget(enc.GetByteCount(formatted), formatted, enc);
            }
            finally { editor.EndUndoAction(); }
        }
    }
}
