// Biblioteka do zapisu liczb w porządku bajtów (format pliku ikony).
using System.Buffers.Binary;
using System.Drawing.Imaging;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw aplikacji Windows Forms.
namespace BlokLab.WinForms;

/// <summary>The application icon, built from <see cref="BrandMark"/> (the file <c>app.ico</c> of the executable is made from the same drawing).</summary>
// Ikona programu rysowana w kodzie (plik .ico z obrazków PNG w kilku rozmiarach).
public static class AppIcon
{
    /// <summary>Every size Windows asks for: title bar and taskbar (16–48 at 100–200%), Explorer (64, 256).</summary>
    // Rozmiary obrazków w ikonie.
    public static IReadOnlyList<int> Sizes { get; } = [16, 24, 32, 48, 64, 256];

    /// <summary>A new copy of the icon with all its sizes; the caller disposes it.</summary>
    // Ikona dla okien.
    public static Icon Load()
    {
        // Strumień z bajtami ikony (using zwolni go na końcu).
        using var stream = new MemoryStream(Build());
        // Ikona ze strumienia.
        return new Icon(stream);
    }

    /// <summary>The bytes of an ICO file with one PNG image per size of <see cref="Sizes"/>.</summary>
    // Bajty pliku .ico.
    public static byte[] Build()
    {
        // Obrazki PNG.
        List<byte[]> images = [];
        // Dla każdego rozmiaru…
        foreach (int size in Sizes)
        {
            // …rysujemy znak programu…
            using Bitmap bitmap = BrandMark.Render(size, BrandStyle.Light);
            // …strumień na PNG…
            using var png = new MemoryStream();
            // …zapisujemy jako PNG…
            bitmap.Save(png, ImageFormat.Png);
            // …dodajemy bajty.
            images.Add(png.ToArray());
        }

        // Położenie pierwszego obrazka: za nagłówkiem (6 bajtów) i wpisami (po 16).
        int offset = 6 + (16 * images.Count);
        // Strumień wyniku.
        using var result = new MemoryStream();
        // Nagłówek pliku .ico.
        Span<byte> header = stackalloc byte[6];
        // Typ: ikona.
        BinaryPrimitives.WriteUInt16LittleEndian(header[2..], 1);
        // Liczba obrazków.
        BinaryPrimitives.WriteUInt16LittleEndian(header[4..], (ushort)images.Count);
        // Zapisujemy nagłówek.
        result.Write(header);
        // Wpis katalogu jednego obrazka.
        Span<byte> entry = stackalloc byte[16];
        // Dla każdego obrazka…
        for (int i = 0; i < images.Count; i++)
        {
            // …czyścimy wpis…
            entry.Clear();
            // …szerokość (256 zapisuje się jako 0)…
            entry[0] = (byte)(Sizes[i] == 256 ? 0 : Sizes[i]);
            // …wysokość taka sama…
            entry[1] = entry[0];
            // …liczba płaszczyzn…
            BinaryPrimitives.WriteUInt16LittleEndian(entry[4..], 1);
            // …bity na piksel…
            BinaryPrimitives.WriteUInt16LittleEndian(entry[6..], 32);
            // …długość danych…
            BinaryPrimitives.WriteUInt32LittleEndian(entry[8..], (uint)images[i].Length);
            // …położenie danych…
            BinaryPrimitives.WriteUInt32LittleEndian(entry[12..], (uint)offset);
            // …zapisujemy wpis…
            result.Write(entry);
            // …następny obrazek dalej.
            offset += images[i].Length;
        }

        // Dla każdego obrazka…
        foreach (byte[] image in images)
        {
            // …dopisujemy jego bajty.
            result.Write(image);
        }

        // Gotowe bajty.
        return result.ToArray();
    }
}
