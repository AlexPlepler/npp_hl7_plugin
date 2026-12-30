using System.Collections.Generic;

namespace Hl7.Core
{
    /// <summary>One node of the message tree; Line/StartColumn/EndColumn locate its text (char columns, end exclusive).</summary>
    public sealed class Hl7TreeNode
    {
        public Hl7TreeNode(string text, int line, int startColumn, int endColumn)
        {
            Text = text;
            Line = line;
            StartColumn = startColumn;
            EndColumn = endColumn;
        }

        public string Text { get; }
        public int Line { get; }
        public int StartColumn { get; }
        public int EndColumn { get; }
        public List<Hl7TreeNode> Children { get; } = new List<Hl7TreeNode>();
    }

    /// <summary>Turns parsed messages into labelled tree nodes: message › segment › field › [repetition] › component.</summary>
    public static class Hl7TreeBuilder
    {
        public const int MaxValueLength = 100;

        public static List<Hl7TreeNode> Build(IReadOnlyList<Hl7Message> messages, Hl7Dictionary dictionary)
        {
            var roots = new List<Hl7TreeNode>();
            for (int i = 0; i < messages.Count; i++)
                roots.Add(MessageNode(messages[i], i + 1, dictionary));
            return roots;
        }

        private static Hl7TreeNode MessageNode(Hl7Message message, int number, Hl7Dictionary dict)
        {
            Hl7Segment msh = message.Segments[0];
            string type = msh.Fields.Count > 8 ? msh.Fields[8].Value : "";
            var node = new Hl7TreeNode("Message " + number + " (" + type + ")", msh.Line, 0, SegmentEnd(msh));
            foreach (var segment in message.Segments)
                node.Children.Add(SegmentNode(segment, dict));
            return node;
        }

        private static Hl7TreeNode SegmentNode(Hl7Segment segment, Hl7Dictionary dict)
        {
            string name = dict == null ? null : dict.SegmentName(segment.Name);
            string text = name == null ? segment.Name : segment.Name + " \u2013 " + name;
            var node = new Hl7TreeNode(text, segment.Line, 0, SegmentEnd(segment));

            foreach (var field in segment.Fields)
            {
                if (field.Value.Length == 0)
                    continue;
                node.Children.Add(FieldNode(segment, field, dict));
            }
            return node;
        }

        private static Hl7TreeNode FieldNode(Hl7Segment segment, Hl7Field field, Hl7Dictionary dict)
        {
            string path = segment.Name + "-" + field.Number;
            string name = dict == null ? null : dict.FieldName(segment.Name, field.Number);
            string label = (name == null ? path : path + "  " + name) + ": " + Shorten(field.Value);
            var node = new Hl7TreeNode(label, segment.Line, field.StartColumn, field.EndColumn);
            string dataType = dict == null ? null : dict.DataType(segment.Name, field.Number);

            if (field.Repetitions.Count > 1)
            {
                foreach (var rep in field.Repetitions)
                {
                    var repNode = new Hl7TreeNode("[" + rep.Index + "]: " + Shorten(rep.Value), segment.Line, rep.StartColumn, rep.EndColumn);
                    AddComponents(repNode, rep, segment.Line, dataType, dict);
                    node.Children.Add(repNode);
                }
            }
            else if (field.Repetitions.Count == 1)
            {
                AddComponents(node, field.Repetitions[0], segment.Line, dataType, dict);
            }
            return node;
        }

        private static void AddComponents(Hl7TreeNode parent, Hl7Repetition rep, int line, string dataType, Hl7Dictionary dict)
        {
            if (rep.Components.Count < 2)
                return;
            foreach (var comp in rep.Components)
            {
                if (comp.Value.Length == 0)
                    continue;
                string name = dict == null ? null : dict.ComponentName(dataType, comp.Index);
                string label = "." + comp.Index + (name == null ? "" : "  " + name) + ": " + Shorten(comp.Value);
                parent.Children.Add(new Hl7TreeNode(label, line, comp.StartColumn, comp.EndColumn));
            }
        }

        private static int SegmentEnd(Hl7Segment segment) =>
            segment.Fields.Count == 0 ? segment.Name.Length : segment.Fields[segment.Fields.Count - 1].EndColumn;

        private static string Shorten(string value) =>
            value.Length > MaxValueLength ? value.Substring(0, MaxValueLength) + "\u2026" : value;
    }
}
