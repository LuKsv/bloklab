using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;

namespace BlokLab.WinForms.State;

/// <summary>
/// What the „Wyrażenie” window shows for a typed formula (pure C#, no window): the formula as typed and its simplified
/// form, or one error with the position it refers to. An empty field is neither (the window shows a hint).
/// The twin of <c>BlokLab.Web.State.ExpressionPreview</c>; both move to <c>BlokLab.Editing</c> in WIN-001.
/// </summary>
/// <param name="Typed">The formula as typed (<see cref="DisplayBuilder.FromExpr"/>), or null.</param>
/// <param name="Simplified">The reduced canonical form (<see cref="DisplayBuilder.FromRational"/>), or null.</param>
/// <param name="Error">What is wrong and how to fix it (Polish), or null.</param>
/// <param name="ErrorPosition">Index of the character the error refers to (may equal the text length), or null.</param>
public sealed record ExpressionPreview(MathNode? Typed, MathNode? Simplified, string? Error, int? ErrorPosition)
{
    /// <summary>True when the field is empty (only whitespace).</summary>
    public bool IsEmpty => Typed is null && Error is null;

    /// <summary>Analyses <paramref name="text"/>.</summary>
    public static ExpressionPreview Of(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return new(null, null, null, null);
        }

        ParseResult result = ExprParser.Parse(text);
        if (!result.IsSuccess)
        {
            ParseError first = result.Errors[0];
            return new(null, null, first.Message, first.Position);
        }

        MathNode typed = DisplayBuilder.FromExpr(result.Value);
        try
        {
            RationalFunction value = result.Value.ToRationalFunction();
            return new(typed, DisplayBuilder.FromRational(value), null, null);
        }
        catch (DivideByZeroException)
        {
            return new(typed, null, Ui.ExpressionDivideByZero, null);
        }
    }
}
