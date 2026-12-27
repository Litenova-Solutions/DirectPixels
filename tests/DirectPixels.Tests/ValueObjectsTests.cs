using DirectPixels.Abstractions.Pixels;
using Xunit;

namespace DirectPixels.Tests;

public sealed class ValueObjectsTests
{
    [Fact]
    public void PixelColor_ToBgra32AndFromBgra32_RoundTripsAllChannels()
    {
        PixelColor color = new(0x12, 0x34, 0x56, 0x78);
        uint packed = color.ToBgra32();

        Assert.Equal(0x78123456u, packed);
        Assert.Equal(color, PixelColor.FromBgra32(packed));
        Assert.Equal(new PixelColor(0, 0, 0, 255), PixelColor.Black);
        Assert.Equal(new PixelColor(255, 255, 255, 255), PixelColor.White);
        Assert.Equal(new PixelColor(0, 0, 0, 0), PixelColor.Transparent);
    }

    [Fact]
    public void PixelRect_IntersectUnionAndContains_HandleEmptyAndDisjointBounds()
    {
        PixelRect a = new(10, 20, 30, 40);
        PixelRect b = new(25, 35, 30, 40);
        PixelRect disjoint = new(100, 100, 10, 10);

        Assert.False(a.IsEmpty);
        Assert.True(PixelRect.Empty.IsEmpty);
        Assert.True(new PixelRect(0, 0, 0, 10).IsEmpty);
        Assert.True(new PixelRect(0, 0, 10, -1).IsEmpty);

        Assert.Equal(new PixelRect(25, 35, 15, 25), a.Intersect(b));
        Assert.Equal(PixelRect.Empty, a.Intersect(disjoint));
        Assert.Equal(PixelRect.Empty, a.Intersect(PixelRect.Empty));

        Assert.Equal(new PixelRect(10, 20, 45, 55), a.Union(b));
        Assert.Equal(a, a.Union(PixelRect.Empty));
        Assert.Equal(b, PixelRect.Empty.Union(b));

        Assert.True(a.Contains(new PixelPoint(10, 20)));
        Assert.True(a.Contains(new PixelPoint(39, 59)));
        Assert.False(a.Contains(new PixelPoint(40, 20)));
        Assert.False(a.Contains(new PixelPoint(10, 60)));
        Assert.False(PixelRect.Empty.Contains(new PixelPoint(0, 0)));
    }
}
