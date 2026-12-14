using System.Buffers.Binary;

namespace BlokLab.WinForms.Tests;

public class AppIconTests
{
    // Every size Windows asks for: title bar and taskbar (16–48 at 100–200%), Explorer (64, 256).
    private static readonly int[] ExpectedSizes = [16, 24, 32, 48, 64, 256];

    [Fact]
    public void IcoFile_HasAllSizes()
    {
        Assert.Equal(ExpectedSizes, ReadEntries().Select(e => e.Size));
    }

    [Theory]
    [InlineData(16)]
    [InlineData(32)]
    [InlineData(48)]
    [InlineData(64)]
    public void Icon_SizeIsSelectable(int size)
    {
        using Icon all = AppIcon.Load();
        using var icon = new Icon(all, size, size);

        Assert.Equal(new Size(size, size), icon.Size);
    }

    [Fact]
    public void LargestImage_IsTheBrandMark()
    {
        IcoEntry largest = ReadEntries().Single(e => e.Size == 256);
        using var stream = new MemoryStream(largest.Data);
        using var image = new Bitmap(stream);

        // BrandMark (design space 32×32, here ×8): blue rounded square, two white blocks joined by a white arrow, transparent corners.
        Assert.Equal(new Size(256, 256), image.Size);
        Assert.Equal(MainFormTests.LogoAccent.ToArgb(), image.GetPixel(128, 24).ToArgb());
        Assert.Equal(Color.White.ToArgb(), image.GetPixel(64, 128).ToArgb());
        Assert.Equal(Color.White.ToArgb(), image.GetPixel(192, 128).ToArgb());
        Assert.Equal(MainFormTests.LogoAccent.ToArgb(), image.GetPixel(128, 200).ToArgb());
        Assert.Equal(0, image.GetPixel(0, 0).A);
    }

    [Fact]
    public void Executable_HasTheIcon()
    {
        string exe = Path.ChangeExtension(typeof(AppIcon).Assembly.Location, ".exe");

        using Icon? icon = Icon.ExtractAssociatedIcon(exe);

        Assert.NotNull(icon);
        using Bitmap image = icon.ToBitmap();
        Assert.Equal(MainFormTests.LogoAccent.ToArgb(), image.GetPixel(image.Width / 2, image.Height / 8).ToArgb());
    }

    private sealed record IcoEntry(int Size, byte[] Data);

    // ICO format: 6-byte header (reserved, type 1, count), then 16-byte entries (width, height, ..., length, offset).
    private static List<IcoEntry> ReadEntries()
    {
        using Stream stream = typeof(AppIcon).Assembly.GetManifestResourceStream(AppIconResource)!;
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        ReadOnlySpan<byte> bytes = copy.ToArray();

        Assert.Equal(1, BinaryPrimitives.ReadUInt16LittleEndian(bytes[2..]));
        int count = BinaryPrimitives.ReadUInt16LittleEndian(bytes[4..]);
        var entries = new List<IcoEntry>();
        for (int i = 0; i < count; i++)
        {
            ReadOnlySpan<byte> entry = bytes.Slice(6 + (16 * i), 16);
            int width = entry[0] == 0 ? 256 : entry[0];
            int height = entry[1] == 0 ? 256 : entry[1];
            Assert.Equal(width, height);
            int length = (int)BinaryPrimitives.ReadUInt32LittleEndian(entry[8..]);
            int offset = (int)BinaryPrimitives.ReadUInt32LittleEndian(entry[12..]);
            entries.Add(new IcoEntry(width, bytes.Slice(offset, length).ToArray()));
        }

        return entries;
    }

    private const string AppIconResource = "BlokLab.WinForms.app.ico";
}
