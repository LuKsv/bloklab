using System.Drawing.Imaging;
using BlokLab.WinForms.Photo;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Photo;

/// <summary>„Zdjęcie” before a photo: a hint in the picture area, buttons that cannot work are off, a dropped file is loaded.</summary>
public sealed class PhotoEmptyStateTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "bloklab-empty-" + Guid.NewGuid().ToString("N"));

    public PhotoEmptyStateTests() => Directory.CreateDirectory(_directory);

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private string Photo()
    {
        string path = Path.Combine(_directory, "zadanie.png");
        using var bitmap = new Bitmap(400, 300);
        bitmap.Save(path, ImageFormat.Png);
        return path;
    }

    [Fact]
    public void WithoutAPhoto_TheAreaShowsTheHint_AndTheButtonsAreOff()
    {
        using var window = new PhotoForm(Theme.Light, null, null);

        Assert.Equal(Ui.PhotoEmpty, window.PictureArea.EmptyText);
        Assert.False(window.RecognizeButton.Enabled);
        Assert.False(window.OpenButton.Enabled);
        Assert.False(window.ConfirmButton.Enabled);
    }

    [Fact]
    public void RecognizeButton_IsOnOnlyWithThePhoto_TheConsent_AndTheKey()
    {
        using var window = new PhotoForm(Theme.Light, null, null);

        Assert.Null(window.LoadImage(Photo()));
        Assert.False(window.RecognizeButton.Enabled);
        window.ConsentGiven = true;
        Assert.False(window.RecognizeButton.Enabled);
        window.ApiKey = "sk-test";
        Assert.True(window.RecognizeButton.Enabled);
        window.ConsentGiven = false;
        Assert.False(window.RecognizeButton.Enabled);
    }

    [Fact]
    public void ADroppedFile_IsLoaded()
    {
        using var window = new PhotoForm(Theme.Light, null, null);
        var data = new DataObject(DataFormats.FileDrop, new[] { Photo() });

        Assert.True(window.Drop(data));

        Assert.NotNull(window.Image);
        Assert.Equal(DropSupport.Available, window.PictureArea.AllowDrop);
        Assert.False(window.Drop(new DataObject(DataFormats.Text, "zadanie")));
    }

    [Fact]
    public void TheButtonsOfARow_HaveTheSameHeight()
    {
        using var window = new PhotoForm(Theme.Light, null, null);
        window.PerformLayout();

        int[] heights = [.. new[] { window.RecognizeButton, window.StopButton, window.OpenButton, window.ConfirmButton }.Select(button => button.Height)];

        Assert.All(heights, height => Assert.Equal(heights[0], height));
    }
}
