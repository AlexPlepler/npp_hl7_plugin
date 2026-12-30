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
        /// <summary>Above this size the tree is not built at all.</summary>
        public const int MaxDocumentBytes = 5 * 1024 * 1024;
        /// <summary>Above this size the tree only refreshes on tab switch or the Refresh button, not while typing.</summary>
        public const int AutoRefreshMaxBytes = 1024 * 1024;

        private const int WM_NOTIFY = 0x004E;
        private const uint DMN_CLOSE = 1050 + 1; // DMN_FIRST + 1 (Notepad++ Docking.h)
        private const string LazyMarker = "\u0001lazy";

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
            _tree.BeforeExpand += (s, e) => LoadChildren(e.Node);
            _tree.AfterSelect += OnAfterSelect;
            _tree.NodeMouseClick += OnNodeMouseClick;

            Controls.Add(_tree);
            Controls.Add(refresh);

            _debounce = new Timer { Interval = 500 };
            _debounce.Tick += (s, e) => { _debounce.Stop(); RefreshFromEditor(); };
        }

        public bool IsShown { get; private set; }

        /// <summary>Raised when the panel is shown or hidden (menu, or its own close button).</summary>
        public event Action<bool> VisibilityChanged;

        /// <summary>Shows or hides the panel; the first call registers it with Notepad++'s docking manager.</summary>
        public void Toggle()
        {
            if (!_registered)
            {
                Register();
                _registered = true;
                SetShown(true);
                RefreshFromEditor();
                return;
            }

            var npp = new NotepadPPGateway();
            if (IsShown) npp.HideDockingForm(this); else npp.ShowDockingForm(this);
            SetShown(!IsShown);
            if (IsShown) RefreshFromEditor();
        }

        /// <summary>Call on every text change; refreshes 500 ms after typing stops, only while visible and for smaller files.</summary>
        public void OnTextChanged()
        {
            if (!IsShown) return;
            _debounce.Stop();
            if (EditorText.Editor.GetLength() <= AutoRefreshMaxBytes)
                _debounce.Start();
        }

        public void RefreshFromEditor()
        {
            if (!IsShown) return;
            try
            {
                var editor = EditorText.Editor;
                long length = editor.GetLength();
                if (length > MaxDocumentBytes)
                {
                    ShowMessage("File too large for the message tree (over 5 MB).");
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

            // Remember what was open, so editing with the panel visible keeps the user's place.
            var expanded = new HashSet<string>();
            CollectExpanded(_tree.Nodes, "", expanded);
            string selected = _tree.SelectedNode == null ? null : KeyOf(_tree.SelectedNode);
            bool firstFill = _tree.Nodes.Count == 0 || !(_tree.Nodes[0].Tag is Hl7TreeNode);

            _tree.BeginUpdate();
            try
            {
                _tree.Nodes.Clear();
                if (roots.Count == 0)
                    _tree.Nodes.Add(new TreeNode("No HL7 message (no MSH segment) in this document."));
                foreach (var root in roots)
                    _tree.Nodes.Add(ToLazyTreeNode(root));

                if (firstFill && roots.Count == 1)
                    _tree.Nodes[0].Expand();
                else
                    Restore(_tree.Nodes, "", expanded, selected);
            }
            finally
            {
                _tree.EndUpdate();
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_NOTIFY && m.LParam != IntPtr.Zero)
            {
                var header = (ScNotificationHeader)Marshal.PtrToStructure(m.LParam, typeof(ScNotificationHeader));
                if (header.Code == DMN_CLOSE)
                {
                    _debounce.Stop();
                    SetShown(false);
                }
            }
            base.WndProc(ref m);
        }

        private void SetShown(bool shown)
        {
            IsShown = shown;
            var handler = VisibilityChanged;
            if (handler != null) handler(shown);
        }

        private void ShowMessage(string text)
        {
            _tree.Nodes.Clear();
            _tree.Nodes.Add(new TreeNode(text));
        }

        // Children are created only when a node is expanded: big batches have hundreds of thousands of nodes.
        private static TreeNode ToLazyTreeNode(Hl7TreeNode node)
        {
            var tn = new TreeNode(node.Text) { Tag = node };
            if (node.Children.Count > 0)
                tn.Nodes.Add(new TreeNode(LazyMarker));
            return tn;
        }

        private static void LoadChildren(TreeNode tn)
        {
            if (tn.Nodes.Count != 1 || tn.Nodes[0].Text != LazyMarker) return;
            var node = (Hl7TreeNode)tn.Tag;
            tn.Nodes.Clear();
            foreach (var child in node.Children)
                tn.Nodes.Add(ToLazyTreeNode(child));
        }

        private static string KeyOf(TreeNode tn) => tn.Parent == null ? tn.Index.ToString() : KeyOf(tn.Parent) + "/" + tn.Index;

        private static void CollectExpanded(TreeNodeCollection nodes, string prefix, HashSet<string> keys)
        {
            foreach (TreeNode tn in nodes)
            {
                if (!tn.IsExpanded) continue;
                string key = prefix + tn.Index;
                keys.Add(key);
                CollectExpanded(tn.Nodes, key + "/", keys);
            }
        }

        private void Restore(TreeNodeCollection nodes, string prefix, HashSet<string> expanded, string selected)
        {
            foreach (TreeNode tn in nodes)
            {
                string key = prefix + tn.Index;
                if (key == selected)
                    _tree.SelectedNode = tn;
                if (expanded.Contains(key))
                {
                    tn.Expand();
                    Restore(tn.Nodes, key + "/", expanded, selected);
                }
            }
        }

        private void OnNodeMouseClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            var hit = _tree.HitTest(e.Location).Location;
            if (hit == TreeViewHitTestLocations.Label || hit == TreeViewHitTestLocations.Image)
                SelectInEditor(e.Node, true);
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
