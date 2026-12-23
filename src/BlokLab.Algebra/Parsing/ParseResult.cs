// Biblioteka z atrybutami dla analizy null.
using System.Diagnostics.CodeAnalysis;

// Przestrzeń nazw czytania wzorów z tekstu.
namespace BlokLab.Algebra.Parsing;

/// <summary>The result of <see cref="ExprParser.Parse"/>: the expression, or the errors (never both).</summary>
// Wynik czytania wzoru: wyrażenie albo lista błędów (nigdy oba).
public sealed record ParseResult
{
    // Prywatny konstruktor: tylko przez Success albo Failure.
    private ParseResult(Expr? value, IReadOnlyList<ParseError> errors)
    {
        // Zapamiętujemy wyrażenie.
        Value = value;
        // Zapamiętujemy błędy.
        Errors = errors;
    }

    /// <summary>The expression; null when there are errors.</summary>
    // Wyrażenie; null, gdy są błędy.
    public Expr? Value { get; }

    /// <summary>The errors in order of position; empty on success.</summary>
    // Błędy według pozycji; pusta lista przy sukcesie.
    public IReadOnlyList<ParseError> Errors { get; }

    /// <summary>True when the text is a valid expression.</summary>
    // Atrybut: gdy IsSuccess jest prawdą, Value na pewno nie jest null.
    [MemberNotNullWhen(true, nameof(Value))]
    // Czy tekst był poprawnym wzorem.
    public bool IsSuccess => Value is not null;

    /// <summary>A successful result.</summary>
    // Wynik udany.
    public static ParseResult Success(Expr value)
    {
        // Wyrażenie nie może być null.
        ArgumentNullException.ThrowIfNull(value);
        // Wyrażenie bez błędów.
        return new ParseResult(value, []);
    }

    /// <summary>A failed result with at least one error.</summary>
    // Wynik nieudany (co najmniej jeden błąd).
    public static ParseResult Failure(params IReadOnlyList<ParseError> errors)
    {
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(errors);
        // Musi być co najmniej jeden błąd.
        ArgumentOutOfRangeException.ThrowIfZero(errors.Count);
        // Błędy posortowane po pozycji.
        return new ParseResult(null, [.. errors.OrderBy(e => e.Position)]);
    }
}
