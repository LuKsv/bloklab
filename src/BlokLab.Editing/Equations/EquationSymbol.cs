// Biblioteka z StringBuilder.
using System.Text;

// Przestrzeń nazw edytora wzorów.
namespace BlokLab.Editing.Equations;

/// <summary>A single character typed into a row: a letter, a digit, an operator, a parenthesis or a prime.</summary>
// Węzeł jednego znaku; dziedziczy po EquationNode.
public sealed class EquationSymbol : EquationNode
{
    /// <summary>The character as typed.</summary>
    // Konstruktor ze znakiem.
    public EquationSymbol(char value) => Value = value;

    /// <summary>The character.</summary>
    // Znak.
    public char Value { get; }

    /// <inheritdoc/>
    // Znak nie ma wierszy.
    public override IReadOnlyList<EquationRow> Rows => [];

    /// <summary>True for a letter (a name of the unknown, a parameter or a part of a function name).</summary>
    // Czy to litera.
    public bool IsLetter => char.IsLetter(Value);

    // Jeden znak tekstu wskazuje ten węzeł.
    internal override void MapText(List<EquationCaret> map, EquationCaret self) => map.Add(self);

    /// <inheritdoc/>
    // Zwykły tekst.
    public override void WritePlain(StringBuilder text)
    {
        // Budowniczy nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Znak.
        text.Append(Value);
    }

    /// <inheritdoc/>
    // Tekst dla parsera.
    public override void WriteText(StringBuilder text)
    {
        // Budowniczy nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Znak.
        text.Append(Value);
    }
}
