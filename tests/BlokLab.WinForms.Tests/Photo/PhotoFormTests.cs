using System.Drawing.Imaging;
using BlokLab.Engine.Photo;
using BlokLab.WinForms.Photo;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Photo;

/// <summary>The „Wczytaj ze zdjęcia” window and its hand-over to the main window, with a fake recognizer (no network).</summary>
public sealed class PhotoFormTests : IDisposable
{
    private const string Script = "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n# niepewne: S1: nie widać znaku, przyjęto minus\n";

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "bloklab-form-" + Guid.NewGuid().ToString("N"));

    public PhotoFormTests() => Directory.CreateDirectory(_directory);

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private sealed class Fake(Func<RecognitionRequest, string> answer) : IDiagramRecognizer
    {
        public List<RecognitionRequest> Requests { get; } = [];

        public string? Key { get; set; }

        public Task<string> RecognizeAsync(RecognitionRequest request, CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested();
            Requests.Add(request);
            return Task.FromResult(answer(request));
        }
    }

    private string Photo()
    {
        string path = Path.Combine(_directory, "zadanie.png");
        using var bitmap = new Bitmap(2400, 1800);
        bitmap.Save(path, ImageFormat.Png);
        return path;
    }

    private static PhotoForm Make(Fake fake, PhotoSettingsStore? store = null) => new(Theme.Light, store, key =>
    {
        fake.Key = key;
        return fake;
    });

    [Fact]
    public async Task WithoutAPhoto_TheConsentOrTheKey_NothingIsSent_AndTheReasonIsPolish()
    {
        var fake = new Fake(_ => Script);
        using PhotoForm window = Make(fake);

        Assert.Null(await window.RecognizeAsync());
        Assert.Equal(Ui.PhotoNeedImage, window.Status);

        Assert.Null(window.LoadImage(Photo()));
        Assert.Null(await window.RecognizeAsync());
        Assert.Equal(Ui.PhotoNeedConsent, window.Status);

        window.ConsentGiven = true;
        Assert.Null(await window.RecognizeAsync());
        Assert.Equal(Ui.PhotoNeedKey, window.Status);
        Assert.Empty(fake.Requests);
    }

    [Fact]
    public async Task ARecognisedPhoto_GivesTheDiagram_TheUncertainList_AndTheEvent()
    {
        var fake = new Fake(_ => Script);
        using PhotoForm window = Make(fake);
        RecognizedDiagram? raised = null;
        window.DiagramRecognized += (_, diagram) => raised = diagram;
        window.LoadImage(Photo());
        window.ConsentGiven = true;
        window.ApiKey = "sk-test";

        RecognizedDiagram? result = await window.RecognizeAsync();

        Assert.NotNull(result);
        Assert.Same(result, raised);
        Assert.Equal("sk-test", fake.Key);
        RecognitionRequest request = Assert.Single(fake.Requests);
        Assert.Equal("image/jpeg", request.MediaType);
        using var sent = new Bitmap(new MemoryStream(request.Image));
        Assert.Equal((1600, 1200), (sent.Width, sent.Height));
        Assert.Equal(Ui.PhotoStatusDone, window.Status);
        Assert.Contains("przyjęto minus", Assert.Single(window.UncertainTexts), StringComparison.Ordinal);
        Assert.True(window.OpenButton.Enabled);
    }

    [Fact]
    public async Task ABrokenFirstAnswer_IsCorrectedOnce_AndSaysSo()
    {
        var fake = new Fake(request => request.PreviousScript is null ? "U -> ???" : Script);
        using PhotoForm window = Make(fake);
        window.LoadImage(Photo());
        window.ConsentGiven = true;
        window.ApiKey = "k";

        await window.RecognizeAsync();

        Assert.Equal(2, fake.Requests.Count);
        Assert.Equal(Ui.PhotoStatusDoneCorrected, window.Status);
    }

    [Fact]
    public async Task AFailure_ShowsThePolishMessage_AndNoResult()
    {
        var fake = new Fake(_ => throw new RecognitionException("Usługa odrzuciła klucz."));
        using PhotoForm window = Make(fake);
        window.LoadImage(Photo());
        window.ConsentGiven = true;
        window.ApiKey = "zly";

        Assert.Null(await window.RecognizeAsync());

        Assert.Equal("Usługa odrzuciła klucz.", window.Status);
        Assert.Null(window.Result);
        Assert.False(window.OpenButton.Enabled);
        Assert.True(window.RecognizeButton.Enabled);
    }

    [Fact]
    public async Task TheConsentAndTheKey_AreRemembered_OnlyAfterARecognition()
    {
        var store = new PhotoSettingsStore(Path.Combine(_directory, "foto.json"));
        using (PhotoForm first = Make(new Fake(_ => Script), store))
        {
            first.LoadImage(Photo());
            first.ConsentGiven = true;
            first.ApiKey = "zapamietany";
            await first.RecognizeAsync();
        }

        using PhotoForm second = Make(new Fake(_ => Script), store);

        Assert.True(second.ConsentGiven);
        Assert.Equal("zapamietany", second.ApiKey);
    }

    [Fact]
    public void Rotating_TurnsThePhoto_AndABadFileKeepsTheOldOne()
    {
        using PhotoForm window = Make(new Fake(_ => Script));
        window.LoadImage(Photo());

        window.Rotate(clockwise: true);
        string? error = window.LoadImage(Path.Combine(_directory, "brak.png"));

        Assert.NotNull(error);
        Assert.Equal((1800, 2400), (window.Image!.Width, window.Image.Height));
    }

    [Fact]
    public async Task ChoosingAnUncertainPlace_ReportsItsElement()
    {
        var fake = new Fake(_ => Script);
        using PhotoForm window = Make(fake);
        string? chosen = "nic";
        window.UncertainSelected += (_, name) => chosen = name;
        window.LoadImage(Photo());
        window.ConsentGiven = true;
        window.ApiKey = "k";
        await window.RecognizeAsync();

        window.SelectUncertain(0);

        Assert.Equal("S1", chosen);
    }

    [Fact]
    public async Task TheMainWindow_OpensARecognisedDiagram_AsAnEditableOne_WithTheBanner()
    {
        using var form = new MainForm(() => false);
        RecognizedDiagram recognized = await PhotoRecognition.RecognizeAsync(new Fake(_ => Script), [1], "image/jpeg", TestContext.Current.CancellationToken);

        bool opened = form.OpenRecognized(recognized);

        Assert.True(opened);
        Assert.Equal(Ui.PhotoUncertainBanner, form.LastNotice);
        Assert.Null(form.CurrentPath);
        Assert.NotNull(form.Editor.Diagram.FindByName("G1"));
        Assert.NotNull(form.Editor.Diagram.FindByName("H1"));
        Assert.NotEmpty(form.Editor.Diagram.Wires);
    }

    [Fact]
    public void TheFileMenu_HasTheLoadFromPhotoItem()
    {
        using var form = new MainForm(() => false);

        Assert.Contains(form.MainMenuStrip!.Items.OfType<ToolStripMenuItem>().SelectMany(item => item.DropDownItems.OfType<ToolStripMenuItem>()), item => item.Text == Ui.MenuPhoto);
    }
}
