using System.Drawing.Imaging;
using System.Reflection;
using BlokLab.WinForms.Photo;

namespace BlokLab.WinForms.Tests.Photo;

/// <summary>The three ways to start with a photo: the toolbar button, a dropped file and a picture pasted with Ctrl+V.</summary>
public sealed class PhotoEntryTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "bloklab-entry-" + Guid.NewGuid().ToString("N"));

    public PhotoEntryTests() => Directory.CreateDirectory(_directory);

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private string File_(string name, ImageFormat format)
    {
        string path = Path.Combine(_directory, name);
        using var bitmap = new Bitmap(200, 100);
        bitmap.Save(path, format);
        return path;
    }

    private static PhotoForm OpenWindow(MainForm form) => form.ShowPhotoWindow(null, null);

    [Fact]
    public void ThePhotoButton_IsOnTheToolbar_AndOpensTheWindow()
    {
        using var form = new MainForm(() => false);

        ToolStripButton button = Assert.Single(form.Controls.OfType<ToolStrip>().SelectMany(strip => strip.Items.OfType<ToolStripButton>()), item => item.Text == Ui.PhotoButton);
        button.PerformClick();

        PhotoForm window = (PhotoForm)typeof(MainForm).GetField("_photoWindow", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(form)!;
        Assert.NotNull(window);
        window.Close();
    }

    [Theory]
    [InlineData("a.png")]
    [InlineData("a.jpg")]
    public void ADroppedFile_IsLoadedIntoThePhotoWindow(string name)
    {
        using var form = new MainForm(() => false);
        string path = File_(name, name.EndsWith("png", StringComparison.Ordinal) ? ImageFormat.Png : ImageFormat.Jpeg);

        form.DropPhoto(path);

        PhotoForm window = OpenWindow(form);
        Assert.NotNull(window.Image);
        Assert.Equal(Ui.PhotoStatusLoaded, window.Status);
        window.Close();
    }

    [Fact]
    public void AWrongDroppedFile_GivesAPolishMessage()
    {
        using var form = new MainForm(() => false);
        string path = Path.Combine(_directory, "notatka.png");
        File.WriteAllText(path, "to nie jest obraz");

        form.DropPhoto(path);

        PhotoForm window = OpenWindow(form);
        Assert.Null(window.Image);
        Assert.Equal(Ui.PhotoErrorUnreadable, window.Status);
        window.Close();
    }

    [Fact]
    public void DroppingNothing_SaysWhatToDrop()
    {
        using var form = new MainForm(() => false);

        form.DropPhoto(null);

        Assert.Contains(Ui.PhotoDropNothing, form.LastNotice, StringComparison.Ordinal);
    }

    [Fact]
    public void FirstFile_TakesTheFirstDroppedFile_OrNull()
    {
        var withFiles = new DataObject(DataFormats.FileDrop, new[] { "a.png", "b.png" });

        Assert.Equal("a.png", PhotoDrop.FirstFile(withFiles));
        Assert.Null(PhotoDrop.FirstFile(new DataObject(DataFormats.Text, "x")));
        Assert.Null(PhotoDrop.FirstFile(null));
    }

    [Fact]
    public void APictureOnTheClipboard_OpensThePhotoWindowWithIt()
    {
        using var form = new MainForm(() => false);
        form.Canvas.ReadText = () => null;
        form.Canvas.ReadImage = () => new Bitmap(120, 80);

        form.Canvas.PressKey(Keys.Control | Keys.V);

        PhotoForm window = OpenWindow(form);
        Assert.Equal((120, 80), (window.Image!.Width, window.Image.Height));
        Assert.Equal(Ui.PhotoStatusLoaded, window.Status);
        window.Close();
    }

    [Fact]
    public void TextOnTheClipboard_StillPastesElements_NotAPhoto()
    {
        using var form = new MainForm(() => false);
        bool asked = false;
        form.Canvas.ReadText = () => "nonsens";
        form.Canvas.ReadImage = () => { asked = true; return new Bitmap(1, 1); };

        form.Canvas.PressKey(Keys.Control | Keys.V);

        Assert.False(asked);
    }
}
