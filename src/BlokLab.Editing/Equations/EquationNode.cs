using System.Text;

namespace BlokLab.Editing.Equations;

/// <summary>
/// One element of a row of the equation editor: a character, a fraction or a power. Elements with places of their own
/// (the numerator and the denominator, the exponent) list them in <see cref="Rows"/>; the caret can go into them.
/// </summary>
public abstract class EquationNode
{
    /// <summary>The row this element stands in (set when it is inserted).</summary>
    public EquationRow? Parent { get; internal set; }

    /// <summary>The places inside the element, in the order the caret visits them (empty for a character).</summary>
    public abstract IReadOnlyList<EquationRow> Rows { get; }

    /// <summary>True when every place inside is empty (a character has none).</summary>
    public bool IsEmpty => Rows.Count > 0 && Rows.All(row => row.Items.Count == 0);

    /// <summary>Writes the element in the notation of the parser (docs/DSL.md §10): <c>(a)/(b)</c>, <c>^(n)</c>.</summary>
    public abstract void WriteText(StringBuilder text);

    /// <summary>
    /// For every character <see cref="WriteText"/> writes, adds the place it comes from: <paramref name="self"/> for the
    /// characters of the element itself (<c>^(</c>, the bar), the place inside a row for the characters of its content.
    /// </summary>
    internal abstract void MapText(List<EquationCaret> map, EquationCaret self);

    /// <summary>Writes the element as on paper, with parentheses only where needed: <c>1/2</c>, <c>e^(-t)</c>, <c>t^2</c>.</summary>
    public abstract void WritePlain(StringBuilder text);
}
