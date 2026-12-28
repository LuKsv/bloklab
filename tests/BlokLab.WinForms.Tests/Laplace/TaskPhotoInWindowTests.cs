using System.Drawing.Imaging;
using BlokLab.Engine.Photo;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Photo;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>File → Zadania z obrazu… (LDZ-025) with a fake AI: six tasks fill the set, a network error is said in Polish.</summary>
public sealed class TaskPhotoInWindowTests : IDisposable
{
    private const string Answer = "1. F(s) = 2/(s^2(3s+1))\n2. Y(s) = 2/((s+2)(s-3)^2)\n3. 1/2(dz/dt + z) = e^(-t), z(0+) = 2\n4. 3x' + e^(-t) + x = 4, x(0+) = 1\n5. v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4\n6. y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0\n# niepewne: 2: nieczytelny wykładnik, przyjęto 2\n";

    private readonly string _directory = Directory.CreateTempSubdirectory("bloklab-task-photo-").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private sealed class Fake(string answer) : IDiagramRecognizer
    {
        public Task<string> RecognizeAsync(RecognitionRequest request, CancellationToken cancellation) => Task.FromResult(answer);
    }

    private sealed class NoNetwork : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("no network");
    }

    private PhotoForm Open(LaplaceForm form, Func<string, IDiagramRecognizer> factory)
    {
        PhotoForm window = form.ShowPhotoWindow(new PhotoSettingsStore(Path.Combine(_directory, "foto.json")), factory);
        string path = Path.Combine(_directory, "kartka.png");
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
        using var form = new LaplaceForm(Theme.Light);

        Assert.Equal(Ui.LaplacePhotoMenu, form.PhotoMenuItem.Text);
        Assert.Equal(Keys.Control | Keys.Shift | Keys.O, form.PhotoMenuItem.ShortcutKeys);
    }

    [Fact]
    public async Task SixTasks_FillTheSet_WithTheUncertainOneMarked()
    {
        using var form = new LaplaceForm(Theme.Light);
        PhotoForm window = Open(form, _ => new Fake(Answer));

        Assert.Equal(Ui.LaplacePhotoTitle, window.Text);
        Assert.IsType<RecognizedTasks>(await window.ReadAsync());

        Assert.Equal(6, form.SetTasks.Count);
        Assert.Equal([2], form.UncertainTasks);
        Assert.EndsWith(Ui.LaplaceSetUncertain, (string)form.SetList.Items[1], StringComparison.Ordinal);
        Assert.DoesNotContain(Ui.LaplaceSetUncertain, (string)form.SetList.Items[0], StringComparison.Ordinal);
        Assert.True(form.Document.IsModified);
        Assert.Equal(string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.LaplacePhotoUncertainFormat, "2"), form.StatusText);
        Assert.Equal(6, form.SolveAll());
        window.Close();
    }

    [Fact]
    public async Task ANetworkError_IsShownInPolish_AndTheTaskStays()
    {
        using var form = new LaplaceForm(Theme.Light);
        form.EquationText = "x' + x = 0";
        PhotoForm window = Open(form, key => new AnthropicRecognizer(new HttpClient(new NoNetwork()), key));

        Assert.Null(await window.ReadAsync());

        Assert.Equal("Nie udało się połączyć z usługą rozpoznawania. Sprawdź połączenie z internetem i spróbuj ponownie.", window.Status);
        Assert.Equal("x' + x = 0", form.EquationText);
        Assert.Empty(form.SetTasks);
        window.Close();
    }
}
