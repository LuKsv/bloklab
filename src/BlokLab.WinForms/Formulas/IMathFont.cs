// Przestrzeń nazw rysowania wzorów.
namespace BlokLab.WinForms.Formulas;

/// <summary>Widths of text in the formula font; the only thing the layout needs from a real font (tests use a fake one).</summary>
// Interfejs: czcionka umiejąca zmierzyć tekst.
public interface IMathFont
{
    /// <summary>The advance width in pixels of <paramref name="text"/> at <paramref name="size"/> pixels per em.</summary>
    // Szerokość tekstu.
    float Width(string text, float size);
}
