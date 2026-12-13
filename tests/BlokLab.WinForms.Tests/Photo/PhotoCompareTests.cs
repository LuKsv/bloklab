using BlokLab.Engine.Photo;
using BlokLab.WinForms.Photo;

namespace BlokLab.WinForms.Tests.Photo;

/// <summary>Comparing the photo with the recognised diagram: beside it, or half transparent under it.</summary>
public sealed class PhotoCompareTests
{
    private const string Script = "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n";

    private sealed class Fake : IDiagramRecognizer
    {
        public Task<string> RecognizeAsync(RecognitionRequest request, CancellationToken cancellation) => Task.FromResult(Script);
    }

    private static Bitmap Photo()
    {
        var bitmap = new Bitmap(300, 200);
        using Graphics g = Graphics.FromImage(bitmap);
        g.Clear(Color.Blue);
        return bitmap;
    }

    private static async Task<MainForm> Recognised()
    {
        var form = new MainForm(() => false);
        form.OpenRecognized(await PhotoRecognition.RecognizeAsync(new Fake(), [1], "image/jpeg", TestContext.Current.CancellationToken));
        return form;
    }

    [Fact]
    public async Task WithoutAPhoto_TheModeStaysOff_AndSaysWhy()
    {
        using MainForm form = await Recognised();

        form.CompareMode = PhotoCompareMode.Overlay;

        Assert.Equal(PhotoCompareMode.Off, form.CompareMode);
        Assert.Equal(Ui.PhotoCompareNone, form.LastNotice);
    }

    [Fact]
    public async Task ANewPhoto_StartsBesideTheDiagram_AndTheModesSwitch()
    {
        using MainForm form = await Recognised();

        form.SetReference(Photo());
        Assert.Equal(PhotoCompareMode.SideBySide, form.CompareMode);
        Assert.Equal(0F, form.Canvas.BackdropOpacity);

        form.CompareMode = PhotoCompareMode.Overlay;
        Assert.Equal(PhotoCompareMode.Overlay, form.CompareMode);
        Assert.Equal(0.4F, form.Canvas.BackdropOpacity, 0.001F);

        form.CompareMode = PhotoCompareMode.Off;
        Assert.Equal(0F, form.Canvas.BackdropOpacity);
    }

    [Fact]
    public async Task TheOpacity_FollowsTheSlider_AndIsKeptInRange()
    {
        using MainForm form = await Recognised();
        form.SetReference(Photo());
        form.CompareMode = PhotoCompareMode.Overlay;

        form.CompareOpacity = 0.75;
        Assert.Equal(0.75F, form.Canvas.BackdropOpacity, 0.001F);

        form.CompareOpacity = 5;
        Assert.Equal(1F, form.Canvas.BackdropOpacity, 0.001F);
        form.CompareOpacity = -1;
        Assert.Equal(0F, form.Canvas.BackdropOpacity, 0.001F);
    }

    [Fact]
    public async Task TheOverlay_ShowsThePhotoUnderTheDiagram()
    {
        using MainForm form = await Recognised();
        form.Canvas.Size = new Size(900, 500);
        form.Canvas.FitToView();
        form.SetReference(Photo());

        static int Blue(DiagramCanvasProbe probe) => probe.CountBlue();

        form.CompareMode = PhotoCompareMode.Off;
        int without = new DiagramCanvasProbe(form.Canvas).CountBlue();
        form.CompareMode = PhotoCompareMode.Overlay;
        form.CompareOpacity = 0.6;
        int with = Blue(new DiagramCanvasProbe(form.Canvas));

        Assert.True(with > without + 1000, $"{with} vs {without}");
    }

    private sealed class DiagramCanvasProbe(BlokLab.WinForms.Canvas.DiagramCanvas canvas)
    {
        public int CountBlue()
        {
            using var bitmap = new Bitmap(900, 500);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                canvas.Render(g);
            }

            int count = 0;
            for (int y = 0; y < bitmap.Height; y += 2)
            {
                for (int x = 0; x < bitmap.Width; x += 2)
                {
                    Color c = bitmap.GetPixel(x, y);
                    if (c.B > c.R + 40 && c.B > c.G + 40)
                    {
                        count++;
                    }
                }
            }

            return count;
        }
    }

    [Fact]
    public async Task TheViewMenu_HasTheThreeChoices_AndCheckTheCurrentOne()
    {
        using MainForm form = await Recognised();
        form.SetReference(Photo());

        ToolStripMenuItem menu = form.MainMenuStrip!.Items.OfType<ToolStripMenuItem>().SelectMany(item => item.DropDownItems.OfType<ToolStripMenuItem>()).Single(item => item.Text == Ui.MenuPhotoCompare);

        Assert.Equal([Ui.PhotoCompareOff, Ui.PhotoCompareOverlay, Ui.PhotoCompareSide], menu.DropDownItems.Cast<ToolStripMenuItem>().Select(item => item.Text));
        Assert.Equal([Ui.PhotoCompareSide], menu.DropDownItems.Cast<ToolStripMenuItem>().Where(item => item.Checked).Select(item => item.Text));
    }

    [Fact]
    public async Task TheRecognitionWindow_HandsThePhotoToTheMainWindow()
    {
        using MainForm form = new(() => false);
        PhotoForm window = form.ShowPhotoWindow(null, _ => new Fake());
        window.LoadBitmap(new Bitmap(40, 30));
        window.ConsentGiven = true;
        window.ApiKey = "k";

        await window.RecognizeAsync();

        Assert.NotNull(form.Reference);
        Assert.Equal((40, 30), (form.Reference!.Width, form.Reference.Height));
        Assert.Equal(PhotoCompareMode.SideBySide, form.CompareMode);
        window.Close();
    }
}
