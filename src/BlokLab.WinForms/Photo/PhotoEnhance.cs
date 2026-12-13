using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace BlokLab.WinForms.Photo;

/// <summary>Getting a photo of a task ready for reading: even out the lighting, stretch the contrast and level a tilted page.</summary>
public static class PhotoEnhance
{
    private const int BackgroundCell = 24;
    private const double PaperLevel = 240;

    /// <summary>
    /// A copy of the same size with the uneven lighting removed (each pixel is divided by the local paper brightness) and the contrast
    /// stretched so that the darkest 1% become black and the paper white. A flat grey picture stays grey and keeps its size.
    /// </summary>
    public static Bitmap Improve(Bitmap source)
    {
        ArgumentNullException.ThrowIfNull(source);
        int width = source.Width;
        int height = source.Height;
        byte[] pixels = Read(source);
        double[] paper = Background(pixels, width, height);

        // Pass 1: divide by the local paper brightness (never darken pages that are already even).
        double[] gray = new double[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int i = ((y * width) + x) * 4;
                double scale = PaperLevel / Math.Max(16, paper[(y * width) + x]);
                for (int c = 0; c < 3; c++)
                {
                    pixels[i + c] = (byte)Math.Min(255, pixels[i + c] * scale);
                }

                gray[(y * width) + x] = (0.114 * pixels[i]) + (0.587 * pixels[i + 1]) + (0.299 * pixels[i + 2]);
            }
        }

        // Pass 2: stretch the levels between the 1st and 99th percentile of the brightness.
        int[] histogram = new int[256];
        foreach (double value in gray)
        {
            histogram[(int)value]++;
        }

        int low = Percentile(histogram, gray.Length, 0.01);
        int high = Math.Max(low + 1, Percentile(histogram, gray.Length, 0.99));
        double stretch = high - low >= 8 ? 255d / (high - low) : 1;
        for (int i = 0; i < pixels.Length; i += 4)
        {
            for (int c = 0; c < 3; c++)
            {
                pixels[i + c] = (byte)Math.Clamp((pixels[i + c] - (high - low >= 8 ? low : 0)) * stretch, 0, 255);
            }
        }

