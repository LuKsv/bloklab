using BlokLab.Engine.Photo;
using BlokLab.WinForms.Photo;

namespace BlokLab.WinForms.Tests.Photo;

/// <summary>The „niepewne” places of a recognised diagram: marks on the canvas, the list, confirming and the banner.</summary>
public sealed class UncertainMarksTests
{
    private const string Two = "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n# niepewne: S1: nie widać znaku, przyjęto minus\n# niepewne: H1: nieczytelna wartość\n";
    private const string None = "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n";

    private sealed class Fake(string script) : IDiagramRecognizer
    {
        public Task<string> RecognizeAsync(RecognitionRequest request, CancellationToken cancellation) => Task.FromResult(script);
    }

    private static async Task<RecognizedDiagram> Recognize(string script) =>
        await PhotoRecognition.RecognizeAsync(new Fake(script), [1], "image/jpeg", TestContext.Current.CancellationToken);

    [Fact]
    public async Task TheMarks_AreTheElementsFromTheRecognition()
    {
        using var form = new MainForm(() => false);

        form.OpenRecognized(await Recognize(Two));

        Assert.Equal(["H1", "S1"], form.UncertainNames);
        Assert.Equal(2, form.Canvas.UncertainIds.Count);
        Assert.Equal(Ui.PhotoUncertainBanner, form.LastNotice);
    }

    [Fact]
    public async Task ConfirmingElements_RemovesTheMarks_AndTheLastOneChangesTheBanner()
    {
        using var form = new MainForm(() => false);
        form.OpenRecognized(await Recognize(Two));

        Assert.True(form.ConfirmUncertain("S1"));
        Assert.Equal(["H1"], form.UncertainNames);
        Assert.Equal(Ui.PhotoUncertainBanner, form.LastNotice);

        Assert.True(form.ConfirmUncertain("H1"));
        Assert.Empty(form.Canvas.UncertainIds);
        Assert.Equal(Ui.PhotoAllConfirmed, form.LastNotice);
        Assert.False(form.ConfirmUncertain("H1"));
    }

    [Fact]
    public async Task ARecognitionWithoutDoubts_HasNoMarksAndTheOrdinaryBanner()
    {
        using var form = new MainForm(() => false);

        form.OpenRecognized(await Recognize(None));

        Assert.Empty(form.UncertainNames);
        Assert.Equal(Ui.PhotoBanner, form.LastNotice);
    }

    [Fact]
    public async Task ADeletedElement_LosesItsMark()
    {
        using var form = new MainForm(() => false);
        form.OpenRecognized(await Recognize(Two));
        string id = form.Editor.Diagram.FindByName("H1")!.Id;

        form.Editor.SelectElement(id);
        form.Editor.DeleteSelection();

        Assert.Equal(["S1"], form.UncertainNames);
    }

    [Fact]
    public async Task TheMarksAreDrawn_InOrange()
    {
        using var form = new MainForm(() => false);
        form.OpenRecognized(await Recognize(Two));
        form.Canvas.Size = new Size(900, 500);
        using var plain = new Bitmap(900, 500);
        using var marked = new Bitmap(900, 500);

        using (Graphics g = Graphics.FromImage(marked))
        {
            form.Canvas.Render(g);
        }

        form.Canvas.UncertainIds = new HashSet<string>();
        using (Graphics g = Graphics.FromImage(plain))
        {
            form.Canvas.Render(g);
        }

        static int Orange(Bitmap bitmap)
        {
            int count = 0;
            for (int y = 0; y < bitmap.Height; y++)
            {
                for (int x = 0; x < bitmap.Width; x++)
                {
                    Color c = bitmap.GetPixel(x, y);
                    if (c.R > 200 && c.G is > 90 and < 160 && c.B < 90)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        Assert.True(Orange(marked) > Orange(plain) + 50);
    }

    [Fact]
    public async Task TheWindowConfirmsAPlace_AndTheMainWindowDropsItsMark()
    {
        using var form = new MainForm(() => false);
        RecognizedDiagram recognized = await Recognize(Two);
        form.OpenRecognized(recognized);
        PhotoForm window = form.ShowPhotoWindow(null, _ => new Fake(Two));
        window.LoadBitmap(new Bitmap(50, 50));
        window.ConsentGiven = true;
        window.ApiKey = "k";
        await window.RecognizeAsync();   // fills the list (and opens the diagram again with the same marks)

        window.SelectUncertain(0);
        Assert.True(window.ConfirmSelected());

        Assert.StartsWith(Ui.PhotoConfirmedMark, window.UncertainTexts[0], StringComparison.Ordinal);
        Assert.Single(form.UncertainNames);
        Assert.False(window.ConfirmSelected());
        window.Close();
    }
}
