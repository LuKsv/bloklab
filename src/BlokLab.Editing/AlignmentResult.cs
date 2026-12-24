// Biblioteka z kolekcjami niezmiennymi.
using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw edycji schematu.
namespace BlokLab.Editing;

/// <summary>What <see cref="AlignmentGuides.Find"/> found: the move that lines the elements up and the lines to draw.</summary>
/// <param name="Adjustment">Extra shift, in grid units, that puts the dragged elements exactly in line with their neighbours.</param>
/// <param name="Guides">Lines for every alignment that holds after the adjustment (empty when nothing lines up).</param>
// Rekord: wynik wyrównania (poprawka przesunięcia i linie pomocnicze).
public sealed record AlignmentResult(GridPoint Adjustment, ImmutableArray<AlignmentGuide> Guides)
{
    /// <summary>Nothing lines up.</summary>
    // Brak wyrównania.
    public static AlignmentResult None { get; } = new(default, []);
}
