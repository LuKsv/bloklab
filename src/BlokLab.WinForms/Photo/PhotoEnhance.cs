// Biblioteki grafiki: jakość rysowania, dane pikseli.
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// Przestrzeń nazw okna zdjęcia.
namespace BlokLab.WinForms.Photo;

/// <summary>Getting a photo of a task ready for reading: even out the lighting, stretch the contrast and level a tilted page.</summary>
// Poprawianie zdjęcia kartki (klasa statyczna).
public static class PhotoEnhance
{
    // Stałe: rozmiar komórki tła i docelowa jasność papieru.
    private const int BackgroundCell = 24;
    private const double PaperLevel = 240;

    /// <summary>
    /// A copy of the same size with the uneven lighting removed (each pixel is divided by the local paper brightness) and the contrast
    /// stretched so that the darkest 1% become black and the paper white. A flat grey picture stays grey and keeps its size.
    /// </summary>
    // Poprawia zdjęcie: wyrównuje oświetlenie i kontrast.
    public static Bitmap Improve(Bitmap source)
    {
        // Zdjęcie nie może być null.
        ArgumentNullException.ThrowIfNull(source);
        // Szerokość.
        int width = source.Width;
        // Wysokość.
        int height = source.Height;
        // Piksele.
        byte[] pixels = Read(source);
        // Jasność papieru.
        double[] paper = Background(pixels, width, height);

        // Pass 1: divide by the local paper brightness (never darken pages that are already even).
        double[] gray = new double[width * height];
        // Dla każdego wiersza…
        for (int y = 0; y < height; y++)
        {
            // …dla każdej kolumny…
            for (int x = 0; x < width; x++)
            {
                // …indeks…
                int i = ((y * width) + x) * 4;
                // …skala…
                double scale = PaperLevel / Math.Max(16, paper[(y * width) + x]);
                // …dla każdego koloru…
                for (int c = 0; c < 3; c++)
                {
                    // …rozjaśniamy…
                    pixels[i + c] = (byte)Math.Min(255, pixels[i + c] * scale);
                }

                // …jasność.
                gray[(y * width) + x] = (0.114 * pixels[i]) + (0.587 * pixels[i + 1]) + (0.299 * pixels[i + 2]);
            }
        }

        // Pass 2: stretch the levels between the 1st and 99th percentile of the brightness.
        int[] histogram = new int[256];
        // Dla każdego piksela…
        foreach (double value in gray)
        {
            // …zliczamy.
            histogram[(int)value]++;
        }

        // Dół.
        int low = Percentile(histogram, gray.Length, 0.01);
        // Góra.
        int high = Math.Max(low + 1, Percentile(histogram, gray.Length, 0.99));
        // Rozciągnięcie.
        double stretch = high - low >= 8 ? 255d / (high - low) : 1;
        // Dla każdego piksela…
        for (int i = 0; i < pixels.Length; i += 4)
        {
            // …dla każdego koloru…
            for (int c = 0; c < 3; c++)
            {
                // …rozciągamy.
                pixels[i + c] = (byte)Math.Clamp((pixels[i + c] - (high - low >= 8 ? low : 0)) * stretch, 0, 255);
            }
        }

        // Obraz.
        return Write(pixels, width, height);
    }

