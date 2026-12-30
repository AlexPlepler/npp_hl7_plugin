using System;
using System.Text;
using Hl7.Core;
using Kbg.NppPluginNET.PluginInfrastructure;

namespace NppHl7.Hl7
{
    /// <summary>Shows the HL7 path of the caret in the status bar's document-type section.</summary>
    internal static class StatusBarUpdater
    {
        private static Hl7Dictionary _dictionary;
        private static bool _wroteStatus;

        private static Hl7Dictionary Dictionary => _dictionary ?? (_dictionary = Hl7Dictionary.LoadV25());

        public static void OnCaretMoved()
        {
            try
            {
                int lineNo, charCol;
                string text;
                EditorText.CurrentLine(out lineNo, out text, out charCol);

                string status = CaretInfo.StatusText(i => i == lineNo ? text : EditorText.LinePrefix(i), lineNo, charCol, Dictionary);
                if (status != null)
                {
                    Set(status);
                    _wroteStatus = true;
                }
                else if (_wroteStatus)
                {
                    Set(CurrentLanguageDescription());
                    _wroteStatus = false;
                }
            }
            catch (Exception)
            {
                // Never let a status-bar update break editing.
            }
        }

        private static void Set(string text)
        {
            Win32.SendMessage(PluginBase.nppData._nppHandle, (uint)NppMsg.NPPM_SETSTATUSBAR, (int)StatusBarSection.DocType, text);
        }

        private static string CurrentLanguageDescription()
        {
            IntPtr npp = PluginBase.nppData._nppHandle;
            int langType;
            Win32.SendMessage(npp, (uint)NppMsg.NPPM_GETCURRENTLANGTYPE, 0, out langType);
            int length = (int)Win32.SendMessage(npp, (uint)NppMsg.NPPM_GETLANGUAGEDESC, langType, IntPtr.Zero);
            var sb = new StringBuilder(length + 1);
            Win32.SendMessage(npp, (uint)NppMsg.NPPM_GETLANGUAGEDESC, langType, sb);
            return sb.ToString();
        }
    }
}
