// Przestrzeń nazw płótna schematu.
namespace BlokLab.WinForms.Canvas;

/// <summary>How a summing junction is drawn on the canvas (the same choice as on the website, EDI-032).</summary>
// Wyliczenie: sposób rysowania sumatora.
public enum SumStyle
{
    /// <summary>A circle with Σ and a + or − sign at every input.</summary>
    // Znaki + i − przy wejściach.
    Signs,

    /// <summary>A circle divided into quarters with a filled quarter at a negative input (Polish textbooks).</summary>
    // Ćwiartki z zamalowaną ćwiartką przy wejściu ujemnym.
    FilledField,
}
