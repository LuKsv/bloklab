using BlokLab.WinForms.Accounts;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Start;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Snapshots;

/// <summary>How the new windows look (UX-042): a picture of each against its approved one.</summary>
public class WindowSnapshotTests
{
    public static TheoryData<bool> Themes => [false, true];

    private static string Suffix(bool dark) => dark ? "dark" : "light";

    [Theory]
    [MemberData(nameof(Themes))]
    public void Splash_LooksAsApproved(bool dark)
    {
        ThemePalette palette = dark ? Theme.Dark : Theme.Light;
        using var form = new SplashForm(palette, () => false);
        // The version changes with the program; the picture must not.
        foreach (Label label in form.Controls.OfType<Label>().Where(label => label.Text.Contains("wersja", StringComparison.OrdinalIgnoreCase)))
        {
            label.Text = "wersja 0.0";
        }

        using Bitmap picture = SnapshotAssert.Render(form, new Size(480, 300));
        SnapshotAssert.Matches($"splash-{Suffix(dark)}", picture);
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void Login_LooksAsApproved(bool dark)
    {
        ThemePalette palette = dark ? Theme.Dark : Theme.Light;
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        using var form = new LoginForm(new AccountStore(path), palette);
        using Bitmap picture = SnapshotAssert.Render(form, new Size(480, 520));
        SnapshotAssert.Matches($"login-{Suffix(dark)}", picture);
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void SectionChoice_LooksAsApproved(bool dark)
    {
        ThemePalette palette = dark ? Theme.Dark : Theme.Light;
        using var form = new StartForm(palette, SectionRegistry.Default(static () => new Form()), "Ola", []);
        using Bitmap picture = SnapshotAssert.Render(form, new Size(900, 700));
        SnapshotAssert.Matches($"sections-{Suffix(dark)}", picture);
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void EmptyState_LooksAsApproved(bool dark)
    {
        ThemePalette palette = dark ? Theme.Dark : Theme.Light;
        using var form = new Form { BackColor = palette.Bg };
        var panel = new EmptyStatePanel();
        form.Controls.Add(panel);
        Theme.Apply(form, palette);
        panel.Location = new Point(40, 40);
        using Bitmap picture = SnapshotAssert.Render(form, new Size(600, 300));
        SnapshotAssert.Matches($"empty-state-{Suffix(dark)}", picture);
    }

    [Fact]
    public void ADifferentPicture_IsNotAccepted()
    {
        using var a = new Bitmap(20, 20);
        using var b = new Bitmap(20, 20);
        using (Graphics g = Graphics.FromImage(b))
        {
            g.Clear(Color.White);
        }

        Assert.True(SnapshotAssert.Difference(a, b) > SnapshotAssert.PixelTolerance);
        Assert.Equal(0, SnapshotAssert.Difference(a, a));
        Assert.Equal(1, SnapshotAssert.Difference(a, new Bitmap(10, 10)));
    }
}
