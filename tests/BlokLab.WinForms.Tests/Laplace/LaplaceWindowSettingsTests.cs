using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Settings;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>The splitter of the window „Transformata Laplace’a” moves within limits, and the window remembers it.</summary>
public sealed class LaplaceWindowSettingsTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "bloklab-laplace-" + Guid.NewGuid().ToString("N"));

    private LaplaceWindowSettingsStore Store() => new(Path.Combine(_folder, "laplace.json"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void TheSettings_AreSavedAndReadBack()
    {
        LaplaceWindowSettingsStore store = Store();
        var settings = new LaplaceWindowSettings(10, 20, 1100, 700, false, 550);

        Assert.Null(store.Load());
        Assert.True(store.Save(settings));
        Assert.Equal(settings, store.Load());
    }

    [Fact]
    public void ADamagedFile_MeansDefaults()
    {
        LaplaceWindowSettingsStore store = Store();
        Directory.CreateDirectory(_folder);
        File.WriteAllText(store.Path, "{ to nie jest json");

        Assert.Null(store.Load());
    }

    [Fact]
    public void BothParts_StayAtLeastTheMinimumWide()
    {
        using LaplaceForm form = new(Theme.Light) { Size = new Size(1200, 700) };
        form.Show();
        int minimum = form.LogicalToDeviceUnits(LaplaceForm.MinimumPartWidth);

        form.SetLeftShare(0);
        Assert.Equal(minimum, form.LeftWidth);

        form.SetLeftShare(1000);
        Assert.Equal(minimum, form.RightWidth);

        form.SetLeftShare(500);
        Assert.InRange(form.LeftShare, 495, 505);
    }

    [Fact]
    public void TheWindow_RemembersItsShare_AndSize_BetweenOpenings()
    {
        LaplaceWindowSettingsStore store = Store();
        using (LaplaceForm first = new(Theme.Light, store) { StartPosition = FormStartPosition.Manual, Bounds = new Rectangle(40, 40, 1150, 720) })
        {
            first.Show();
            first.SetLeftShare(600);
            first.Close();
        }

        LaplaceWindowSettings saved = Assert.IsType<LaplaceWindowSettings>(store.Load());
        Assert.InRange(saved.LeftShare, 595, 605);
        Assert.Equal(1150, saved.Width);

        using LaplaceForm second = new(Theme.Light, store);
        second.Show();

        Assert.Equal(new Size(1150, 720), second.Size);
        Assert.InRange(second.LeftShare, 595, 605);
    }
}
