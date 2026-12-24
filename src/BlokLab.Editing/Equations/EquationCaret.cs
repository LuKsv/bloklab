// Przestrzeń nazw edytora wzorów (logika bez interfejsu).
namespace BlokLab.Editing.Equations;

/// <summary>The place of the cursor: before the element <paramref name="Index"/> of <paramref name="Row"/> (Index = count: at the end).</summary>
/// <param name="Row">The row.</param>
/// <param name="Index">The position in the row.</param>
// Rekord: kursor we wzorze (wiersz i pozycja w nim).
public readonly record struct EquationCaret(EquationRow Row, int Index);