        return Write(pixels, width, height);
    }

    /// <summary>The angle in degrees (clockwise, -10..10) by which the picture has to be turned to make the lines of text horizontal; 0 when no tilt is found.</summary>
    public static double DetectTilt(Bitmap source)
    {
        ArgumentNullException.ThrowIfNull(source);
        double scale = Math.Min(1d, 500d / Math.Max(source.Width, source.Height));
        int width = Math.Max(1, (int)(source.Width * scale));
        int height = Math.Max(1, (int)(source.Height * scale));
        using var small = new Bitmap(width, height);
        using (Graphics g = Graphics.FromImage(small))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            g.DrawImage(source, 0, 0, width, height);
        }

        byte[] pixels = Read(small);
        double[] gray = new double[width * height];
        for (int i = 0; i < gray.Length; i++)
        {
            gray[i] = (0.114 * pixels[i * 4]) + (0.587 * pixels[(i * 4) + 1]) + (0.299 * pixels[(i * 4) + 2]);
        }

        double threshold = (gray.Min() + gray.Max()) / 2;
        List<(int X, int Y)> dark = [];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (gray[(y * width) + x] < threshold)
                {
                    dark.Add((x, y));
                }
            }
        }

        if (dark.Count < 20)
        {
            return 0;
        }

        double Score(double degrees)
        {
            double radians = degrees * Math.PI / 180;
            double sin = Math.Sin(radians);
            double cos = Math.Cos(radians);
            int size = (2 * (width + height)) + 2;
            int[] bins = new int[size];
            foreach ((int x, int y) in dark)
            {
                bins[(int)((x * sin) + (y * cos) + width)]++;
            }

            double sum = 0;
            foreach (int count in bins)
            {
                sum += (double)count * count;
            }

            return sum;
        }

        double best = 0;
        double bestScore = Score(0);
        for (double angle = -10; angle <= 10; angle += 0.5)
        {
            double score = Score(angle);
            if (score > bestScore * 1.0001)
            {
                bestScore = score;
                best = angle;
            }
        }

        for (double angle = best - 0.4; angle <= best + 0.4; angle += 0.1)
        {
            double score = Score(angle);
            if (score > bestScore)
            {
                bestScore = score;
                best = angle;
            }
        }

        return Math.Abs(best) < 0.3 ? 0 : Math.Round(best, 1);
    }

    /// <summary>A copy turned by <see cref="DetectTilt"/> degrees on a white canvas big enough for the whole picture; an unchanged copy when it is not tilted.</summary>
    public static Bitmap Straighten(Bitmap source)
    {
        ArgumentNullException.ThrowIfNull(source);
        double angle = DetectTilt(source);
        return angle == 0 ? new Bitmap(source) : Rotate(source, angle);
    }

    /// <summary>A copy turned clockwise by <paramref name="degrees"/> on a white canvas that holds the whole picture.</summary>
    public static Bitmap Rotate(Bitmap source, double degrees)
    {
        ArgumentNullException.ThrowIfNull(source);
        double radians = degrees * Math.PI / 180;
        double cos = Math.Abs(Math.Cos(radians));
        double sin = Math.Abs(Math.Sin(radians));
        int width = (int)Math.Ceiling((source.Width * cos) + (source.Height * sin));
        int height = (int)Math.Ceiling((source.Width * sin) + (source.Height * cos));
        var result = new Bitmap(width, height);
        using Graphics g = Graphics.FromImage(result);
        g.Clear(Color.White);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.TranslateTransform(width / 2f, height / 2f);
        g.RotateTransform((float)degrees);
        g.TranslateTransform(-source.Width / 2f, -source.Height / 2f);
        g.DrawImage(source, 0, 0, source.Width, source.Height);
        return result;
    }

    // The brightness of the paper at every pixel: for every cell of 24 px the mean of its brighter half (the paper, not the ink),
    // stretched back to the full size smoothly.
    private static double[] Background(byte[] pixels, int width, int height)
    {
        int cellsX = Math.Max(1, width / BackgroundCell);
        int cellsY = Math.Max(1, height / BackgroundCell);
        double[] level = new double[cellsX * cellsY];
        List<double> values = [];
        for (int cy = 0; cy < cellsY; cy++)
        {
            for (int cx = 0; cx < cellsX; cx++)
            {
                values.Clear();
                int x1 = cx == cellsX - 1 ? width : (cx + 1) * (width / cellsX);
                int y1 = cy == cellsY - 1 ? height : (cy + 1) * (height / cellsY);
                for (int y = cy * (height / cellsY); y < y1; y++)
                {
                    for (int x = cx * (width / cellsX); x < x1; x++)
                    {
                        int i = ((y * width) + x) * 4;
                        values.Add((0.114 * pixels[i]) + (0.587 * pixels[i + 1]) + (0.299 * pixels[i + 2]));
                    }
                }

                values.Sort();
                level[(cy * cellsX) + cx] = values.Skip(values.Count / 2).DefaultIfEmpty(0).Average();
            }
        }
        double[] lifted = level;

        double[] paper = new double[width * height];
        for (int y = 0; y < height; y++)
        {
            double fy = Math.Clamp(((y + 0.5) / BackgroundCell) - 0.5, 0, cellsY - 1);
            int y0 = (int)fy;
            int y1 = Math.Min(cellsY - 1, y0 + 1);
            double ty = fy - y0;
            for (int x = 0; x < width; x++)
            {
                double fx = Math.Clamp(((x + 0.5) / BackgroundCell) - 0.5, 0, cellsX - 1);
                int x0 = (int)fx;
                int x1 = Math.Min(cellsX - 1, x0 + 1);
                double tx = fx - x0;
                double top = (lifted[(y0 * cellsX) + x0] * (1 - tx)) + (lifted[(y0 * cellsX) + x1] * tx);
                double bottom = (lifted[(y1 * cellsX) + x0] * (1 - tx)) + (lifted[(y1 * cellsX) + x1] * tx);
                paper[(y * width) + x] = (top * (1 - ty)) + (bottom * ty);
            }
        }

        return paper;
    }

    private static int Percentile(int[] histogram, int total, double fraction)
    {
        int target = (int)(total * fraction);
        int sum = 0;
        for (int level = 0; level < histogram.Length; level++)
        {
            sum += histogram[level];
            if (sum > target)
            {
                return level;
            }
        }

        return 255;
    }

    // BGRA bytes without the row padding.
    private static byte[] Read(Bitmap bitmap)
    {
        BitmapData data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            byte[] pixels = new byte[bitmap.Width * bitmap.Height * 4];
            for (int y = 0; y < bitmap.Height; y++)
            {
                System.Runtime.InteropServices.Marshal.Copy(data.Scan0 + (y * data.Stride), pixels, y * bitmap.Width * 4, bitmap.Width * 4);
            }

            return pixels;
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
    }

    private static Bitmap Write(byte[] pixels, int width, int height)
    {
        var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        BitmapData data = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        try
        {
            for (int y = 0; y < height; y++)
            {
                System.Runtime.InteropServices.Marshal.Copy(pixels, y * width * 4, data.Scan0 + (y * data.Stride), width * 4);
            }
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        return bitmap;
    }
}
