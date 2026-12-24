// Przestrzeń nazw edycji schematu (logika edytora bez interfejsu).
namespace BlokLab.Editing;

/// <summary>A guide line shown while elements are dragged: where their centres line up with another element.</summary>
/// <param name="Vertical">True for a vertical line (equal centres in x), false for a horizontal one (equal centres in y).</param>
/// <param name="Position">The coordinate of the line in grid units: x for a vertical line, y for a horizontal one (may end in .5).</param>
/// <param name="Start">The start of the line along its direction, in grid units.</param>
/// <param name="End">The end of the line along its direction, in grid units.</param>
// Rekord: linia pomocnicza wyrównania (pionowa albo pozioma, położenie, początek i koniec).
public sealed record AlignmentGuide(bool Vertical, double Position, int Start, int End);
