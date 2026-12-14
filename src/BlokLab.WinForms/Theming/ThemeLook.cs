namespace BlokLab.WinForms.Theming;

/// <summary>
/// Tokens of the new look that exist only in the Windows Forms program (D21, docs/UX.md §9.4): the gradient behind the start screens,
/// the hover colour of cards, the shadow colour, the larger corner radius, the elevation levels and the type scale.
/// They are kept apart from <see cref="ThemePalette"/>, whose colours must equal the website's tokens.
/// </summary>
public sealed record ThemeLook(Color GradientFrom, Color GradientTo, Color CardHover, Color Shadow)
{
    /// <summary>Corner radius of cards and big buttons in pixels at 96 DPI (<see cref="Theme.Radius"/> is for fields and chips).</summary>
    public const int RadiusLarge = 12;

    /// <summary>The elevation levels (card at rest, card on hover, window over the screen): offset down and blur in pixels at 96 DPI.</summary>
    private static readonly (int Offset, int Blur)[] Elevations = [(1, 3), (2, 8), (4, 16)];

    /// <summary>Sizes of the type scale in points: small note, body, lead, heading, title, display (the splash name).</summary>
    public static IReadOnlyList<float> TypeScale { get; } = [8.5F, 9.5F, 11F, 14F, 20F, 32F];

    /// <summary>The look of the light theme.</summary>
    public static ThemeLook Light { get; } = new(
        GradientFrom: ColorTranslator.FromHtml("#174a8b"),
        GradientTo: ColorTranslator.FromHtml("#1f5fae"),
        CardHover: ColorTranslator.FromHtml("#eef3fa"),
        Shadow: Color.FromArgb(48, 16, 24, 40));

    /// <summary>The look of the dark theme.</summary>
    public static ThemeLook Dark { get; } = new(
        GradientFrom: ColorTranslator.FromHtml("#0f1822"),
        GradientTo: ColorTranslator.FromHtml("#1d3a63"),
        CardHover: ColorTranslator.FromHtml("#242b34"),
        Shadow: Color.FromArgb(140, 0, 0, 0));

    /// <summary>The look that goes with <paramref name="palette"/>.</summary>
    public static ThemeLook For(ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return palette.IsDark ? Dark : Light;
    }

    /// <summary>Offset and blur of the shadow of elevation <paramref name="level"/> (1 to 3) in pixels at 96 DPI.</summary>
    public static (int Offset, int Blur) Elevation(int level)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(level, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(level, Elevations.Length);
        return Elevations[level - 1];
    }
}
