// Biblioteka wyświetlania wzorów.
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw edycji schematu.
namespace BlokLab.Editing;

/// <summary>Parsed, non-persistent block edit text and its live formula preview.</summary>
/// <param name="Name">The block name entered by the user.</param>
/// <param name="Value">The optional transfer expression.</param>
/// <param name="Preview">The formula preview or the first Polish validation error.</param>
// Rekord: wpis w polu edycji bloku „nazwa = wartość” z podglądem wzoru.
public sealed record BlockEditDraft(string Name, string? Value, ExpressionPreview Preview)
{
    /// <summary>Whether the draft can be committed.</summary>
    // Czy wpis jest poprawny (podgląd bez błędu).
    public bool IsValid => Preview.Error is null;

    /// <summary>Parses and validates the editor text against the current diagram.</summary>
    /// <param name="diagram">Diagram containing the edited block.</param>
    /// <param name="blockId">Identifier of the block being edited.</param>
    /// <param name="text">Text in the form “name = expression”, or just “name”.</param>
    /// <param name="divideByZeroMessage">Message (from the interface texts) shown when the value divides by zero.</param>
    /// <returns>The draft, including a formula preview or a positioned error.</returns>
    // Czyta tekst wpisany w polu edycji bloku.
    public static BlockEditDraft Parse(Diagram diagram, string blockId, string? text, string divideByZeroMessage)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Id bloku nie może być puste.
        ArgumentException.ThrowIfNullOrWhiteSpace(blockId);
        // Tekst (null jako pusty).
        string source = text ?? string.Empty;
        // Pozycja znaku =.
        int separator = source.IndexOf('=');
        // Pozycja drugiego znaku = (jeśli jest).
        int secondSeparator = separator < 0 ? -1 : source.IndexOf('=', separator + 1);
        // Dwa znaki =…
        if (secondSeparator >= 0)
        {
            // …to błąd.
            return Invalid(source[..separator].Trim(), null, "Wpisz jedną nazwę i opcjonalną wartość po znaku =.", secondSeparator);
        }

        // Nazwa: przed znakiem = (albo cały tekst).
        string name = (separator < 0 ? source : source[..separator]).Trim();
        // Wartość: po znaku = (albo brak).
        string? value = separator < 0 ? null : source[(separator + 1)..].Trim();
        // Pusta wartość…
        if (value?.Length == 0)
        {
            // …to brak wartości.
            value = null;
        }

        // Sprawdzamy nazwę próbną zmianą nazwy…
        try
        {
            // …na kopii schematu (wynik pomijamy).
            _ = diagram.Rename(blockId, name);
        }
        // Zła nazwa…
        catch (DiagramException exception)
        {
            // …błąd z komunikatem schematu.
            return Invalid(name, value, exception.Message, 0);
        }

        // Wzór do podglądu: wartość albo sama nazwa.
        string expression = value ?? name;
        // Podgląd wzoru.
        ExpressionPreview preview = ExpressionPreview.Of(expression, divideByZeroMessage);
        // Błąd w wartości…
        if (preview.ErrorPosition is int position && value is not null)
        {
            // …początek wartości w całym tekście…
            int expressionStart = source.IndexOf('=') + 1;
            // …pomijamy spacje…
            while (expressionStart < source.Length && char.IsWhiteSpace(source[expressionStart]))
            {
                // …następny znak.
                expressionStart++;
            }

            // Pozycja błędu przeliczona na cały tekst.
            preview = preview with { ErrorPosition = expressionStart + position };
        }

        // Wpis z podglądem.
        return new(name, value, preview);
    }

    // Wpis z błędem.
    private static BlockEditDraft Invalid(string name, string? value, string error, int position) =>
        new(name, value, new(null, null, error, position));
}
