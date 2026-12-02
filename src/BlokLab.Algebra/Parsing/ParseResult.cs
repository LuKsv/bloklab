using System.Diagnostics.CodeAnalysis;

namespace BlokLab.Algebra.Parsing;

/// <summary>The result of <see cref="ExprParser.Parse"/>: the expression, or the errors (never both).</summary>
public sealed record ParseResult
{
    private ParseResult(Expr? value, IReadOnlyList<ParseError> errors)
    {
        Value = value;
        Errors = errors;
    }

    /// <summary>The expression; null when there are errors.</summary>
    public Expr? Value { get; }

    /// <summary>The errors in order of position; empty on success.</summary>
    public IReadOnlyList<ParseError> Errors { get; }

    /// <summary>True when the text is a valid expression.</summary>
    [MemberNotNullWhen(true, nameof(Value))]
    public bool IsSuccess => Value is not null;

    /// <summary>A successful result.</summary>
    public static ParseResult Success(Expr value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new ParseResult(value, []);
    }

    /// <summary>A failed result with at least one error.</summary>
    public static ParseResult Failure(params IReadOnlyList<ParseError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        ArgumentOutOfRangeException.ThrowIfZero(errors.Count);
        return new ParseResult(null, [.. errors.OrderBy(e => e.Position)]);
    }
}
