using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace.Inverse;

/// <summary>Partial fractions by comparing coefficients, checked against the residues (LTR-013).</summary>
public sealed class CoefficientComparisonTests
{
    private static RationalFunction R(string text) => BlockValues.Parse(text);

    // 30 functions of the kinds listed for LWZ-003: simple rational poles, multiple poles up to 4, complex (ω rational and with √),
    // irrational real, mixed, improper.
    public static TheoryData<string> Functions() =>
    [
        "1/((s+1)*(s+2))", "(s+3)/(s*(s+1)*(s+2))", "(2*s+1)/(s*(s-1))", "1/(s^3-s)", "(s^2+1)/((s+1)*(s+2)*(s+3))",
        "2/(s^2*(3*s+1))", "2/((s+2)*(s-3)^2)", "1/(s+1)^3", "1/(s^3*(s+1))", "1/(s^2*(s+1)^2)",
        "1/s^4", "(s+5)/((s+1)^4)", "(s^3+1)/(s^2*(s+2)^2)", "1/(s^2*(s^2-1))", "(3*s^2+6*s+4)/(s*(s+1)*(3*s+1))",
        "(s+4)/(s^2+4*s+13)", "5/(s*(s^2+2*s+5))", "1/(s^2+2)", "s/((s+1)*(s^2+3))", "(s^2+2*s+3)/((s^2+1)*(s^2+4))",
        "1/(s^2-2)", "1/(s^2+2*s-1)", "s/(s^2-3)", "(s+1)/(s*(s^2-2))", "1/((s+1)^2*(s^2+1))",
        "(2*s+12)/(s+2)^2", "(s+2)/(s+1)", "(s^2+3)/(s*(s+1))", "1/((s^2+1)^2)", "(s-1)/((s+2)*(s^2+2*s+2))",
    ];

    [Theory]
    [MemberData(nameof(Functions))]
    public void TheCoefficients_AreTheResidues(string text)
    {
        RationalFunction function = R(text);
        Assert.True(InversePreparation.TryPrepare(function, out PreparedInverse? prepared, out string? message), message);
        Assert.True(CoefficientComparison.TrySolve(prepared.Numerator, prepared.Denominator, out var parts));
        RationalFunction sum = parts.Value.Aggregate(RationalFunction.Zero, (acc, part) => acc + part.ToRationalFunction());
        Assert.Equal(RationalFunction.FromPolynomial(prepared.Numerator.ToPolynomial(Symbol.S)) / RationalFunction.FromPolynomial(prepared.Denominator.Expand().ToPolynomial(Symbol.S)), sum);
        Assert.True(CoefficientComparison.AgreesWithResidues(prepared, parts.Value));
        Assert.True(CoefficientComparison.TryExplain(function, out Solution? solution, out message), message);
        Assert.All(solution.Steps.Where(step => step.Kind == StepKind.Check), step => Assert.StartsWith("zgodne", step.Verdict, StringComparison.Ordinal));
    }

    [Fact]
    public void Task1_HasLetters_TheSystem_AndTheValues()
    {
        Assert.True(CoefficientComparison.TryExplain(R("2/(s^2*(3*s+1))"), out Solution? solution, out _));
        string all = string.Join(" | ", solution.Steps.SelectMany(step => step.Formulas).Select(TextFormatter.Format));
        Assert.Contains("A/s + B/s^2 + C/(s + 1/3)", all, StringComparison.Ordinal);
        Assert.Contains("A = -9", all, StringComparison.Ordinal);
        Assert.Contains("B = 3", all, StringComparison.Ordinal);
        Assert.Contains("C = 9", all, StringComparison.Ordinal);
        Assert.Contains(solution.Steps, step => step.Title == "Porównanie współczynników" && step.Formulas.Length == 3);
    }

    [Fact]
    public void AQuadraticFactor_GetsBsPlusC()
    {
        Assert.True(CoefficientComparison.TryExplain(R("5/(s*(s^2+2*s+5))"), out Solution? solution, out _));
        string all = string.Join(" | ", solution.Steps.SelectMany(step => step.Formulas).Select(TextFormatter.Format));
        Assert.Contains("(B*s + C)/(s^2 + 2*s + 5)", all, StringComparison.Ordinal);
    }

    [Fact]
    public void TheResidueMethod_ChecksItsCoefficientsByComparison()
    {
        Assert.True(ResidueInverse.TryExplain(R("2/((s+2)*(s-3)^2)"), out Solution? solution, out _));
        Assert.Contains(solution.Steps, step => step.Title == "współczynniki metodą porównania" && step.Verdict == "zgodne z residuami");
    }
}