    /// <summary>The angle in degrees (clockwise, -10..10) by which the picture has to be turned to make the lines of text horizontal; 0 when no tilt is found.</summary>
    // Wykrywa pochylenie kartki (w stopniach).
    public static double DetectTilt(Bitmap source)
    {
        // Zdjęcie nie może być null.
        ArgumentNullException.ThrowIfNull(source);
        // Skala.
        double scale = Math.Min(1d, 500d / Math.Max(source.Width, source.Height));
        // Szerokość.
        int width = Math.Max(1, (int)(source.Width * scale));
        // Wysokość.
        int height = Math.Max(1, (int)(source.Height * scale));
        // Zmniejszony obraz.
        using var small = new Bitmap(width, height);
        // Rysujemy…
        using (Graphics g = Graphics.FromImage(small))
        {
            // …jakość…
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            // …zdjęcie.
            g.DrawImage(source, 0, 0, width, height);
        }

        // Piksele.
        byte[] pixels = Read(small);
        // Jasność.
        double[] gray = new double[width * height];
        // Dla każdego piksela…
        for (int i = 0; i < gray.Length; i++)
        {
            // …jasność.
            gray[i] = (0.114 * pixels[i * 4]) + (0.587 * pixels[(i * 4) + 1]) + (0.299 * pixels[(i * 4) + 2]);
        }

        // Próg.
        double threshold = (gray.Min() + gray.Max()) / 2;
        // Ciemne punkty.
        List<(int X, int Y)> dark = [];
        // Dla każdego wiersza…
        for (int y = 0; y < height; y++)
        {
            // …dla każdej kolumny…
            for (int x = 0; x < width; x++)
            {
                // …ciemny…
                if (gray[(y * width) + x] < threshold)
                {
                    // …dodajemy.
                    dark.Add((x, y));
                }
            }
        }

        // Mało punktów…
        if (dark.Count < 20)
        {
            // …bez pochylenia.
            return 0;
        }

        // Ocena kąta: suma kwadratów rzutów (ostre wiersze tekstu).
        double Score(double degrees)
        {
            // Radiany.
            double radians = degrees * Math.PI / 180;
            // Sinus.
            double sin = Math.Sin(radians);
            // Cosinus.
            double cos = Math.Cos(radians);
            // Liczba przedziałów.
            int size = (2 * (width + height)) + 2;
            // Przedziały.
            int[] bins = new int[size];
            // Dla każdego punktu…
            foreach ((int x, int y) in dark)
            {
                // …zliczamy rzut.
                bins[(int)((x * sin) + (y * cos) + width)]++;
            }

            // Suma.
            double sum = 0;
            // Dla każdego przedziału…
            foreach (int count in bins)
            {
                // …kwadrat.
                sum += (double)count * count;
            }

            // Ocena.
            return sum;
        }

        // Najlepszy kąt.
        double best = 0;
        // Ocena zera.
        double bestScore = Score(0);
        // Zgrubnie co 0,5°…
        for (double angle = -10; angle <= 10; angle += 0.5)
        {
            // …ocena…
            double score = Score(angle);
            // …wyraźnie lepsza…
            if (score > bestScore * 1.0001)
            {
                // …zapamiętujemy…
                bestScore = score;
                // …kąt.
                best = angle;
            }
        }

        // Dokładnie co 0,1°…
        for (double angle = best - 0.4; angle <= best + 0.4; angle += 0.1)
        {
            // …ocena…
            double score = Score(angle);
            // …lepsza…
            if (score > bestScore)
            {
                // …zapamiętujemy…
                bestScore = score;
                // …kąt.
                best = angle;
            }
        }

        // Mały kąt: zero.
        return Math.Abs(best) < 0.3 ? 0 : Math.Round(best, 1);
    }

    /// <summary>A copy turned by <see cref="DetectTilt"/> degrees on a white canvas big enough for the whole picture; an unchanged copy when it is not tilted.</summary>
    // Prostuje zdjęcie.
    public static Bitmap Straighten(Bitmap source)
    {
        // Zdjęcie nie może być null.
        ArgumentNullException.ThrowIfNull(source);
        // Kąt.
        double angle = DetectTilt(source);
        // Bez pochylenia: kopia.
        return angle == 0 ? new Bitmap(source) : Rotate(source, angle);
    }

    /// <summary>A copy turned clockwise by <paramref name="degrees"/> on a white canvas that holds the whole picture.</summary>
    // Obraca zdjęcie o kąt.
    public static Bitmap Rotate(Bitmap source, double degrees)
    {
        // Zdjęcie nie może być null.
        ArgumentNullException.ThrowIfNull(source);
        // Radiany.
        double radians = degrees * Math.PI / 180;
        // Cosinus.
        double cos = Math.Abs(Math.Cos(radians));
        // Sinus.
        double sin = Math.Abs(Math.Sin(radians));
        // Szerokość.
        int width = (int)Math.Ceiling((source.Width * cos) + (source.Height * sin));
        // Wysokość.
        int height = (int)Math.Ceiling((source.Width * sin) + (source.Height * cos));
        // Wynik.
        var result = new Bitmap(width, height);
        // Grafika.
        using Graphics g = Graphics.FromImage(result);
        // Białe tło.
        g.Clear(Color.White);
        // Jakość.
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        // Do środka.
        g.TranslateTransform(width / 2f, height / 2f);
        // Obrót.
        g.RotateTransform((float)degrees);
        // Z powrotem.
        g.TranslateTransform(-source.Width / 2f, -source.Height / 2f);
        // Zdjęcie.
        g.DrawImage(source, 0, 0, source.Width, source.Height);
        // Wynik.
        return result;
    }

