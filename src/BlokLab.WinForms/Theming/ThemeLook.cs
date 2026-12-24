// Przestrzeń nazw motywów.
namespace BlokLab.WinForms.Theming;

/// <summary>
/// Tokens of the new look that exist only in the Windows Forms program (D21, D25, docs/UX.md §9.4): the calm background of the start screens,
/// the hover colour of cards, the shadow colour, the larger corner radius, the elevation levels and the type scale.
/// They are kept apart from <see cref="ThemePalette"/>, whose colours must equal the website's tokens.
/// </summary>
// Rekord wyglądu: tło, najechanie kartą, cień.
public sealed record ThemeLook(Color Backdrop, Color CardHover, Color Shadow)
{
    /// <summary>Corner radius of cards and big buttons in pixels at 96 DPI (<see cref="Theme.Radius"/> is for fields and chips).</summary>
    // Duży promień rogu.
    public const int RadiusLarge = 12;

    /// <summary>The elevation levels (card at rest, card on hover, window over the screen): offset down and blur in pixels at 96 DPI.</summary>
    // Poziomy uniesienia (przesunięcie, rozmycie).
    private static readonly (int Offset, int Blur)[] Elevations = [(1, 3), (2, 8), (4, 16)];

    /// <summary>Sizes of the type scale in points: small note, body, lead, heading, title, display (the splash name).</summary>
    // Skala czcionek.
    public static IReadOnlyList<float> TypeScale { get; } = [8.5F, 9.5F, 11F, 14F, 20F, 32F];

    /// <summary>The look of the light theme.</summary>
    // Wygląd jasny.
    public static ThemeLook Light { get; } = new(
        Backdrop: ColorTranslator.FromHtml("#f6f7f9"),
        CardHover: ColorTranslator.FromHtml("#eef3fa"),
        Shadow: Color.FromArgb(48, 16, 24, 40));

    /// <summary>The look of the dark theme.</summary>
    // Wygląd ciemny.
    public static ThemeLook Dark { get; } = new(
        Backdrop: ColorTranslator.FromHtml("#15181d"),
        CardHover: ColorTranslator.FromHtml("#242b34"),
        Shadow: Color.FromArgb(140, 0, 0, 0));

    /// <summary>The look that goes with <paramref name="palette"/>.</summary>
    // Wygląd dla palety.
    public static ThemeLook For(ThemePalette palette)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Ciemny albo jasny.
        return palette.IsDark ? Dark : Light;
    }

    /// <summary>Offset and blur of the shadow of elevation <paramref name="level"/> (1 to 3) in pixels at 96 DPI.</summary>
    // Uniesienie dla poziomu.
    public static (int Offset, int Blur) Elevation(int level)
    {
        // Nie mniej niż 1.
        ArgumentOutOfRangeException.ThrowIfLessThan(level, 1);
        // Nie więcej niż liczba poziomów.
        ArgumentOutOfRangeException.ThrowIfGreaterThan(level, Elevations.Length);
        // Uniesienie.
        return Elevations[level - 1];
    }
}
