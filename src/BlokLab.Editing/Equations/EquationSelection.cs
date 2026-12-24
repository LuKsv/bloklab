// Przestrzeń nazw edytora wzorów.
namespace BlokLab.Editing.Equations;

/// <summary>A selected part of one row: the elements <paramref name="Start"/> to <paramref name="End"/> (exclusive).</summary>
/// <param name="Row">The row.</param>
/// <param name="Start">The first selected element.</param>
/// <param name="End">The position after the last selected element.</param>
// Rekord: zaznaczenie w wierszu (od, do).
public readonly record struct EquationSelection(EquationRow Row, int Start, int End)
{
    /// <summary>How many elements are selected.</summary>
    // Długość zaznaczenia.
    public int Length => End - Start;
}
