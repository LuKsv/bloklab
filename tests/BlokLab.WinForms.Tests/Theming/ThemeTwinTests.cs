using System.Reflection;
using System.Text.RegularExpressions;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Theming;

/// <summary>The Windows Forms theme is the twin of the website: the same tokens with the same values (docs/UX.md §9.1).</summary>
public partial class ThemeTwinTests
{
    // ThemePalette.TextMuted ↔ --bl-text-muted.
    private static Dictionary<string, PropertyInfo> PaletteColors() =>
        typeof(ThemePalette).GetProperties()
            .Where(p => p.PropertyType == typeof(Color))
            .ToDictionary(p => Kebab().Replace(p.Name, "-$1").ToLowerInvariant());

    public static TheoryData<string> CssColorTokens() => [.. CssTokens.Colors.Keys.Order(StringComparer.Ordinal)];

    [Fact]
    public void Palette_HasExactlyTheColorTokensOfTheWebsite()
    {
        Assert.NotEmpty(CssTokens.Colors);
        Assert.Equal(CssTokens.Colors.Keys.Order(StringComparer.Ordinal), PaletteColors().Keys.Order(StringComparer.Ordinal));
    }

    [Theory]
    [MemberData(nameof(CssColorTokens))]
    public void ColorToken_SameValueInBothThemes(string token)
    {
        PropertyInfo property = PaletteColors()[token];
        (Color light, Color dark) = CssTokens.Colors[token];

        Assert.Equal(light.ToArgb(), ((Color)property.GetValue(Theme.Light)!).ToArgb());
        Assert.Equal(dark.ToArgb(), ((Color)property.GetValue(Theme.Dark)!).ToArgb());
    }

    [Fact]
    public void Palettes_KnowWhichIsDark()
    {
        Assert.False(Theme.Light.IsDark);
        Assert.True(Theme.Dark.IsDark);
    }

    [Fact]
    public void Spacing_SameAsWebsite()
    {
        Assert.Equal(
            Enumerable.Range(1, 5).Select(i => CssTokens.Pixels($"space-{i}")),
            Enumerable.Range(1, 5).Select(i => (float)Theme.Space(i)));
        Assert.Equal(16, Theme.Space(4));
        Assert.Throws<ArgumentOutOfRangeException>(() => Theme.Space(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Theme.Space(6));
    }

    [Fact]
    public void RadiusAndWires_SameAsWebsite()
    {
        Assert.Equal(Theme.Radius, CssTokens.Pixels("radius"));
        Assert.Equal(Theme.Wire, CssTokens.Pixels("wire"));
        Assert.Equal(Theme.WireHighlight, CssTokens.Pixels("wire-highlight"));
    }

    [Fact]
    public void Fonts_AreTheOnesTheWebsiteUsesOnWindows()
    {
        Assert.Contains($"\"{Theme.UiFontFamily}\"", CssTokens.Value("font-ui"), StringComparison.Ordinal);
        Assert.Contains($"\"{Theme.MathFontFamily}\"", CssTokens.Value("font-math"), StringComparison.Ordinal);
    }

    [GeneratedRegex("(?<!^)([A-Z])")]
    private static partial Regex Kebab();
}
