// Przestrzeń nazw czytania wzorów z tekstu.
namespace BlokLab.Algebra.Parsing;

/// <summary>
/// One token of a formula: its kind, position (index of the first character, 0-based), the source text, and for
/// numbers and symbols their value.
/// </summary>
/// <param name="Kind">The kind.</param>
/// <param name="Position">Index of the first character in the source text.</param>
/// <param name="Text">The characters of the token as typed (for a superscript: the superscript character).</param>
/// <param name="Number">The value of a <see cref="TokenKind.Number"/>; zero otherwise.</param>
/// <param name="Symbol">The symbol of a <see cref="TokenKind.Symbol"/>; null otherwise.</param>
// Rekord: jeden kawałek wzoru (token): rodzaj, pozycja, tekst i wartość liczby albo symbol.
public sealed record Token(TokenKind Kind, int Position, string Text, BigRational Number = default, Symbol? Symbol = null)
{
    /// <summary>Short form for tests and debugging, e.g. <c>Symbol(G1)</c> or <c>Number(1/2)</c> or <c>Plus</c>.</summary>
    // Krótki zapis do testów, np. Symbol(G1), Number(1/2), Plus.
    public override string ToString() => Kind switch
    {
        // Liczba z wartością.
        TokenKind.Number => $"Number({Number})",
        // Symbol z nazwą.
        TokenKind.Symbol => $"Symbol({Symbol})",
        // Inne: sama nazwa rodzaju.
        _ => Kind.ToString(),
    };
}
