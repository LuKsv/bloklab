// Przestrzeń nazw ustawień.
namespace BlokLab.WinForms.Settings;

/// <summary>
/// What the main window remembers between runs (docs/UX.md §9.3): position and size (of the normal, not maximised
/// window), whether it was maximised, the widths of the palette and the solution panel at 96 DPI, the theme, the style of summing junctions, the decimal separator, fractions or decimals the grid and the animations and the section that is always opened without the start screen.
/// </summary>
// Rekord ustawień okna schematów: położenie, rozmiary, motyw, opcje.
public sealed record WindowSettings(
    int Left,
    int Top,
    int Width,
    int Height,
    bool Maximized,
    int PaletteWidth,
    int SolutionWidth,
    bool SolutionCollapsed,
    Theming.ThemeMode Theme,
    Canvas.SumStyle SumStyle = Canvas.SumStyle.Signs,
    char DecimalSeparator = ',',
    bool Decimals = false,
    bool ShowGrid = true,
    bool Animations = true,
    string? AlwaysSection = null);
