using DeskScope.Core.Formatting;
using Xunit;

namespace DeskScope.Core.Tests;

public sealed class ByteFormatterTests
{
    [Theory]
    [InlineData(0UL, "0 B")]
    [InlineData(1024UL, "1 KB")]
    [InlineData(1048576UL, "1 MB")]
    [InlineData(1073741824UL, "1 GB")]
    public void Format_UsesExpectedUnit(ulong bytes, string expected)
    {
        Assert.Equal(expected, ByteFormatter.Format(bytes));
    }

    [Fact]
    public void Format_HandlesFractionalValues()
    {
        Assert.Equal("1.5 KB", ByteFormatter.Format(1536));
    }
}
