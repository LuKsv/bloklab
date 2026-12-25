using System.Drawing.Imaging;
using BlokLab.Engine.Photo;
using BlokLab.WinForms.Electrical;
using BlokLab.WinForms.Photo;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Electrical;

/// <summary>The photo of a circuit task in the electrical section (ELE-015), with a fake recognizer or a failing network.</summary>
public sealed class CircuitPhotoTests : IDisposable
{
    private const string Answer = "e 1 0\nL 1 2\nR 2 0\ne(t) = 5\nwyjście: uR\niL(0) = 0\npolicz: transmitancja\n# niepewne: e: nieczytelna wartość, przyjęto 5 V\n";

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "bloklab-circuit-photo-" + Guid.NewGuid().ToString("N"));

    public CircuitPhotoTests() => Directory.CreateDirectory(_directory);

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private sealed class Fake(string answer) : IDiagramRecognizer
    {
        public List<RecognitionRequest> Requests { get; } = [];

        public Task<string> RecognizeAsync(RecognitionRequest request, CancellationToken cancellation)
        {
            Requests.Add(request);
            return Task.FromResult(answer);
        }
    }

    private sealed class NoNetwork : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("no network");
    }

    private PhotoForm Open(ElectricalForm form, Func<string, IDiagramRecognizer> factory)
    {
        PhotoForm window = form.ShowPhotoWindow(new PhotoSettingsStore(Path.Combine(_directory, "foto.json")), factory);
        string path = Path.Combine(_directory, "obwod.png");
        using (var bitmap = new Bitmap(800, 600))
        {
            bitmap.Save(path, ImageFormat.Png);
        }

        window.LoadImage(path);
        window.ConsentGiven = true;
        window.ApiKey = "sk-test";
        return window;
    }

    [Fact]
    public void TheFileMenu_HasThePhotoItem()
    {
        using ElectricalForm form = new(Theme.Light);

        Assert.Equal(Ui.ElectricalPhotoMenu, form.PhotoMenuItem.Text);
        Assert.Equal(Keys.Control | Keys.Shift | Keys.O, form.PhotoMenuItem.ShortcutKeys);
    }

    [Fact]
    public async Task ARecognisedCircuit_IsLoadedOnTheCanvas_WithTheUncertainPartsMarked()
    {
        using ElectricalForm form = new(Theme.Light);
        var fake = new Fake(Answer);
        PhotoForm window = Open(form, _ => fake);

        Assert.Equal(Ui.ElectricalPhotoTitle, window.Text);
        Assert.Equal(Ui.ElectricalPhotoRecognize, window.RecognizeButton.Text);
        Assert.IsType<RecognizedCircuit>(await window.ReadAsync());

        Assert.Equal(CircuitPrompt.Text, Assert.Single(fake.Requests).Prompt);
        Assert.Contains("L 1 2\r\n", form.ScriptText, StringComparison.Ordinal);
        Assert.Equal(3, form.Canvas.Drawing?.Parts.Length);
        Assert.Equal(["e"], form.Canvas.Marked);
        Assert.Equal(string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.ElectricalPhotoUncertainFormat, "e"), form.Status);
        Assert.True(form.Solve());

        window.SelectUncertain(0);
        Assert.True(window.ConfirmSelected());
        Assert.Empty(form.Canvas.Marked);
        window.Close();
    }

    [Fact]
    public async Task ANetworkError_IsShownInPolish_AndTheCircuitStays()
    {
        using ElectricalForm form = new(Theme.Light);
        form.ScriptText = Ui.ElectricalExample2Task;
        PhotoForm window = Open(form, key => new AnthropicRecognizer(new HttpClient(new NoNetwork()), key));

        Assert.Null(await window.ReadAsync());

        Assert.Equal("Nie udało się połączyć z usługą rozpoznawania. Sprawdź połączenie z internetem i spróbuj ponownie.", window.Status);
        Assert.Equal(Ui.ElectricalExample2Task, form.ScriptText);
        Assert.Empty(form.Canvas.Marked);
        window.Close();
    }
}
