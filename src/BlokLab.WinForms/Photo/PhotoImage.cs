using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace BlokLab.WinForms.Photo;

/// <summary>Reading a photo of a task and getting it ready to send: a picture of at most 1600 px on the long side, saved as JPEG.</summary>
public static class PhotoImage
{
    /// <summary>The longest side of the picture that is sent, in pixels.</summary>
    public const int MaxSide = 1600;

    private const long MaxFileBytes = 30L * 1024 * 1024;

    /// <summary>Reads a JPG or PNG file; on failure the picture is null and <paramref name="error"/> is a Polish message.</summary>
    public static Bitmap? Load(string path, out string? error)
    {
        error = null;
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists)
            {
                error = Ui.PhotoErrorMissing;
                return null;
            }

            if (info.Length > MaxFileBytes)
            {
                error = Ui.PhotoErrorTooBig;
                return null;
            }

            byte[] bytes = File.ReadAllBytes(path);
            using var stream = new MemoryStream(bytes);
            using var original = new Bitmap(stream);
            if (original.RawFormat.Guid != ImageFormat.Jpeg.Guid && original.RawFormat.Guid != ImageFormat.Png.Guid)
            {
                error = Ui.PhotoErrorFormat;
                return null;
            }

            return new Bitmap(original);
        }
        catch (Exception e) when (e is ArgumentException or OutOfMemoryException or IOException or UnauthorizedAccessException)
        {
            error = Ui.PhotoErrorUnreadable;
            return null;
        }
    }

    /// <summary>A copy of the part of the picture inside <paramref name="area"/> (cut to the picture); the whole picture when the area is null or empty.</summary>
    public static Bitmap Crop(Bitmap source, Rectangle? area)
    {
        ArgumentNullException.ThrowIfNull(source);
        Rectangle part = area is { } rect ? Rectangle.Intersect(rect, new Rectangle(0, 0, source.Width, source.Height)) : Rectangle.Empty;
        return part.Width < 1 || part.Height < 1 ? new Bitmap(source) : source.Clone(part, source.PixelFormat);
    }

    /// <summary>A copy turned by 90 degrees (clockwise or counter-clockwise).</summary>
    public static Bitmap Rotate(Bitmap source, bool clockwise)
    {
        ArgumentNullException.ThrowIfNull(source);
        var copy = new Bitmap(source);
        copy.RotateFlip(clockwise ? RotateFlipType.Rotate90FlipNone : RotateFlipType.Rotate270FlipNone);
        return copy;
    }

    /// <summary>The picture scaled to at most <see cref="MaxSide"/> pixels on its long side (never enlarged) and saved as JPEG.</summary>
    public static byte[] ToJpeg(Bitmap source, int quality = 85)
    {
        ArgumentNullException.ThrowIfNull(source);
        double scale = Math.Min(1d, (double)MaxSide / Math.Max(source.Width, source.Height));
        int width = Math.Max(1, (int)Math.Round(source.Width * scale));
        int height = Math.Max(1, (int)Math.Round(source.Height * scale));
        using var scaled = new Bitmap(width, height);
        using (Graphics g = Graphics.FromImage(scaled))
        {
            g.Clear(Color.White);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(source, 0, 0, width, height);
        }

        ImageCodecInfo codec = ImageCodecInfo.GetImageEncoders().First(encoder => encoder.FormatID == ImageFormat.Jpeg.Guid);
        using var parameters = new EncoderParameters(1);
        parameters.Param[0] = new EncoderParameter(Encoder.Quality, (long)Math.Clamp(quality, 1, 100));
        using var output = new MemoryStream();
        scaled.Save(output, codec, parameters);
        return output.ToArray();
    }
}
