using System.Drawing.Imaging;

namespace BlokLab.WinForms.Tests.Snapshots;

/// <summary>
/// Compares a rendering of a window with its approved picture in <c>tests/BlokLab.WinForms.Tests/Approved/</c> (UX-042).
/// A pixel counts as different when no pixel at most one step away in the other picture has the same colour (each channel within
/// <see cref="ChannelTolerance"/>), in both directions; the picture matches when at most <see cref="PixelTolerance"/> of the pixels differ.
/// So the smoothing of the fonts (ClearType with coloured edges, grey anti-aliasing, a glyph edge a pixel further, NAP-066) does not fail the
/// test, but a changed colour or an element moved by more than a pixel does.
/// An approved picture is changed only with the consent of the user: set <c>BLOKLAB_UPDATE_SNAPSHOTS=1</c> to write new ones.
/// </summary>
internal static class SnapshotAssert
{
    public const int ChannelTolerance = 16;
    public const double PixelTolerance = 0.015;

    public static string DirectoryPath => RepositoryFiles.PathOf("tests/BlokLab.WinForms.Tests/Approved");

    public static bool UpdateRequested => Environment.GetEnvironmentVariable("BLOKLAB_UPDATE_SNAPSHOTS") == "1";

    /// <summary>The fraction of pixels of <paramref name="a"/> that differ from <paramref name="b"/> (1 when the sizes differ).</summary>
    public static double Difference(Bitmap a, Bitmap b)
    {
        if (a.Size != b.Size)
        {
            return 1;
        }

        int[] pa = Pixels(a);
        int[] pb = Pixels(b);
        int width = a.Width;
        int height = a.Height;
        int different = 0;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (!HasNeighbour(pa[(y * width) + x], pb, x, y, width, height) && !HasNeighbour(pb[(y * width) + x], pa, x, y, width, height))
                {
                    different++;
                }
            }
        }

        return different / (double)(width * height);
    }

    // Whether a pixel of the picture at most one step from (x, y) has the colour of the given one.
    private static bool HasNeighbour(int colour, int[] picture, int x, int y, int width, int height)
    {
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                int nx = x + dx;
                int ny = y + dy;
                if (nx >= 0 && ny >= 0 && nx < width && ny < height && Close(colour, picture[(ny * width) + nx]))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool Close(int p, int q) =>
        Math.Abs(((p >> 16) & 0xFF) - ((q >> 16) & 0xFF)) <= ChannelTolerance
        && Math.Abs(((p >> 8) & 0xFF) - ((q >> 8) & 0xFF)) <= ChannelTolerance
        && Math.Abs((p & 0xFF) - (q & 0xFF)) <= ChannelTolerance;

    // The colours of a picture as 0xRRGGBB, row after row.
    private static int[] Pixels(Bitmap bitmap)
    {
        using Bitmap copy = bitmap.Clone(new Rectangle(Point.Empty, bitmap.Size), PixelFormat.Format32bppArgb);
        BitmapData data = copy.LockBits(new Rectangle(Point.Empty, copy.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            int[] pixels = new int[copy.Width * copy.Height];
            for (int y = 0; y < copy.Height; y++)
            {
                System.Runtime.InteropServices.Marshal.Copy(data.Scan0 + (y * data.Stride), pixels, y * copy.Width, copy.Width);
            }

            return pixels;
        }
        finally
        {
            copy.UnlockBits(data);
        }
    }

    /// <summary>Fails unless <paramref name="actual"/> matches the approved picture called <paramref name="name"/>.</summary>
    public static void Matches(string name, Bitmap actual)
    {
        string approved = Path.Combine(DirectoryPath, name + ".png");
        string received = Path.Combine(DirectoryPath, name + ".received.png");
        if (UpdateRequested)
        {
            Directory.CreateDirectory(DirectoryPath);
            actual.Save(approved, ImageFormat.Png);
            File.Delete(received);
            return;
        }

        Assert.True(File.Exists(approved), $"No approved picture '{name}.png'. Run the tests once with BLOKLAB_UPDATE_SNAPSHOTS=1, look at the pictures and commit them.");
        using var expected = new Bitmap(approved);
        double difference = Difference(actual, expected);
        if (difference > PixelTolerance)
        {
            actual.Save(received, ImageFormat.Png);
        }
        else
        {
            File.Delete(received);
        }

        Assert.True(difference <= PixelTolerance, $"'{name}' differs from the approved picture in {difference:P1} of the pixels (limit {PixelTolerance:P1}); the new rendering is in {received}.");
    }

    /// <summary>Renders the client area of a window (without the frame, which the system draws) into a bitmap.</summary>
    public static Bitmap Render(Form form, Size clientSize)
    {
        form.FormBorderStyle = FormBorderStyle.None;
        form.StartPosition = FormStartPosition.Manual;
        form.ClientSize = clientSize;
        form.ShowInTaskbar = false;
        form.Location = new Point(-32000, -32000);
        form.Show();
        Application.DoEvents();
        form.PerformLayout();
        var bitmap = new Bitmap(clientSize.Width, clientSize.Height);
        form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, clientSize));
        return bitmap;
    }
}
