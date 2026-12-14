using System.Buffers.Binary;
using System.Drawing.Imaging;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms;

/// <summary>The application icon, built from <see cref="BrandMark"/> (the file <c>app.ico</c> of the executable is made from the same drawing).</summary>
public static class AppIcon
{
    /// <summary>Every size Windows asks for: title bar and taskbar (16–48 at 100–200%), Explorer (64, 256).</summary>
    public static IReadOnlyList<int> Sizes { get; } = [16, 24, 32, 48, 64, 256];

    /// <summary>A new copy of the icon with all its sizes; the caller disposes it.</summary>
    public static Icon Load()
    {
        using var stream = new MemoryStream(Build());
        return new Icon(stream);
    }

    /// <summary>The bytes of an ICO file with one PNG image per size of <see cref="Sizes"/>.</summary>
    public static byte[] Build()
    {
        List<byte[]> images = [];
        foreach (int size in Sizes)
        {
            using Bitmap bitmap = BrandMark.Render(size, BrandStyle.Light);
            using var png = new MemoryStream();
            bitmap.Save(png, ImageFormat.Png);
            images.Add(png.ToArray());
        }

        int offset = 6 + (16 * images.Count);
        using var result = new MemoryStream();
        Span<byte> header = stackalloc byte[6];
        BinaryPrimitives.WriteUInt16LittleEndian(header[2..], 1);
        BinaryPrimitives.WriteUInt16LittleEndian(header[4..], (ushort)images.Count);
        result.Write(header);
        Span<byte> entry = stackalloc byte[16];
        for (int i = 0; i < images.Count; i++)
        {
            entry.Clear();
            entry[0] = (byte)(Sizes[i] == 256 ? 0 : Sizes[i]);
            entry[1] = entry[0];
            BinaryPrimitives.WriteUInt16LittleEndian(entry[4..], 1);
            BinaryPrimitives.WriteUInt16LittleEndian(entry[6..], 32);
            BinaryPrimitives.WriteUInt32LittleEndian(entry[8..], (uint)images[i].Length);
            BinaryPrimitives.WriteUInt32LittleEndian(entry[12..], (uint)offset);
            result.Write(entry);
            offset += images[i].Length;
        }

        foreach (byte[] image in images)
        {
            result.Write(image);
        }

        return result.ToArray();
    }
}
