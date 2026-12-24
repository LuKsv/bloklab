// Przestrzeń nazw rysowania wzorów.
namespace BlokLab.WinForms.Formulas;

/// <summary>How a run of prose in rich text looks (on the website: plain text, <c>strong</c>, a reference).</summary>
// Wyliczenie: styl tekstu.
public enum RichTextStyle
{
    /// <summary>Plain prose.</summary>
    // Zwykły.
    Prose,

    /// <summary>Bold emphasis.</summary>
    // Pogrubiony.
    Strong,

    /// <summary>A reference to diagram elements: link colour with a dotted underline.</summary>
    // Odwołanie.
    Reference,
}
