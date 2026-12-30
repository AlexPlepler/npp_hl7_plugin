using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Hl7.Core.Tests
{
    public class CaretInfoTests
    {
        static readonly Hl7Dictionary D = Hl7Dictionary.LoadV25();

        static string Describe(IList<string> lines, int lineNo, int col) =>
            CaretInfo.StatusText(i => lines[i], lineNo, col, D);

        [Fact]
        public void Pid5_family_name() =>
            Assert.Equal("PID-5.1  Patient Name – Family Name",
                Describe(new[] { Samples.MshLine, Samples.PidLine }, 1, 41));

        [Fact]
        public void Uses_nearest_preceding_msh_delimiters() =>
            Assert.Equal("PID-2.2  Patient ID – Check Digit",
                Describe(new[] { Samples.MshLine, "MSH#$*!@#A", "PID#1#X$Y" }, 2, 8));

        [Fact]
        public void Non_segment_line_is_null() =>
            Assert.Null(Describe(new[] { "hello world" }, 0, 3));

        [Fact]
        public void Unknown_segment_shows_path_only() =>
            Assert.Equal("ZZZ-1", Describe(new[] { "ZZZ|a" }, 0, 5));

        [Fact]
        public void Msh_further_than_scan_limit_is_ignored()
        {
            var lines = new List<string> { "MSH#$*!@#A" };
            lines.AddRange(Enumerable.Repeat("x", CaretInfo.MaxMshScanLines));
            lines.Add("PID|1|A^B");
            Assert.Equal("PID-2.2  Patient ID – Check Digit", Describe(lines, lines.Count - 1, 9));
        }

        [Fact]
        public void Strips_line_ending() =>
            Assert.Equal("PID-8  Administrative Sex", Describe(new[] { Samples.PidLine + "\r\n" }, 0, Samples.PidLine.Length));

        [Fact]
        public void Non_segment_line_reads_no_other_lines()
        {
            int reads = 0;
            var result = CaretInfo.StatusText(i => { reads++; return "public void Main()"; }, 4000, 3, D);
            Assert.Null(result);
            Assert.Equal(1, reads);
        }

        [Theory]
        [InlineData("INFO something happened")]
        [InlineData("SELECT * FROM x")]
        [InlineData("ERROR: boom")]
        public void Log_like_lines_read_no_other_lines(string line)
        {
            int reads = 0;
            Assert.Null(CaretInfo.StatusText(i => { reads++; return line; }, 9999, 2, D));
            Assert.Equal(1, reads);
        }
    }
}
