using System.Drawing.Imaging;

namespace BlokLab.WinForms.Tests.Snapshots;

/// <summary>
/// Compares a rendering of a window with its approved picture in <c>tests/BlokLab.WinForms.Tests/Approved/</c> (UX-042).
/// A pixel counts as different when a colour channel differs by more than <see cref="ChannelTolerance"/>; the picture matches when at most
/// <see cref="PixelTolerance"/> of the pixels differ, so a slightly different anti-aliasing does not fail the test.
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

        int different = 0;
        for (int y = 0; y < a.Height; y++)
        {
            for (int x = 0; x < a.Width; x++)
            {
                Color p = a.GetPixel(x, y);
                Color q = b.GetPixel(x, y);
                if (Math.Abs(p.R - q.R) > ChannelTolerance || Math.Abs(p.G - q.G) > ChannelTolerance || Math.Abs(p.B - q.B) > ChannelTolerance)
                {
                    different++;
                }
            }
        }

        return different / (double)(a.Width * a.Height);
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
