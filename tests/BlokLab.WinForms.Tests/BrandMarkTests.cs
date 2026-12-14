using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests;

public class BrandMarkTests
{
    [Theory]
    [InlineData(16)]
    [InlineData(32)]
    [InlineData(64)]
    [InlineData(256)]
    [InlineData(512)]
    public void Render_HasTheSizeAndTransparentCorners(int size)
    {
        using Bitmap image = BrandMark.Render(size, BrandStyle.Light);

        Assert.Equal(new Size(size, size), image.Size);
        Assert.True(image.GetPixel(0, 0).A < 200);
        Assert.True(image.GetPixel(size - 1, size - 1).A < 200);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(513)]
    public void Render_RefusesSizesOutsideTheRange(int size)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BrandMark.Render(size, BrandStyle.Light));
    }

    [Fact]
    public void Light_IsBlueSquareWithWhiteBlocksAndArrow()
    {
        using Bitmap image = BrandMark.Render(256, BrandStyle.Light);

        Assert.Equal(Theme.Light.Accent.ToArgb(), image.GetPixel(128, 40).ToArgb());
        Assert.Equal(Color.White.ToArgb(), image.GetPixel(64, 128).ToArgb());
        Assert.Equal(Color.White.ToArgb(), image.GetPixel(192, 128).ToArgb());
        Assert.Equal(Color.White.ToArgb(), image.GetPixel(112, 128).ToArgb());
    }

    [Fact]
    public void Dark_UsesTheLighterAccent()
    {
        using Bitmap image = BrandMark.Render(256, BrandStyle.Dark);

        Assert.Equal(Theme.Dark.Accent.ToArgb(), image.GetPixel(128, 40).ToArgb());
    }

    [Fact]
    public void Mono_HasNoSquareAndOneColour()
    {
        Color red = Color.FromArgb(200, 30, 30);
        using Bitmap image = BrandMark.Render(256, BrandStyle.Mono, red);

        Assert.Equal(0, image.GetPixel(128, 40).A);
        Assert.Equal(red.ToArgb(), image.GetPixel(64, 128).ToArgb());
        for (int x = 0; x < 256; x += 5)
        {
            for (int y = 0; y < 256; y += 5)
            {
                Color pixel = image.GetPixel(x, y);
                Assert.True(pixel.A < 255 || (pixel.R == red.R && pixel.G == red.G && pixel.B == red.B));
            }
        }
    }

    [Fact]
    public void SmallSize_StillShowsBothBlocks()
    {
        using Bitmap image = BrandMark.Render(16, BrandStyle.Light);

        Assert.True(image.GetPixel(4, 8).R > 200);
        Assert.True(image.GetPixel(12, 8).R > 200);
        Assert.True(image.GetPixel(8, 2).R < 100);
    }

    [Fact]
    public void AppIcon_HasAllSizes_AndEachSizeCanBeSelected()
    {
        using Icon all = AppIcon.Load();

        foreach (int size in AppIcon.Sizes.Where(size => size <= 64))
        {
            using var icon = new Icon(all, size, size);
            Assert.Equal(new Size(size, size), icon.Size);
        }
    }
}
