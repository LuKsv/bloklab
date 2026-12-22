using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Theming;

public class ThemeLookTests
{
    public static TheoryData<bool> Themes => new() { false, true };

    private static (ThemePalette Palette, ThemeLook Look) Of(bool dark) => dark ? (Theme.Dark, ThemeLook.Dark) : (Theme.Light, ThemeLook.Light);

    [Theory]
    [MemberData(nameof(Themes))]
    public void TextOnTheBackdrop_HasContrastAtLeast4_5(bool dark)
    {
        (ThemePalette palette, ThemeLook look) = Of(dark);

        Assert.True(CssTokens.Contrast(palette.Text, look.Backdrop) >= 4.5);
        Assert.True(CssTokens.Contrast(palette.TextMuted, look.Backdrop) >= 4.5);
        Assert.True(CssTokens.Contrast(palette.Link, look.Backdrop) >= 4.5);
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void TextOnAHoveredCard_HasContrastAtLeast4_5(bool dark)
    {
        (ThemePalette palette, ThemeLook look) = Of(dark);

        Assert.True(CssTokens.Contrast(palette.Text, look.CardHover) >= 4.5);
        Assert.True(CssTokens.Contrast(palette.TextMuted, look.CardHover) >= 4.5);
    }

    [Theory]
    [MemberData(nameof(Themes))]
    public void AccentLink_HasContrastOnTheHoveredCard(bool dark)
    {
        (ThemePalette palette, ThemeLook look) = Of(dark);

        Assert.True(CssTokens.Contrast(palette.Link, look.CardHover) >= 4.5);
    }

    [Fact]
    public void For_ReturnsTheLookOfTheTheme()
    {
        Assert.Same(ThemeLook.Light, ThemeLook.For(Theme.Light));
        Assert.Same(ThemeLook.Dark, ThemeLook.For(Theme.Dark));
    }

    [Fact]
    public void Elevations_GrowWithTheLevel()
    {
        (int o1, int b1) = ThemeLook.Elevation(1);
        (int o2, int b2) = ThemeLook.Elevation(2);
        (int o3, int b3) = ThemeLook.Elevation(3);

        Assert.True(o1 < o2 && o2 < o3);
        Assert.True(b1 < b2 && b2 < b3);
        Assert.Throws<ArgumentOutOfRangeException>(() => ThemeLook.Elevation(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => ThemeLook.Elevation(4));
    }

    [Fact]
    public void RadiusAndTypeScale_AreOrdered()
    {
        Assert.True(ThemeLook.RadiusLarge > Theme.Radius);
        Assert.Equal(ThemeLook.TypeScale.Order(), ThemeLook.TypeScale);
        Assert.Equal(ThemeLook.TypeScale.Distinct().Count(), ThemeLook.TypeScale.Count);
    }

    [Fact]
    public void Shadow_IsSemiTransparent()
    {
        Assert.InRange(ThemeLook.Light.Shadow.A, 1, 254);
        Assert.InRange(ThemeLook.Dark.Shadow.A, 1, 254);
        Assert.True(ThemeLook.Dark.Shadow.A > ThemeLook.Light.Shadow.A);
    }

    [Fact]
    public void Backdrop_IsTheCalmBackgroundOfTheTheme_NotBlue()
    {
        Assert.Equal(Theme.Light.Bg.ToArgb(), ThemeLook.Light.Backdrop.ToArgb());
        Assert.Equal(Theme.Dark.Bg.ToArgb(), ThemeLook.Dark.Backdrop.ToArgb());
        foreach (Color backdrop in new[] { ThemeLook.Light.Backdrop, ThemeLook.Dark.Backdrop })
        {
            Assert.InRange(backdrop.B - backdrop.R, -12, 12);
        }
    }
}
