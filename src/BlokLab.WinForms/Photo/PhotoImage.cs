// Biblioteki grafiki: jakość rysowania, formaty obrazów.
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// Przestrzeń nazw okna zdjęcia.
namespace BlokLab.WinForms.Photo;

/// <summary>Reading a photo of a task and getting it ready to send: a picture of at most 1600 px on the long side, saved as JPEG.</summary>
// Operacje na zdjęciu (klasa statyczna).
public static class PhotoImage
{
    /// <summary>The longest side of the picture that is sent, in pixels.</summary>
    // Największy bok wysyłanego zdjęcia.
    public const int MaxSide = 1600;

    // Największy plik.
    private const long MaxFileBytes = 30L * 1024 * 1024;

    /// <summary>Reads a JPG or PNG file; on failure the picture is null and <paramref name="error"/> is a Polish message.</summary>
    // Wczytuje zdjęcie; przy błędzie zwraca null i komunikat.
    public static Bitmap? Load(string path, out string? error)
    {
        // Bez błędu.
        error = null;
        // Próbujemy…
        try
        {
            // …plik…
            var info = new FileInfo(path);
            // …nie ma…
            if (!info.Exists)
            {
                // …komunikat…
                error = Ui.PhotoErrorMissing;
                // …null.
                return null;
            }

            // Za duży…
            if (info.Length > MaxFileBytes)
            {
                // …komunikat…
                error = Ui.PhotoErrorTooBig;
                // …null.
                return null;
            }

            // Bajty.
            byte[] bytes = File.ReadAllBytes(path);
            // Strumień.
            using var stream = new MemoryStream(bytes);
            // Obraz.
            using var original = new Bitmap(stream);
            // Nie JPEG i nie PNG…
            if (original.RawFormat.Guid != ImageFormat.Jpeg.Guid && original.RawFormat.Guid != ImageFormat.Png.Guid)
            {
                // …komunikat…
                error = Ui.PhotoErrorFormat;
                // …null.
                return null;
            }

            // Kopia (plik zwolniony).
            return new Bitmap(original);
        }
        // Błąd odczytu…
        catch (Exception e) when (e is ArgumentException or OutOfMemoryException or IOException or UnauthorizedAccessException)
        {
            // …komunikat…
            error = Ui.PhotoErrorUnreadable;
            // …null.
            return null;
        }
    }

    /// <summary>A copy of the part of the picture inside <paramref name="area"/> (cut to the picture); the whole picture when the area is null or empty.</summary>
    // Przycina zdjęcie.
    public static Bitmap Crop(Bitmap source, Rectangle? area)
    {
        // Zdjęcie nie może być null.
        ArgumentNullException.ThrowIfNull(source);
        // Część w granicach obrazu.
        Rectangle part = area is { } rect ? Rectangle.Intersect(rect, new Rectangle(0, 0, source.Width, source.Height)) : Rectangle.Empty;
        // Pusta: kopia całości, inaczej wycinek.
        return part.Width < 1 || part.Height < 1 ? new Bitmap(source) : source.Clone(part, source.PixelFormat);
    }

    /// <summary>A copy turned by 90 degrees (clockwise or counter-clockwise).</summary>
    // Obraca zdjęcie o 90°.
    public static Bitmap Rotate(Bitmap source, bool clockwise)
    {
        // Zdjęcie nie może być null.
        ArgumentNullException.ThrowIfNull(source);
        // Kopia.
        var copy = new Bitmap(source);
        // Obrót.
        copy.RotateFlip(clockwise ? RotateFlipType.Rotate90FlipNone : RotateFlipType.Rotate270FlipNone);
        // Wynik.
        return copy;
    }

    /// <summary>The picture scaled to at most <see cref="MaxSide"/> pixels on its long side (never enlarged) and saved as JPEG.</summary>
    // Zamienia na JPEG (zmniejszony).
    public static byte[] ToJpeg(Bitmap source, int quality = 85)
    {
        // Zdjęcie nie może być null.
        ArgumentNullException.ThrowIfNull(source);
        // Skala.
        double scale = Math.Min(1d, (double)MaxSide / Math.Max(source.Width, source.Height));
        // Szerokość.
        int width = Math.Max(1, (int)Math.Round(source.Width * scale));
        // Wysokość.
        int height = Math.Max(1, (int)Math.Round(source.Height * scale));
        // Zmniejszony obraz.
        using var scaled = new Bitmap(width, height);
        // Rysujemy…
        using (Graphics g = Graphics.FromImage(scaled))
        {
            // …białe tło…
            g.Clear(Color.White);
            // …wysoka jakość…
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            // …zdjęcie.
            g.DrawImage(source, 0, 0, width, height);
        }

        // Koder JPEG.
        ImageCodecInfo codec = ImageCodecInfo.GetImageEncoders().First(encoder => encoder.FormatID == ImageFormat.Jpeg.Guid);
        // Parametry.
        using var parameters = new EncoderParameters(1);
        // Jakość.
        parameters.Param[0] = new EncoderParameter(Encoder.Quality, (long)Math.Clamp(quality, 1, 100));
        // Strumień.
        using var output = new MemoryStream();
        // Zapis.
        scaled.Save(output, codec, parameters);
        // Bajty.
        return output.ToArray();
    }
}
