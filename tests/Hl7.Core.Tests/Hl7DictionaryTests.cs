using System.IO;
using Xunit;

namespace Hl7.Core.Tests
{
    public class Hl7DictionaryTests
    {
        static readonly Hl7Dictionary D = Hl7Dictionary.LoadV25();

        [Fact]
        public void Field_and_component() =>
            Assert.Equal("Patient Name – Family Name",
                D.Describe(PositionLocator.Locate(Samples.PidLine, 41, Delimiters.Default)));

        [Fact]
        public void Field_only_when_no_component() =>
            Assert.Equal("Administrative Sex", D.Describe(PositionLocator.Locate(Samples.PidLine, 999, Delimiters.Default)));

        [Fact]
        public void Describe_segment() =>
            Assert.Equal("Patient Identification", D.Describe(PositionLocator.Locate(Samples.PidLine, 0, Delimiters.Default)));

        [Fact]
        public void Segment_only() => Assert.Equal("Patient Identification", D.SegmentName("PID"));

        [Fact]
        public void Msh9() => Assert.Equal("Message Type", D.FieldName("MSH", 9));

        [Fact]
        public void Msh9_component() =>
            Assert.Equal("Message Type – Trigger Event", D.Describe(new Hl7Path("MSH", 9, 0, 2, 0)));

        [Fact]
        public void Unknown_is_null()
        {
            Assert.Null(D.FieldName("ZZZ", 1));
            Assert.Null(D.FieldName("PID", 999));
            Assert.Null(D.Describe(new Hl7Path("ZZZ", 1, 0, 0, 0)));
        }

        [Fact]
        public void Unknown_component_shows_field_only() =>
            Assert.Equal("Patient Name", D.Describe(new Hl7Path("PID", 5, 0, 99, 0)));

        [Fact]
        public void Parse_ignores_comments_and_blank_lines()
        {
            var d = Hl7Dictionary.Parse(new StringReader("# c\n\nSEG\tZPI\tCustom\nFLD\tZPI-1\tST\tThing\n"));
            Assert.Equal("Custom", d.SegmentName("ZPI"));
            Assert.Equal("Thing", d.FieldName("ZPI", 1));
            Assert.Equal("ST", d.DataType("ZPI", 1));
        }

        [Theory]
        [InlineData("MSH")] [InlineData("EVN")] [InlineData("PID")] [InlineData("PD1")] [InlineData("NK1")]
        [InlineData("PV1")] [InlineData("PV2")] [InlineData("OBR")] [InlineData("OBX")] [InlineData("ORC")]
        [InlineData("AL1")] [InlineData("DG1")] [InlineData("IN1")] [InlineData("NTE")]
        public void Has_segment_and_field1(string seg)
        {
            Assert.NotNull(D.SegmentName(seg));
            Assert.NotNull(D.FieldName(seg, 1));
        }

        [Theory]
        [InlineData("CX")] [InlineData("XPN")] [InlineData("XAD")] [InlineData("XTN")] [InlineData("CE")]
        [InlineData("CWE")] [InlineData("HD")] [InlineData("EI")] [InlineData("PL")] [InlineData("XCN")]
        [InlineData("MSG")] [InlineData("PT")] [InlineData("VID")]
        public void Has_component1(string dataType) => Assert.NotNull(D.ComponentName(dataType, 1));
    }
}
