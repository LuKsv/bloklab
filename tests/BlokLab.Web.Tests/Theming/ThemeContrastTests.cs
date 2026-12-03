namespace BlokLab.Web.Tests.Theming;

public class ThemeContrastTests
{
    // Text on its backgrounds: WCAG AA for normal text, 4.5:1.
    public static TheoryData<string, string> TextPairs => new()
    {
        { "text", "bg" },
        { "text", "surface" },
        { "text-muted", "bg" },
        { "text-muted", "surface" },
        { "link", "bg" },
        { "link", "surface" },
        { "accent-text", "accent" },
        { "error-text", "error-bg" },
    };

    // Lines and outlines on the canvas and the focus ring: WCAG AA for graphics, 3:1.
    public static TheoryData<string, string> GraphicPairs => new()
    {
        { "focus", "bg" },
        { "focus", "surface" },
        { "accent", "surface" },
        { "hl-new", "surface" },
        { "hl-replaced", "surface" },
        { "hl-affected", "surface" },
        { "hl-path", "surface" },
    };

    [Theory]
    [MemberData(nameof(TextPairs))]
    public void Text_HasContrastAtLeast4_5_InBothThemes(string foreground, string background) =>
        AssertContrast(foreground, background, 4.5);

    [Theory]
    [MemberData(nameof(GraphicPairs))]
    public void Graphics_HaveContrastAtLeast3_InBothThemes(string foreground, string background) =>
        AssertContrast(foreground, background, 3.0);

    [Fact]
    public void Tokens_AllColorsDefinedForBothThemes()
    {
        string[] expected =
        [
            "bg", "surface", "text", "text-muted", "border", "accent", "accent-text", "link", "focus", "error-bg", "error-text",
            "hl-new", "hl-replaced", "hl-affected", "hl-path",
        ];
        Assert.Equal(expected.Order(StringComparer.Ordinal), ThemeTokens.Colors.Keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Highlights_DifferFromEachOther()
    {
        string[] highlights = ["hl-new", "hl-replaced", "hl-affected", "hl-path"];
        Assert.Equal(4, highlights.Select(h => ThemeTokens.Colors[h].Light).Distinct().Count());
        Assert.Equal(4, highlights.Select(h => ThemeTokens.Colors[h].Dark).Distinct().Count());
    }

    private static void AssertContrast(string foreground, string background, double minimum)
    {
        (string fgLight, string fgDark) = ThemeTokens.Colors[foreground];
        (string bgLight, string bgDark) = ThemeTokens.Colors[background];
        double light = ThemeTokens.Contrast(fgLight, bgLight);
        double dark = ThemeTokens.Contrast(fgDark, bgDark);
        Assert.True(light >= minimum, $"Light theme: {foreground} {fgLight} on {background} {bgLight} has {light:F2}:1, needs {minimum}:1.");
        Assert.True(dark >= minimum, $"Dark theme: {foreground} {fgDark} on {background} {bgDark} has {dark:F2}:1, needs {minimum}:1.");
    }
}
