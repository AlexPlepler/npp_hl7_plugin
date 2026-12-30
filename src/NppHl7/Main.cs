using System.Windows.Forms;
using Kbg.NppPluginNET.PluginInfrastructure;
using NppHl7.Hl7;

namespace Kbg.NppPluginNET
{
    /// <summary>Entry points called by the plugin infrastructure (UnmanagedExports.cs).</summary>
    class Main
    {
        internal const string PluginName = "NppHl7";
        internal const int IdShowTree = 0;
        private const int ScUpdateSelection = 0x2;
        private const int ScModTextChanged = 0x1 | 0x2; // SC_MOD_INSERTTEXT | SC_MOD_DELETETEXT

        private static TreeForm _treeForm;

        internal static void CommandMenuInit()
        {
            PluginBase.SetCommand(IdShowTree, "Show message tree", ToggleTree);
            PluginBase.SetCommand(1, "Format message (one segment per line)", FormatCommand.Run);
            PluginBase.SetCommand(2, "About NppHl7", ShowAbout);
        }

        internal static void SetToolBarIcons() { }

        internal static void PluginCleanUp() { }

        public static void OnNotification(ScNotification notification)
        {
            uint code = notification.Header.Code;
            switch (code)
            {
                case (uint)SciMsg.SCN_UPDATEUI:
                    if ((notification.Updated & ScUpdateSelection) != 0)
                        StatusBarUpdater.OnCaretMoved();
                    break;
                case (uint)SciMsg.SCN_MODIFIED:
                    if ((notification.ModificationType & ScModTextChanged) != 0 && _treeForm != null)
                        _treeForm.OnTextChanged();
                    break;
                case (uint)NppMsg.NPPN_GLOBALMODIFIED:
                    if (_treeForm != null)
                        _treeForm.OnTextChanged();
                    break;
                case (uint)NppMsg.NPPN_BUFFERACTIVATED:
                    StatusBarUpdater.OnCaretMoved();
                    if (_treeForm != null)
                        _treeForm.RefreshFromEditor();
                    break;
            }
        }

        static void ToggleTree()
        {
            if (_treeForm == null)
            {
                _treeForm = new TreeForm();
                _treeForm.VisibilityChanged += shown =>
                    Win32.SendMessage(PluginBase.nppData._nppHandle, (uint)NppMsg.NPPM_SETMENUITEMCHECK,
                        PluginBase._funcItems.Items[IdShowTree]._cmdID, shown ? 1 : 0);
            }
            _treeForm.Toggle();
        }

        static void ShowAbout()
        {
            MessageBox.Show(
                "NppHl7 – HL7 v2 helper for Notepad++\r\n\r\n" +
                "• Status bar: HL7 path and field name at the caret (HL7 2.5 names)\r\n" +
                "• Show message tree: segments, fields and components; click to select\r\n" +
                "• Format message: puts each segment on its own line (selection or whole file)",
                PluginName, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
