// Biblioteka kolekcji niezmiennych.
using System.Collections.Immutable;

// Przestrzeń nazw rysowania wzorów.
namespace BlokLab.WinForms.Formulas;

/// <summary>Rich text laid out for a width: its size in pixels, the placed pieces and the references.</summary>
// Rekord: ułożony tekst z wzorami.
public sealed record LaidOutRichText(float Width, float Height, ImmutableArray<RichTextItem> Items, ImmutableArray<RichTextReference> References)
{
    /// <summary>Empty text.</summary>
    // Pusty.
    public static LaidOutRichText Empty { get; } = new(0, 0, [], []);

    /// <summary>The reference under <paramref name="point"/>, or null.</summary>
    // Odwołanie pod punktem.
    public RichTextReference? ReferenceAt(PointF point) => References.FirstOrDefault(reference => reference.Contains(point));
}
