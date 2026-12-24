// Biblioteki algebry (wzory, parser, wyświetlanie).
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;

// Przestrzeń nazw edycji schematu.
namespace BlokLab.Editing;

/// <summary>
/// What the „Wyrażenie” page shows for a typed formula (pure C#): the formula as typed and its simplified form,
/// or one error with the position it refers to. An empty field is neither (the page shows a hint).
/// </summary>
/// <param name="Typed">The formula as typed (<see cref="DisplayBuilder.FromExpr"/>), or null.</param>
/// <param name="Simplified">The reduced canonical form (<see cref="DisplayBuilder.FromRational"/>), or null.</param>
/// <param name="Error">What is wrong and how to fix it (Polish), or null.</param>
/// <param name="ErrorPosition">Index of the character the error refers to (may equal the text length), or null.</param>
// Rekord: podgląd wzoru (tak jak wpisano, po uproszczeniu, albo błąd z pozycją).
public sealed record ExpressionPreview(MathNode? Typed, MathNode? Simplified, string? Error, int? ErrorPosition)
{
    /// <summary>True when the field is empty (only whitespace).</summary>
    // Czy podgląd jest pusty.
    public bool IsEmpty => Typed is null && Error is null;

    /// <summary>Analyses <paramref name="text"/>.</summary>
    /// <param name="text">The typed formula.</param>
    /// <param name="divideByZeroMessage">Message (from the interface texts) shown when the formula divides by zero.</param>
    // Tworzy podgląd z tekstu.
    public static ExpressionPreview Of(string? text, string divideByZeroMessage)
    {
        // Komunikat o dzieleniu przez zero jest wymagany.
        ArgumentException.ThrowIfNullOrWhiteSpace(divideByZeroMessage);
        // Pusty tekst…
        if (string.IsNullOrWhiteSpace(text))
        {
            // …pusty podgląd.
            return new(null, null, null, null);
        }

        // Czytamy wzór.
        ParseResult result = ExprParser.Parse(text);
        // Błąd czytania…
        if (!result.IsSuccess)
        {
            // …pierwszy błąd…
            ParseError first = result.Errors[0];
            // …podgląd z błędem.
            return new(null, null, first.Message, first.Position);
        }

        // Wzór tak, jak wpisano.
        MathNode typed = DisplayBuilder.FromExpr(result.Value);
        // Próbujemy policzyć wartość…
        try
        {
            // …funkcja wymierna…
            RationalFunction value = result.Value.ToRationalFunction();
            // …podgląd z obiema postaciami.
            return new(typed, DisplayBuilder.FromRational(value), null, null);
        }
        // Dzielenie przez zero…
        catch (DivideByZeroException)
        {
            // …podgląd z komunikatem.
            return new(typed, null, divideByZeroMessage, null);
        }
    }
}
