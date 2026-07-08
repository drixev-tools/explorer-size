using ExplorerSize.Core.Coloring;
using ExplorerSize.Core.Formatting;

namespace ExplorerSize.Core.Tests;

public class SizeFormatterTests
{
    [Theory]
    [InlineData(0, "0 B")]
    [InlineData(512, "512 B")]
    [InlineData(1024, "1 KB")]
    [InlineData(1536, "1.5 KB")]
    [InlineData(1048576, "1 MB")]
    [InlineData(1073741824, "1 GB")]
    public void FormatsBytesToHumanReadable(long bytes, string expected)
    {
        Assert.Equal(expected, SizeFormatter.Format(bytes));
    }

    [Fact]
    public void NegativeBytesFormatWithSign()
    {
        Assert.Equal("-1 KB", SizeFormatter.Format(-1024));
    }
}

public class HeatMapTests
{
    [Fact]
    public void NormalizeReturnsRatioClampedTo01()
    {
        Assert.Equal(0d, HeatMap.Normalize(0, 100));
        Assert.Equal(0.5d, HeatMap.Normalize(50, 100));
        Assert.Equal(1d, HeatMap.Normalize(100, 100));
    }

    [Fact]
    public void NormalizeHandlesZeroMax()
    {
        Assert.Equal(0d, HeatMap.Normalize(0, 0));
        Assert.Equal(0d, HeatMap.Normalize(10, 0));
    }

    [Fact]
    public void LargerValuesMapToWarmerColors()
    {
        var small = HeatMap.ColorFor(10, 100);
        var large = HeatMap.ColorFor(100, 100);

        Assert.True(large.R >= small.R);
        Assert.True(large.B <= small.B);
    }
}
