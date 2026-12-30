using Xunit;

namespace Hl7.Core.Tests
{
    public class MessageFormatterTests
    {
        [Fact]
        public void Cr_to_crlf() =>
            Assert.Equal("MSH|x\r\nPID|1\r\n", MessageFormatter.SplitSegments("MSH|x\rPID|1\r", "\r\n"));

        [Fact]
        public void Idempotent()
        {
            var once = MessageFormatter.SplitSegments(Samples.AdtA01, "\n");
            Assert.Equal(once, MessageFormatter.SplitSegments(once, "\n"));
        }

        [Fact]
        public void Mixed() => Assert.Equal("a\nb\nc", MessageFormatter.SplitSegments("a\r\nb\rc", "\n"));

        [Fact]
        public void Crlf_target_keeps_crlf() => Assert.Equal("a\r\nb", MessageFormatter.SplitSegments("a\r\nb", "\r\n"));

        [Theory]
        [InlineData(0, "\r\n")]
        [InlineData(1, "\r")]
        [InlineData(2, "\n")]
        [InlineData(99, "\r\n")]
        public void Eol_from_scintilla_mode(int mode, string expected) =>
            Assert.Equal(expected, MessageFormatter.EolFromScintillaMode(mode));
    }
}
