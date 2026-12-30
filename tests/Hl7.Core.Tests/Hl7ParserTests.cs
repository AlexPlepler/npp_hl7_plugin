using System.Linq;
using Xunit;

namespace Hl7.Core.Tests
{
    public class Hl7ParserTests
    {
        [Fact]
        public void Parse_adt()
        {
            var m = Hl7Parser.Parse(Samples.AdtA01).Single();
            Assert.Equal(new[] { "MSH", "PID" }, m.Segments.Select(s => s.Name));

            var pid3 = m.Segments[1].Fields[2];
            Assert.Equal(3, pid3.Number);
            Assert.Equal(7, pid3.StartColumn);
            Assert.Equal(39, pid3.EndColumn);
            Assert.Equal(2, pid3.Repetitions.Count);
            Assert.Equal("67890", pid3.Repetitions[1].Components[0].Value);
            Assert.Equal(23, pid3.Repetitions[1].StartColumn);

            var msh1 = m.Segments[0].Fields[0];
            Assert.Equal(1, msh1.Number); Assert.Equal(3, msh1.StartColumn); Assert.Equal(4, msh1.EndColumn);

            var msh2 = m.Segments[0].Fields[1];
            Assert.Equal(2, msh2.Number);
            Assert.Equal("^~\\&", msh2.Value);
            Assert.Single(msh2.Repetitions);
            Assert.Single(msh2.Repetitions[0].Components);

            Assert.Equal(1, m.Segments[1].Line);
        }

        [Fact]
        public void Parse_component_columns()
        {
            var pid5 = Hl7Parser.Parse(Samples.AdtA01).Single().Segments[1].Fields[4];
            var given = pid5.Repetitions[0].Components[1];
            Assert.Equal(2, given.Index); Assert.Equal("JOHN", given.Value);
            Assert.Equal(45, given.StartColumn); Assert.Equal(49, given.EndColumn);
        }

        [Fact]
        public void Parse_two_messages_mixed_eols_and_noise()
        {
            var text = "log line\n" + Samples.MshLine + "\r\nPID|1\n\n"
                     + Samples.MshLine.Replace("MSG00001", "MSG2") + "\rEVN|A01";
            var ms = Hl7Parser.Parse(text);
            Assert.Equal(2, ms.Count);
            Assert.Equal("EVN", ms[1].Segments[1].Name);
            Assert.Equal(5, ms[1].Segments[1].Line);
        }

        [Fact]
        public void Parse_uses_each_messages_delimiters()
        {
            var ms = Hl7Parser.Parse("MSH#$*!@#A\rPID#1#X$Y");
            Assert.Equal('#', ms[0].Delimiters.Field);
            Assert.Equal("Y", ms[0].Segments[1].Fields[1].Repetitions[0].Components[1].Value);
        }

        [Fact]
        public void Parse_empty() => Assert.Empty(Hl7Parser.Parse(""));

        [Fact]
        public void Bare_msh_line_does_not_throw()
        {
            var ms = Hl7Parser.Parse(Samples.AdtA01 + "MSH");
            Assert.Single(ms);
            Assert.Equal("MSH", ms[0].Segments.Last().Name);
            Assert.Empty(ms[0].Segments.Last().Fields);
        }
    }
}
