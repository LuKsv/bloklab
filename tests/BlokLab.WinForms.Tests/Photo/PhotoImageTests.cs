using System.Drawing.Imaging;
using BlokLab.WinForms.Photo;

namespace BlokLab.WinForms.Tests.Photo;

public sealed class PhotoImageTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "bloklab-img-" + Guid.NewGuid().ToString("N"));

    public PhotoImageTests() => Directory.CreateDirectory(_directory);

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private string Save(string name, int width, int height, ImageFormat format)
    {
        string path = Path.Combine(_directory, name);
        using var bitmap = new Bitmap(width, height);
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            g.Clear(Color.White);
            g.FillRectangle(Brushes.Black, 0, 0, width / 2, height / 2);
        }

        bitmap.Save(path, format);
        return path;
    }

    [Theory]
    [InlineData("a.png", true)]
    [InlineData("a.jpg", false)]
    public void PngAndJpg_AreRead(string name, bool png)
    {
        string path = Save(name, 40, 20, png ? ImageFormat.Png : ImageFormat.Jpeg);

        using Bitmap? bitmap = PhotoImage.Load(path, out string? error);

        Assert.Null(error);
        Assert.Equal((40, 20), (bitmap!.Width, bitmap.Height));
    }

    [Fact]
    public void AMissingFile_AnotherFormat_AndAnUnreadableFile_GivePolishMessages()
    {
        Assert.Null(PhotoImage.Load(Path.Combine(_directory, "brak.png"), out string? missing));
        Assert.Contains("Nie ma takiego pliku", missing, StringComparison.Ordinal);

        Assert.Null(PhotoImage.Load(Save("a.gif", 10, 10, ImageFormat.Gif), out string? other));
        Assert.Contains("tylko zdjęcia JPG i PNG", other, StringComparison.Ordinal);

        string junk = Path.Combine(_directory, "junk.png");
        File.WriteAllText(junk, "to nie jest obraz");
        Assert.Null(PhotoImage.Load(junk, out string? bad));
        Assert.Contains("Nie mogę wczytać", bad, StringComparison.Ordinal);
    }

    [Fact]
    public void Rotating_SwapsTheSidesAndLeavesTheOriginal()
    {
        using var source = new Bitmap(30, 10);

        using Bitmap right = PhotoImage.Rotate(source, clockwise: true);
        using Bitmap left = PhotoImage.Rotate(source, clockwise: false);

        Assert.Equal((10, 30), (right.Width, right.Height));
        Assert.Equal((10, 30), (left.Width, left.Height));
        Assert.Equal((30, 10), (source.Width, source.Height));
    }

    [Fact]
    public void ALargePhoto_IsScaledDownToTheLimit_AsAJpeg()
    {
        using var big = new Bitmap(4000, 3000);

        byte[] jpeg = PhotoImage.ToJpeg(big);

        using var stream = new MemoryStream(jpeg);
        using var decoded = new Bitmap(stream);
        Assert.Equal(ImageFormat.Jpeg.Guid, decoded.RawFormat.Guid);
        Assert.Equal((1600, 1200), (decoded.Width, decoded.Height));
    }

    [Fact]
    public void ASmallPhoto_IsNotEnlarged()
    {
        using var small = new Bitmap(300, 200);

        using var stream = new MemoryStream(PhotoImage.ToJpeg(small));
        using var decoded = new Bitmap(stream);

        Assert.Equal((300, 200), (decoded.Width, decoded.Height));
    }
}
