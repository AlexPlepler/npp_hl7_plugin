using System.Windows.Forms;
using Kbg.NppPluginNET.PluginInfrastructure;
using NppHl7.Hl7;

namespace Kbg.NppPluginNET
{
    /// <summary>Entry points called by the plugin infrastructure (UnmanagedExports.cs).</summary>
    class Main
    {
        internal const string PluginName = "NppHl7";
        private const int ScUpdateSelection = 0x2;

        internal static void CommandMenuInit()
        {
            PluginBase.SetCommand(0, "About NppHl7", ShowAbout);
        }

        internal static void SetToolBarIcons() { }

        internal static void PluginCleanUp() { }

        public static void OnNotification(ScNotification notification)
        {
            uint code = notification.Header.Code;
            if (code == (uint)SciMsg.SCN_UPDATEUI && (notification.Updated & ScUpdateSelection) != 0)
                StatusBarUpdater.OnCaretMoved();
            else if (code == (uint)NppMsg.NPPN_BUFFERACTIVATED)
                StatusBarUpdater.OnCaretMoved();
        }

        static void ShowAbout()
        {
            MessageBox.Show(
                "NppHl7 – HL7 v2 helper for Notepad++\r\n\r\n" +
                "Status bar: shows the HL7 path and field name at the caret (HL7 2.5 names).",
                PluginName, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
