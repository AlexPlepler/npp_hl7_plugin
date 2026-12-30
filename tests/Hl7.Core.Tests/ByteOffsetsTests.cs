using System.Text;
using Xunit;

namespace Hl7.Core.Tests
{
    public class ByteOffsetsTests
    {
        const string Line = "PID|1||1||MÜLLER^JOSÉ";

        [Fact]
        public void Utf8_char_to_byte() => Assert.Equal(18, ByteOffsets.ToByteColumn(Line, 17, Encoding.UTF8));

        [Fact]
        public void Utf8_byte_to_char() => Assert.Equal(17, ByteOffsets.ToCharColumn(Line, 18, Encoding.UTF8));

        [Fact]
        public void Utf8_byte_inside_multibyte_char_rounds_down() => Assert.Equal(11, ByteOffsets.ToCharColumn(Line, 12, Encoding.UTF8));

        [Fact]
        public void Latin1_is_one_to_one() => Assert.Equal(17, ByteOffsets.ToByteColumn(Line, 17, Encoding.GetEncoding(28591)));
    }
}
