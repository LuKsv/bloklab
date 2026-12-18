using System.Text;

namespace BlokLab.Editing.Equations;

/// <summary>A single character typed into a row: a letter, a digit, an operator, a parenthesis or a prime.</summary>
public sealed class EquationSymbol : EquationNode
{
    /// <summary>The character as typed.</summary>
    public EquationSymbol(char value) => Value = value;

    /// <summary>The character.</summary>
    public char Value { get; }

    /// <inheritdoc/>
    public override IReadOnlyList<EquationRow> Rows => [];

    /// <summary>True for a letter (a name of the unknown, a parameter or a part of a function name).</summary>
    public bool IsLetter => char.IsLetter(Value);

    internal override void MapText(List<EquationCaret> map, EquationCaret self) => map.Add(self);

    /// <inheritdoc/>
    public override void WritePlain(StringBuilder text)
    {
        ArgumentNullException.ThrowIfNull(text);
        text.Append(Value);
    }

    /// <inheritdoc/>
    public override void WriteText(StringBuilder text)
    {
        ArgumentNullException.ThrowIfNull(text);
        text.Append(Value);
    }
}
