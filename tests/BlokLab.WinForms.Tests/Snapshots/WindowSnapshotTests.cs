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
    public void LaplaceTask6_LooksAsApproved(bool dark)
    {
        // Task 6 of the set (LDZ-028): damped oscillations, solved in the window of the section.
        ThemePalette palette = dark ? Theme.Dark : Theme.Light;
        using var form = new BlokLab.WinForms.Laplace.LaplaceForm(palette);
        using (SnapshotAssert.Render(form, new Size(1100, 700)))
        {
        }

        form.EquationText = "y'' + 4y' + 13y = 0";
        form.ConditionBoxes[0].Text = "1";
        form.ConditionBoxes[1].Text = "0";
        Assert.True(form.Solve(), form.Problem);
        Application.DoEvents();
        form.PerformLayout();
        using var picture = new Bitmap(1100, 700);
        form.DrawToBitmap(picture, new Rectangle(0, 0, 1100, 700));
        SnapshotAssert.Matches($"laplace-task6-{Suffix(dark)}", picture);
    }

    [Fact]
    public void TransformTable_LooksAsApproved()
    {
        using var form = new BlokLab.WinForms.Laplace.TransformTableForm(Theme.Light);
        using Bitmap picture = SnapshotAssert.Render(form, new Size(900, 640));
        SnapshotAssert.Matches("laplace-table-light", picture);
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void FontSmoothing_DoesNotChangeTheVerdict(bool dark)
    {
        // The windows draw their texts with GDI (TextRenderer), which smooths them as the font quality says: the same text with
        // ClearType and with grey anti-aliasing is what the system setting changes.
        ThemePalette palette = dark ? Theme.Dark : Theme.Light;
        using Bitmap clearType = Text(palette, ClearTypeQuality, palette.Text);
        using Bitmap grey = Text(palette, AntialiasedQuality, palette.Text);
        using Bitmap otherColour = Text(palette, AntialiasedQuality, palette.Accent);

        Assert.True(SnapshotAssert.Difference(clearType, grey) <= SnapshotAssert.PixelTolerance, $"{SnapshotAssert.Difference(clearType, grey):P2}");
        Assert.True(SnapshotAssert.Difference(grey, otherColour) > SnapshotAssert.PixelTolerance, $"{SnapshotAssert.Difference(grey, otherColour):P2}");
    }

    private const byte AntialiasedQuality = 4;
    private const byte ClearTypeQuality = 5;

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private sealed class LogFont
    {
        public int Height;
        public int Width;
        public int Escapement;
        public int Orientation;
        public int Weight;
        public byte Italic;
        public byte Underline;
        public byte StrikeOut;
        public byte CharSet;
        public byte OutPrecision;
        public byte ClipPrecision;
        public byte Quality;
        public byte PitchAndFamily;
        [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.ByValTStr, SizeConst = 32)]
        public string FaceName = string.Empty;
    }

    // A few lines of interface text on the background of the theme, drawn by GDI with the given font quality.
    private static Bitmap Text(ThemePalette palette, byte quality, Color ink)
    {
        var bitmap = new Bitmap(480, 160);
        using Graphics g = Graphics.FromImage(bitmap);
        g.Clear(palette.Bg);
        using var plain = new Font(Theme.UiFontFamily, 11F);
        var log = new LogFont();
        plain.ToLogFont(log, g);
        log.Quality = quality;
        using Font font = Font.FromLogFont(log, g.GetHdc());
        g.ReleaseHdc();
        string text = "Wybierz dział, w którym chcesz pracować.\nSchematy blokowe · Laplace · Obwody\nZaloguj się albo załóż konto.";
        TextRenderer.DrawText(g, text, font, new Rectangle(12, 12, 456, 136), ink, palette.Bg, TextFormatFlags.WordBreak);
        return bitmap;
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
