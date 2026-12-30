using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Hl7.Core;
using Kbg.NppPluginNET.PluginInfrastructure;

namespace NppHl7.Hl7
{
    /// <summary>Docked panel listing messages › segments › fields › components. Clicking a node selects its text.</summary>
    internal sealed class TreeForm : Form
    {
        /// <summary>Above this size the tree is not built, to keep Notepad++ responsive.</summary>
        public const int MaxDocumentChars = 20 * 1024 * 1024;

        private readonly TreeView _tree;
        private readonly Timer _debounce;
        private Hl7Dictionary _dictionary;
        private bool _registered;

        public TreeForm()
        {
            Text = "HL7 message tree";
            FormBorderStyle = FormBorderStyle.None;

            var refresh = new Button { Text = "Refresh", Dock = DockStyle.Top, Height = 26 };
            refresh.Click += (s, e) => RefreshFromEditor();

            _tree = new TreeView { Dock = DockStyle.Fill, HideSelection = false, BorderStyle = BorderStyle.None };
            _tree.AfterSelect += OnAfterSelect;
            _tree.NodeMouseClick += (s, e) => { if (e.Button == MouseButtons.Left) SelectInEditor(e.Node, true); };

            Controls.Add(_tree);
            Controls.Add(refresh);

            _debounce = new Timer { Interval = 500 };
            _debounce.Tick += (s, e) => { _debounce.Stop(); RefreshFromEditor(); };
        }

        public bool IsShown { get; private set; }

        /// <summary>Shows or hides the panel; the first call registers it with Notepad++'s docking manager.</summary>
        public void Toggle()
        {
            if (!_registered)
            {
                Register();
                _registered = true;
                IsShown = true;
                RefreshFromEditor();
                return;
            }

            var npp = new NotepadPPGateway();
            if (IsShown) npp.HideDockingForm(this); else npp.ShowDockingForm(this);
            IsShown = !IsShown;
            if (IsShown) RefreshFromEditor();
        }

        /// <summary>Call on every text change; refreshes 500 ms after typing stops, only while visible.</summary>
        public void OnTextChanged()
        {
            if (!IsShown) return;
            _debounce.Stop();
            _debounce.Start();
        }

        public void RefreshFromEditor()
        {
            if (!IsShown) return;
            try
            {
                var editor = EditorText.Editor;
                long length = editor.GetLength();
                if (length > MaxDocumentChars)
                {
                    ShowMessage("File too large for the message tree (over 20 MB).");
                    return;
                }
                RefreshFrom(length == 0 ? "" : editor.GetText((int)length + 1));
            }
            catch (Exception ex)
            {
                ShowMessage("Could not read the document: " + ex.Message);
            }
        }

        public void RefreshFrom(string documentText)
        {
            if (_dictionary == null)
                _dictionary = Hl7Dictionary.LoadV25();

            ApplyEditorColors();
            List<Hl7TreeNode> roots = Hl7TreeBuilder.Build(Hl7Parser.Parse(documentText), _dictionary);

            _tree.BeginUpdate();
            try
            {
                _tree.Nodes.Clear();
                if (roots.Count == 0)
                    _tree.Nodes.Add(new TreeNode("No HL7 message (no MSH segment) in this document."));
                foreach (var root in roots)
                    _tree.Nodes.Add(ToTreeNode(root));
                if (roots.Count == 1)
                    _tree.Nodes[0].Expand();
            }
            finally
            {
                _tree.EndUpdate();
            }
        }

        private void ShowMessage(string text)
        {
            _tree.Nodes.Clear();
            _tree.Nodes.Add(new TreeNode(text));
        }

        private static TreeNode ToTreeNode(Hl7TreeNode node)
        {
            var tn = new TreeNode(node.Text) { Tag = node };
            foreach (var child in node.Children)
                tn.Nodes.Add(ToTreeNode(child));
            return tn;
        }

        private void OnAfterSelect(object sender, TreeViewEventArgs e)
        {
            if (e.Action == TreeViewAction.ByKeyboard)
                SelectInEditor(e.Node, false);
        }

        private static void SelectInEditor(TreeNode treeNode, bool focusEditor)
        {
            var node = treeNode == null ? null : treeNode.Tag as Hl7TreeNode;
            if (node == null) return;
            try
            {
                EditorText.Select(node.Line, node.StartColumn, node.EndColumn);
                if (focusEditor)
                    EditorText.Editor.GrabFocus();
            }
            catch (Exception)
            {
                // Document changed since the last refresh; ignore.
            }
        }

        private void ApplyEditorColors()
        {
            var npp = new NotepadPPGateway();
            Color back = npp.GetDefaultBackgroundColor();
            Color fore = npp.GetDefaultForegroundColor();
            BackColor = back;
            _tree.BackColor = back;
            _tree.ForeColor = fore;
        }

        private void Register()
        {
            var data = new NppTbData
            {
                hClient = Handle,
                pszName = Text,
                dlgID = Kbg.NppPluginNET.Main.IdShowTree,
                uMask = NppTbMsg.DWS_DF_CONT_RIGHT,
                pszModuleName = Kbg.NppPluginNET.Main.PluginName
            };
            IntPtr ptr = Marshal.AllocHGlobal(Marshal.SizeOf(data));
            Marshal.StructureToPtr(data, ptr, false);
            Win32.SendMessage(PluginBase.nppData._nppHandle, (uint)NppMsg.NPPM_DMMREGASDCKDLG, 0, ptr);
        }
    }
}
