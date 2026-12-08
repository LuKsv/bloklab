using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Editing;

/// <summary>Parsed, non-persistent block edit text and its live formula preview.</summary>
/// <param name="Name">The block name entered by the user.</param>
/// <param name="Value">The optional transfer expression.</param>
/// <param name="Preview">The formula preview or the first Polish validation error.</param>
public sealed record BlockEditDraft(string Name, string? Value, ExpressionPreview Preview)
{
    /// <summary>Whether the draft can be committed.</summary>
    public bool IsValid => Preview.Error is null;

    /// <summary>Parses and validates the editor text against the current diagram.</summary>
    /// <param name="diagram">Diagram containing the edited block.</param>
    /// <param name="blockId">Identifier of the block being edited.</param>
    /// <param name="text">Text in the form “name = expression”, or just “name”.</param>
    /// <param name="divideByZeroMessage">Message (from the interface texts) shown when the value divides by zero.</param>
    /// <returns>The draft, including a formula preview or a positioned error.</returns>
    public static BlockEditDraft Parse(Diagram diagram, string blockId, string? text, string divideByZeroMessage)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentException.ThrowIfNullOrWhiteSpace(blockId);
        string source = text ?? string.Empty;
        int separator = source.IndexOf('=');
        int secondSeparator = separator < 0 ? -1 : source.IndexOf('=', separator + 1);
        if (secondSeparator >= 0)
        {
            return Invalid(source[..separator].Trim(), null, "Wpisz jedną nazwę i opcjonalną wartość po znaku =.", secondSeparator);
        }

        string name = (separator < 0 ? source : source[..separator]).Trim();
        string? value = separator < 0 ? null : source[(separator + 1)..].Trim();
        if (value?.Length == 0)
        {
            value = null;
        }

        try
        {
            _ = diagram.Rename(blockId, name);
        }
        catch (DiagramException exception)
        {
            return Invalid(name, value, exception.Message, 0);
        }

        string expression = value ?? name;
        ExpressionPreview preview = ExpressionPreview.Of(expression, divideByZeroMessage);
        if (preview.ErrorPosition is int position && value is not null)
        {
            int expressionStart = source.IndexOf('=') + 1;
            while (expressionStart < source.Length && char.IsWhiteSpace(source[expressionStart]))
            {
                expressionStart++;
            }

            preview = preview with { ErrorPosition = expressionStart + position };
        }

        return new(name, value, preview);
    }

    private static BlockEditDraft Invalid(string name, string? value, string error, int position) =>
        new(name, value, new(null, null, error, position));
}
