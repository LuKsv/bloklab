using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Numeric;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace.Inverse;

/// <summary>The inverse transform with factors e^(−τs): parts, W3 and the result by intervals (LTR-017).</summary>
public sealed class DelayedInverseTests
{
    private static TimeExpr T(string text)
    {
        Assert.True(TimeExprParser.TryParse(text, out TimeExpr? function, out ParseError? error), error?.Message);
        return function;
    }

    // "F₁ @ τ₁; F₂ @ τ₂; …" and the expected original.
    public static TheoryData<string, string> Functions() => new()
    {
        { "1/s @ 0; -1/s @ 1", "1(t) - 1(t-1)" },
        { "1/(s+1) @ 2", "e^(-(t-2))·1(t-2)" },
        { "1/s^2 @ 0; -2/s^2 @ 1; 1/s^2 @ 2", "t - 2(t-1)·1(t-1) + (t-2)·1(t-2)" },
        { "1/(s*(s+1)) @ 0; -1/(s*(s+1)) @ 3", "1 - e^(-t) - 1(t-3) + e^(-(t-3))·1(t-3)" },
        { "1/(s^2+1) @ 1", "sin(t-1)·1(t-1)" },
        { "2/s @ 0; 1/s^2 @ 1; 3/(s+2) @ 2; 1/s^2 @ 1", "2 + 2(t-1)·1(t-1) + 3e^(-2(t-2))·1(t-2)" },
    };

    [Theory]
    [MemberData(nameof(Functions))]
    public void DelayedParts_AreShifted_AndCheckedByTheTransform(string parts, string expected)
    {
        DelayedImage[] images = Parse(parts);
        Assert.True(DelayedInverse.TryExplain(images, out Solution? solution, out string? message), message);
        Assert.True(DelayedInverse.TrySolve(images, out TimeExpr? original, out message), message);
        Assert.Equal(T(expected), original);
        Assert.Equal("zgodne z transformatą wyniku", solution.Steps.Single(step => step.Kind == StepKind.Check).Verdict);
        foreach (TimePiece piece in DelayedInverse.Pieces(original))
        {
            double t = piece.Start.ToDouble() + 0.37;
            Assert.Equal(TimeSamples.ValueAt(original, t), TimeSamples.ValueAt(piece.Function, t), 9);
        }
    }

    [Fact]
    public void DoubleComplexPoles_AreInvertedByTheTable_WhenResiduesCannotBeUsed()
    {
        Assert.True(DelayedInverse.TrySolve([new DelayedImage(BlockValues.Parse("2*s/(s^2+1)^2"), 0), new DelayedImage(BlockValues.Parse("s/(s^2+1)^2"), 1)], out TimeExpr? original, out string? message), message);

        Assert.Equal(T("t·sin(t)") + DelayedInverse.Shift(T("1/2·t·sin(t)"), 1), original);
    }

    [Fact]
    public void TheRectangularPulse_IsOneThenZero()
    {
        Assert.True(DelayedInverse.TrySolve(Parse("1/s @ 0; -1/s @ 1"), out TimeExpr? original, out _));
        var pieces = DelayedInverse.Pieces(original);
        Assert.Equal(2, pieces.Length);
        Assert.Equal(BigRational.One, pieces[0].End);
        Assert.True(pieces[1].Function.IsZero || TimeSamples.ValueAt(pieces[1].Function, 5) == 0);
    }

    [Fact]
    public void TheDelayedStep_ShowsW3()
    {
        Assert.True(DelayedInverse.TryExplain(Parse("1/(s+1) @ 2"), out Solution? solution, out _));
        Assert.Contains(solution.Steps, step => step.RuleId == "laplace.delay.shift" && step.Title.Contains("(W3)", StringComparison.Ordinal));
        Assert.Contains(solution.Steps, step => step.Title == "Wynik przedziałami" && step.Formulas.Length == 2);
    }

    private static DelayedImage[] Parse(string text) =>
        [.. text.Split(';').Select(part => part.Split('@')).Select(p => new DelayedImage(BlockValues.Parse(p[0].Trim()), new BigRational(int.Parse(p[1].Trim(), System.Globalization.CultureInfo.InvariantCulture))))];
}
