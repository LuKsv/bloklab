using System.Drawing.Drawing2D;
using BlokLab.WinForms.Photo;

namespace BlokLab.WinForms.Tests.Photo;

/// <summary>Improving the photo before it is sent: contrast, lighting, tilt, and the preview of what is sent.</summary>
public sealed class EnhanceTests
{
    private static double Spread(Bitmap bitmap)
    {
        double sum = 0;
        double sumSquares = 0;
        int count = 0;
        for (int y = 0; y < bitmap.Height; y += 2)
        {
            for (int x = 0; x < bitmap.Width; x += 2)
            {
                Color c = bitmap.GetPixel(x, y);
                double gray = (c.R + c.G + c.B) / 3d;
                sum += gray;
                sumSquares += gray * gray;
                count++;
            }
        }

        double mean = sum / count;
        return Math.Sqrt((sumSquares / count) - (mean * mean));
    }

    // A page of text lines, grey and dull: paper 150, ink 110.
    private static Bitmap DullPage(int width = 400, int height = 300, int gradient = 0)
    {
        var bitmap = new Bitmap(width, height);
        using Graphics g = Graphics.FromImage(bitmap);
        g.Clear(Color.FromArgb(150, 150, 150));
        using var ink = new Pen(Color.FromArgb(110, 110, 110), 3);
        for (int y = 30; y < height - 20; y += 25)
        {
            g.DrawLine(ink, 30, y, width - 30, y);
        }

        if (gradient > 0)
        {
            using var shade = new LinearGradientBrush(new Rectangle(0, 0, width, height), Color.FromArgb(0, 0, 0, 0), Color.FromArgb(gradient, 0, 0, 0), 0f);
            g.FillRectangle(shade, 0, 0, width, height);
        }

        return bitmap;
    }

    [Fact]
    public void AGreyPicture_KeepsItsSize_AndAFlatOneStaysFlat()
    {
        using var flat = new Bitmap(120, 80);
        using (Graphics g = Graphics.FromImage(flat))
        {
            g.Clear(Color.Gray);
        }

        using Bitmap result = PhotoEnhance.Improve(flat);

        Assert.Equal((120, 80), (result.Width, result.Height));
        Assert.True(Spread(result) < 2);
    }

    [Fact]
    public void TheContrast_Grows()
    {
        using Bitmap page = DullPage();

        using Bitmap result = PhotoEnhance.Improve(page);

        Assert.True(Spread(result) > Spread(page) * 3, $"{Spread(result)} vs {Spread(page)}");
    }

    [Fact]
    public void AnUnevenLight_IsEvenedOut()
    {
        using Bitmap page = DullPage(gradient: 140);

        using Bitmap result = PhotoEnhance.Improve(page);

        // The paper (between the lines) is about as bright at the left edge as at the right edge.
        double left = result.GetPixel(10, 40).R;
        double right = result.GetPixel(page.Width - 10, 40).R;
        double leftBefore = page.GetPixel(10, 40).R;
        double rightBefore = page.GetPixel(page.Width - 10, 40).R;
        Assert.True(Math.Abs(left - right) < Math.Abs(leftBefore - rightBefore) / 2, $"{left} {right} / {leftBefore} {rightBefore}");
    }

    [Theory]
    [InlineData(3.0)]
    [InlineData(-4.0)]
    public void ATiltedPage_IsDetectedAndLevelled(double tilt)
    {
        using Bitmap page = DullPage(500, 400);
        using Bitmap tilted = PhotoEnhance.Rotate(page, tilt);

        double found = PhotoEnhance.DetectTilt(tilted);
        using Bitmap fixedPage = PhotoEnhance.Straighten(tilted);

        Assert.InRange(found, -tilt - 0.8, -tilt + 0.8);
        Assert.Equal(0, PhotoEnhance.DetectTilt(fixedPage), 0.8);
    }

    [Fact]
    public void AStraightPage_IsNotTurned()
    {
        using Bitmap page = DullPage();

        using Bitmap result = PhotoEnhance.Straighten(page);

        Assert.Equal(0, PhotoEnhance.DetectTilt(page));
        Assert.Equal((page.Width, page.Height), (result.Width, result.Height));
    }

    [Fact]
    public void ThePreview_IsTheSamePictureThatIsSent()
    {
        using var main = new MainForm(() => false);
        using var window = new PhotoForm(main.Palette, null, null);
        window.LoadBitmap(DullPage());
        window.ImproveQuality = true;
        window.ShowPreview = true;

        Assert.NotNull(window.Prepared);
        Assert.NotSame(window.Image, window.Prepared);
        Assert.Equal((400, 300), (window.Prepared!.Width, window.Prepared.Height));
        Assert.True(Spread(window.Prepared) > Spread(window.Image!));

        window.ImproveQuality = false;
        Assert.Same(window.Image, window.Prepared);
    }

    [Fact]
    public void TheCrop_SurvivesTheOptionsButNotALevelling()
    {
        using var main = new MainForm(() => false);
        using var window = new PhotoForm(main.Palette, null, null);
        window.LoadBitmap(DullPage());
        window.CropRectangle = new Rectangle(50, 50, 100, 100);

        window.ImproveQuality = true;
        Assert.Equal(new Rectangle(50, 50, 100, 100), window.CropRectangle);

        window.StraightenPhoto = true;   // a straight page: unchanged size, but the crop is dropped
        Assert.Null(window.CropRectangle);
    }
}
