// Biblioteka z StringBuilder.
using System.Text;

// Przestrzeń nazw edytora wzorów.
namespace BlokLab.Editing.Equations;

/// <summary>A single character typed into a row: a letter, a digit, an operator, a parenthesis or a prime.</summary>
// Węzeł jednego znaku; dziedziczy po EquationNode.
public sealed class EquationSymbol : EquationNode
{
    /// <summary>
    /// The character of a new line of the main row (Shift+Enter, LDZ-036): the equations of a system and the conditions
    /// one under another, as on paper. For the parser it is a semicolon, or a space after a comma or a semicolon.
    /// </summary>
    // Znak nowej linii.
    public const char LineBreak = '\n';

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
        // Nowa linia: średnik, a po przecinku albo średniku (albo na początku) spacja; zwykły znak bez zmian.
        text.Append(Value == LineBreak ? (EndsWithSeparator(text) ? ' ' : ';') : Value);
    }

    // Czy tekst jest pusty albo kończy się (bez spacji) przecinkiem lub średnikiem.
    private static bool EndsWithSeparator(StringBuilder text)
    {
        // Od końca…
        for (int i = text.Length - 1; i >= 0; i--)
        {
            // …spacje pomijamy…
            if (text[i] != ' ')
            {
                // …ostatni znak to separator?
                return text[i] is ',' or ';';
            }
        }

        // Pusty: tak.
        return true;
    }
}
