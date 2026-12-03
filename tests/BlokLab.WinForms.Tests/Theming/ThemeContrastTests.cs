using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Theming;

/// <summary>Contrast of the Windows Forms palettes (the same pairs and limits as on the website, docs/UX.md §9.1).</summary>
public class ThemeContrastTests
{
    // Text on its backgrounds: WCAG AA for normal text, 4.5:1.
    public static TheoryData<string, string> TextPairs => new()
    {
        { nameof(ThemePalette.Text), nameof(ThemePalette.Bg) },
        { nameof(ThemePalette.Text), nameof(ThemePalette.Surface) },
        { nameof(ThemePalette.TextMuted), nameof(ThemePalette.Bg) },
        { nameof(ThemePalette.TextMuted), nameof(ThemePalette.Surface) },
        { nameof(ThemePalette.Link), nameof(ThemePalette.Bg) },
        { nameof(ThemePalette.Link), nameof(ThemePalette.Surface) },
        { nameof(ThemePalette.AccentText), nameof(ThemePalette.Accent) },
        { nameof(ThemePalette.ErrorText), nameof(ThemePalette.ErrorBg) },
    };

    // Lines, outlines and highlights: WCAG AA for graphics, 3:1.
    public static TheoryData<string, string> GraphicPairs => new()
    {
        { nameof(ThemePalette.Focus), nameof(ThemePalette.Bg) },
        { nameof(ThemePalette.Focus), nameof(ThemePalette.Surface) },
        { nameof(ThemePalette.Accent), nameof(ThemePalette.Surface) },
        { nameof(ThemePalette.HlNew), nameof(ThemePalette.Surface) },
        { nameof(ThemePalette.HlReplaced), nameof(ThemePalette.Surface) },
        { nameof(ThemePalette.HlAffected), nameof(ThemePalette.Surface) },
        { nameof(ThemePalette.HlPath), nameof(ThemePalette.Surface) },
    };

    [Theory]
    [MemberData(nameof(TextPairs))]
    public void Text_HasContrastAtLeast4_5_InBothThemes(string foreground, string background) =>
        AssertContrast(foreground, background, 4.5);

    [Theory]
    [MemberData(nameof(GraphicPairs))]
    public void Graphics_HaveContrastAtLeast3_InBothThemes(string foreground, string background) =>
        AssertContrast(foreground, background, 3.0);

    private static void AssertContrast(string foreground, string background, double minimum)
    {
        foreach (ThemePalette palette in new[] { Theme.Light, Theme.Dark })
        {
            Color fg = Get(palette, foreground);
            Color bg = Get(palette, background);
            double ratio = CssTokens.Contrast(fg, bg);
            string theme = palette.IsDark ? "Dark" : "Light";
            Assert.True(ratio >= minimum, $"{theme} theme: {foreground} on {background} has {ratio:F2}:1, needs {minimum}:1.");
        }
    }

    private static Color Get(ThemePalette palette, string name) => (Color)typeof(ThemePalette).GetProperty(name)!.GetValue(palette)!;
}
