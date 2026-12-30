using System.Linq;
using Xunit;

namespace Hl7.Core.Tests
{
    public class Hl7TreeBuilderTests
    {
        static readonly Hl7Dictionary D = Hl7Dictionary.LoadV25();

        static Hl7TreeNode Root(string text) => Hl7TreeBuilder.Build(Hl7Parser.Parse(text), D).Single();

        static Hl7TreeNode Child(Hl7TreeNode n, string prefix) => n.Children.Single(c => c.Text.StartsWith(prefix));

        [Fact]
        public void Message_and_segment_labels()
        {
            var root = Root(Samples.AdtA01);
            Assert.Equal("Message 1 (ADT^A01^ADT_A01)", root.Text);
            Assert.Equal(new[] { "MSH – Message Header", "PID – Patient Identification" }, root.Children.Select(c => c.Text));
        }

        [Fact]
        public void Empty_fields_are_skipped()
        {
            var pid = Root(Samples.AdtA01).Children[1];
            Assert.Equal("PID-1  Set ID - PID: 1", pid.Children[0].Text);
            Assert.DoesNotContain(pid.Children, c => c.Text.StartsWith("PID-2 "));
        }

        [Fact]
        public void Repetitions_then_components()
        {
            var pid3 = Child(Root(Samples.AdtA01).Children[1], "PID-3 ");
            Assert.Equal("PID-3  Patient Identifier List: 12345^^^HOSP^MR~67890^^^STATE^SS", pid3.Text);
            Assert.Equal(new[] { "[1]: 12345^^^HOSP^MR", "[2]: 67890^^^STATE^SS" }, pid3.Children.Select(c => c.Text));
            var rep2 = pid3.Children[1];
            Assert.Equal(new[] { ".1  ID Number: 67890", ".4  Assigning Authority: STATE", ".5  Identifier Type Code: SS" },
                rep2.Children.Select(c => c.Text));
        }

        [Fact]
        public void Component_node_points_at_text()
        {
            var family = Child(Root(Samples.AdtA01).Children[1], "PID-5 ").Children[0];
            Assert.Equal(".1  Family Name: DOE", family.Text);
            Assert.Equal(1, family.Line);
            Assert.Equal(41, family.StartColumn);
            Assert.Equal(44, family.EndColumn);
        }

        [Fact]
        public void Simple_field_has_no_children()
        {
            var sex = Child(Root(Samples.AdtA01).Children[1], "PID-8 ");
            Assert.Equal("PID-8  Administrative Sex: M", sex.Text);
            Assert.Empty(sex.Children);
        }

        [Fact]
        public void Msh_separator_fields()
        {
            var msh = Root(Samples.AdtA01).Children[0];
            Assert.Equal("MSH-1  Field Separator: |", msh.Children[0].Text);
            Assert.Equal("MSH-2  Encoding Characters: ^~\\&", msh.Children[1].Text);
            Assert.Empty(msh.Children[1].Children);
        }

        [Fact]
        public void Unknown_segment_and_field()
        {
            var root = Root(Samples.MshLine + "\rZZZ|a");
            var zzz = root.Children[1];
            Assert.Equal("ZZZ", zzz.Text);
            Assert.Equal("ZZZ-1: a", zzz.Children[0].Text);
        }

        [Fact]
        public void Long_values_are_shortened()
        {
            var big = new string('A', 300);
            var obx5 = Child(Root(Samples.MshLine + "\rOBX|1|ED|X||" + big).Children[1], "OBX-5 ");
            Assert.EndsWith("…", obx5.Text);
            Assert.True(obx5.Text.Length < 140);
            Assert.Equal(300, obx5.EndColumn - obx5.StartColumn);
        }

        [Fact]
        public void Messages_are_numbered()
        {
            var roots = Hl7TreeBuilder.Build(Hl7Parser.Parse(Samples.AdtA01 + Samples.AdtA01), D);
            Assert.Equal(new[] { "Message 1 (ADT^A01^ADT_A01)", "Message 2 (ADT^A01^ADT_A01)" }, roots.Select(r => r.Text));
        }
    }
}
