using Xunit;

namespace Hl7.Core.Tests
{
    public class DelimitersTests
    {
        [Fact]
        public void TryParse_custom()
        {
            Assert.True(Delimiters.TryParse("MSH#$*!@#APP", out var d));
            Assert.Equal('#', d.Field); Assert.Equal('$', d.Component); Assert.Equal('*', d.Repetition);
            Assert.Equal('!', d.Escape); Assert.Equal('@', d.Subcomponent);
            Assert.Equal("MSH-3", PositionLocator.Locate("MSH#$*!@#APP", 10, d).ToString());
        }

        [Fact]
        public void TryParse_truncated_falls_back()
        {
            Assert.True(Delimiters.TryParse("MSH|^~\\|APP", out var d));
            Assert.Equal('\\', d.Escape); Assert.Equal('&', d.Subcomponent);
        }

        [Fact]
        public void TryParse_not_msh() => Assert.False(Delimiters.TryParse("PID|1", out _));

        [Fact]
        public void Default_is_standard()
        {
            var d = Delimiters.Default;
            Assert.Equal("|^~\\&", new string(new[] { d.Field, d.Component, d.Repetition, d.Escape, d.Subcomponent }));
        }
    }
}
