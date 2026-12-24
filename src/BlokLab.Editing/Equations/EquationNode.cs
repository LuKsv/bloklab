// Biblioteka z StringBuilder.
using System.Text;

// Przestrzeń nazw edytora wzorów.
namespace BlokLab.Editing.Equations;

/// <summary>
/// One element of a row of the equation editor: a character, a fraction or a power. Elements with places of their own
/// (the numerator and the denominator, the exponent) list them in <see cref="Rows"/>; the caret can go into them.
/// </summary>
// Abstrakcyjna klasa bazowa węzła wzoru (znak, ułamek, potęga): dziedziczenie i polimorfizm.
public abstract class EquationNode
{
    /// <summary>The row this element stands in (set when it is inserted).</summary>
    // Wiersz, w którym leży węzeł (ustawia tylko ten projekt).
    public EquationRow? Parent { get; internal set; }

    /// <summary>The places inside the element, in the order the caret visits them (empty for a character).</summary>
    // Wiersze wewnątrz węzła (abstrakcyjne: każdy potomek ma własne).
    public abstract IReadOnlyList<EquationRow> Rows { get; }

    /// <summary>True when every place inside is empty (a character has none).</summary>
    // Czy wszystkie wiersze są puste.
    public bool IsEmpty => Rows.Count > 0 && Rows.All(row => row.Items.Count == 0);

    /// <summary>Writes the element in the notation of the parser (docs/DSL.md §10): <c>(a)/(b)</c>, <c>^(n)</c>.</summary>
    // Pisze tekst dla parsera (każdy potomek inaczej).
    public abstract void WriteText(StringBuilder text);

    /// <summary>
    /// For every character <see cref="WriteText"/> writes, adds the place it comes from: <paramref name="self"/> for the
    /// characters of the element itself (<c>^(</c>, the bar), the place inside a row for the characters of its content.
    /// </summary>
    // Wypełnia mapę znak tekstu → kursor.
    internal abstract void MapText(List<EquationCaret> map, EquationCaret self);

    /// <summary>Writes the element as on paper, with parentheses only where needed: <c>1/2</c>, <c>e^(-t)</c>, <c>t^2</c>.</summary>
    // Pisze zwykły tekst (do schowka).
    public abstract void WritePlain(StringBuilder text);
}
