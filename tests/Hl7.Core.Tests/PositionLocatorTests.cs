using Xunit;

namespace Hl7.Core.Tests
{
    public class PositionLocatorTests
    {
        [Theory]
        [InlineData(Samples.PidLine, 0, "PID")]
        [InlineData(Samples.PidLine, 3, "PID")]
        [InlineData(Samples.PidLine, 4, "PID-1")]
        [InlineData(Samples.PidLine, 7, "PID-3[1].1")]
        [InlineData(Samples.PidLine, 25, "PID-3[2].1")]
        [InlineData(Samples.PidLine, 41, "PID-5.1")]
        [InlineData(Samples.PidLine, 45, "PID-5.2")]
        [InlineData(Samples.PidLine, 999, "PID-8")]
        [InlineData(Samples.MshLine, 3, "MSH-1")]
        [InlineData(Samples.MshLine, 5, "MSH-2")]
        [InlineData(Samples.MshLine, 10, "MSH-3")]
        public void Locate_returns_path(string line, int col, string expected) =>
            Assert.Equal(expected, PositionLocator.Locate(line, col, Delimiters.Default).ToString());

        [Fact]
        public void Locate_subcomponent() =>
            Assert.Equal("OBX-5.1.2", PositionLocator.Locate("OBX|1|CE|X|1|A&B^C", 16, Delimiters.Default).ToString());

        [Theory]
        [InlineData("public static void Main()")]
        [InlineData("")]
        [InlineData("pid|1")]
        public void Locate_non_segment_is_null(string line) =>
            Assert.Null(PositionLocator.Locate(line, 2, Delimiters.Default));

        [Fact]
        public void Locate_segment_name_only_line() =>
            Assert.Equal("EVN", PositionLocator.Locate("EVN", 3, Delimiters.Default).ToString());

        [Fact]
        public void Subcomponent_without_component_separator_shows_component_1() =>
            Assert.Equal("PID-3.1.2", PositionLocator.Locate("PID|1||A&B", 10, Delimiters.Default).ToString());
    }
}
