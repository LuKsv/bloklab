// Przestrzeń nazw czytania wzorów z tekstu.
namespace BlokLab.Algebra.Parsing;

/// <summary>An error in a formula: where (index in the text, 0-based) and what is wrong, in Polish with a hint how to fix it.</summary>
/// <param name="Position">Index of the character where the problem is.</param>
/// <param name="Message">The message for the user (Polish).</param>
// Błąd we wzorze: pozycja znaku i komunikat po polsku z podpowiedzią.
public sealed record ParseError(int Position, string Message);
