// Biblioteka kolekcji niezmiennych.
using System.Collections.Immutable;

// Przestrzeń nazw rysowania wzorów.
namespace BlokLab.WinForms.Formulas;

/// <summary>A reference in laid-out rich text: the diagram elements it points at and where its label was placed.</summary>
// Rekord: odwołanie do elementów schematu w tekście.
public sealed record RichTextReference(ImmutableArray<string> ElementIds, string Label, ImmutableArray<RectangleF> Areas)
{
    /// <summary>Whether <paramref name="point"/> lies on the label.</summary>
    // Czy punkt jest w odwołaniu.
    public bool Contains(PointF point) => Areas.Any(area => area.Contains(point));
}