    // The brightness of the paper at every pixel: for every cell of 24 px the mean of its brighter half (the paper, not the ink),
    // stretched back to the full size smoothly.
    private static double[] Background(byte[] pixels, int width, int height)
    {
        // Komórki w poziomie.
        int cellsX = Math.Max(1, width / BackgroundCell);
        // Komórki w pionie.
        int cellsY = Math.Max(1, height / BackgroundCell);
        // Jasność komórek.
        double[] level = new double[cellsX * cellsY];
        // Jasności pikseli.
        List<double> values = [];
        // Dla każdego wiersza komórek…
        for (int cy = 0; cy < cellsY; cy++)
        {
            // …dla każdej komórki…
            for (int cx = 0; cx < cellsX; cx++)
            {
                // …czyścimy…
                values.Clear();
                // …prawa granica…
                int x1 = cx == cellsX - 1 ? width : (cx + 1) * (width / cellsX);
                // …dolna granica…
                int y1 = cy == cellsY - 1 ? height : (cy + 1) * (height / cellsY);
                // …dla każdego wiersza…
                for (int y = cy * (height / cellsY); y < y1; y++)
                {
                    // …dla każdej kolumny…
                    for (int x = cx * (width / cellsX); x < x1; x++)
                    {
                        // …indeks…
                        int i = ((y * width) + x) * 4;
                        // …jasność.
                        values.Add((0.114 * pixels[i]) + (0.587 * pixels[i + 1]) + (0.299 * pixels[i + 2]));
                    }
                }

                // Sortujemy.
                values.Sort();
                // Średnia jaśniejszej połowy.
                level[(cy * cellsX) + cx] = values.Skip(values.Count / 2).DefaultIfEmpty(0).Average();
            }
        }
        // Jasności komórek.
        double[] lifted = level;

        // Jasność papieru.
        double[] paper = new double[width * height];
        // Dla każdego wiersza…
        for (int y = 0; y < height; y++)
        {
            // …położenie w komórkach…
            double fy = Math.Clamp(((y + 0.5) / BackgroundCell) - 0.5, 0, cellsY - 1);
            // …górna…
            int y0 = (int)fy;
            // …dolna…
            int y1 = Math.Min(cellsY - 1, y0 + 1);
            // …udział…
            double ty = fy - y0;
            // …dla każdej kolumny…
            for (int x = 0; x < width; x++)
            {
                // …położenie…
                double fx = Math.Clamp(((x + 0.5) / BackgroundCell) - 0.5, 0, cellsX - 1);
                // …lewa…
                int x0 = (int)fx;
                // …prawa…
                int x1 = Math.Min(cellsX - 1, x0 + 1);
                // …udział…
                double tx = fx - x0;
                // …góra…
                double top = (lifted[(y0 * cellsX) + x0] * (1 - tx)) + (lifted[(y0 * cellsX) + x1] * tx);
                // …dół…
                double bottom = (lifted[(y1 * cellsX) + x0] * (1 - tx)) + (lifted[(y1 * cellsX) + x1] * tx);
                // …płynnie.
                paper[(y * width) + x] = (top * (1 - ty)) + (bottom * ty);
            }
        }

        // Wynik.
        return paper;
    }

    // Wartość dla ułamka pikseli.
    private static int Percentile(int[] histogram, int total, double fraction)
    {
        // Cel.
        int target = (int)(total * fraction);
        // Suma.
        int sum = 0;
        // Dla każdego poziomu…
        for (int level = 0; level < histogram.Length; level++)
        {
            // …dodajemy…
            sum += histogram[level];
            // …przekroczono…
            if (sum > target)
            {
                // …poziom.
                return level;
            }
        }

        // Najjaśniejszy.
        return 255;
    }

    // BGRA bytes without the row padding.
    private static byte[] Read(Bitmap bitmap)
    {
        // Blokujemy piksele.
        BitmapData data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        // Próbujemy…
        try
        {
            // …tablica…
            byte[] pixels = new byte[bitmap.Width * bitmap.Height * 4];
            // …dla każdego wiersza…
            for (int y = 0; y < bitmap.Height; y++)
            {
                // …kopiujemy…
                System.Runtime.InteropServices.Marshal.Copy(data.Scan0 + (y * data.Stride), pixels, y * bitmap.Width * 4, bitmap.Width * 4);
            }

            // …wynik.
            return pixels;
        }
        // Zawsze…
        finally
        {
            // …odblokowujemy.
            bitmap.UnlockBits(data);
        }
    }

    // Tworzy obraz z pikseli.
    private static Bitmap Write(byte[] pixels, int width, int height)
    {
        // Obraz.
        var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        // Blokujemy piksele.
        BitmapData data = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        // Próbujemy…
        try
        {
            // …dla każdego wiersza…
            for (int y = 0; y < height; y++)
            {
                // …kopiujemy.
                System.Runtime.InteropServices.Marshal.Copy(pixels, y * width * 4, data.Scan0 + (y * data.Stride), width * 4);
            }
        }
        // Zawsze…
        finally
        {
            // …odblokowujemy.
            bitmap.UnlockBits(data);
        }

        // Obraz.
        return bitmap;
    }
}
