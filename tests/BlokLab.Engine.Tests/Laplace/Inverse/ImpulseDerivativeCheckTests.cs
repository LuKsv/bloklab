using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace.Inverse;

/// <summary>
/// The check „transformata wyniku” for originals with δ′ and δ″ (LTR-030): ℒ[δ⁽ⁿ⁾] = sⁿ (T1 with W5), so a function whose numerator
/// has a degree at least 1 higher than the denominator is no longer rejected.
/// </summary>
public sealed class ImpulseDerivativeCheckTests
{
    private static RationalFunction R(string text) => BlockValues.Parse(text);

    private static TimeExpr Time(string text)
    {
        Assert.True(TimeExprParser.TryParse(text, out TimeExpr? function, out var error), error?.Message);
        return function;
    }

    // The function, the order of the highest impulse, the regular part of the original; the impulses come from the division.
    public static TheoryData<string, string, string> Functions => new()
    {
        { "(s^3+2)/(s*(s+1))", "1,-1", "2 - e^(-t)" },
        { "(s^3+2)/(s+1)", "1,-1,1", "e^(-t)" },
        { "s^4/(s^2+1)", "1,0,-1", "sin(t)" },
    };

    [Theory]
    [InlineData(1, "s")]
    [InlineData(2, "s^2")]
    [InlineData(3, "3*s^3")]
    public void TheDerivativeOfTheImpulse_HasTheTransformSToTheN(int order, string image)
    {
        RationalFunction coefficient = order == 3 ? RationalFunction.Constant(3) : RationalFunction.One;

        Assert.True(PropertyTransform.TryTransform(TimeExpr.Of(new TimeImpulse(coefficient, order)), out DelayedImage? transform));

        Assert.Equal(R(image), transform.Function);
        Assert.True(transform.Delay.IsZero);
    }

    [Fact]
    public void ADelayedDerivativeOfTheImpulse_KeepsTheDelay()
    {
        Assert.True(PropertyTransform.TryTransform(TimeExpr.Of(new TimeImpulse(RationalFunction.One, 1, new BigRational(2))), out DelayedImage? transform));

        Assert.Equal(R("s"), transform.Function);
        Assert.Equal(new BigRational(2), transform.Delay);
    }

    [Theory]
    [MemberData(nameof(Functions))]
    public void BothExplainers_AcceptTheRightResult(string function, string impulses, string regular)
    {
        // Independent check: δ⁽ⁿ⁾ with the coefficients of the polynomial part (highest first) plus the regular part.
        int[] coefficients = [.. impulses.Split(',').Select(int.Parse)];
        TimeExpr original = TimeExpr.Of(coefficients.Select((c, i) => (TimeExprTerm)new TimeImpulse(RationalFunction.Constant(c), coefficients.Length - 1 - i))) + Time(regular);
        Assert.True(PropertyTransform.TryTransform(original, out DelayedImage? image));
        Assert.Equal(R(function), image.Function);

        Assert.True(ResidueInverse.TryExplain(R(function), out Solution? residues, out string? message), message);
        Assert.True(CompletingSquare.TryExplain(R(function), out Solution? square, out message), message);
        Assert.All(new[] { residues, square }, solution => Assert.Contains(solution.Steps, step => step.Kind == StepKind.Check));
    }
}
