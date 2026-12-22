using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace.Inverse;

/// <summary>Complex poles by complex residues, the same result as completing the square (LTR-015).</summary>
public sealed class ComplexResidueTests
{
    private static RationalFunction R(string text) => BlockValues.Parse(text);

    public static TheoryData<string> Functions() =>
    [
        "(s+4)/(s^2+4*s+13)", "1/(s^2+2*s+3)", "(s+1)/(s^2+2)", "5/(s*(s^2+2*s+5))", "1/(s^2+1)",
        "s/(s^2+9)", "(2*s+3)/(s^2+2*s+10)", "1/((s+1)*(s^2+1))", "s/((s+1)*(s^2+3))", "(s^2+2*s+3)/((s^2+1)*(s^2+4))",
        "(s-1)/((s+2)*(s^2+2*s+2))", "3/(s^2+6*s+18)", "(s+2)/(s*(s^2+4))", "1/(s^4+4)", "(s^2+1)/(s*(s^2+s+1))",
    ];

    [Theory]
    [MemberData(nameof(Functions))]
    public void ComplexResidues_GiveTheResultOfCompletingTheSquare(string text)
    {
        Assert.True(ResidueInverse.TryExplain(R(text), out Solution? residues, out string? message), message);
        Assert.True(CompletingSquare.TryExplain(R(text), out Solution? square, out message), message);
        Assert.True(ResidueInverse.TrySolve(R(text), out _, out _, out TimeExpr? original, out _));
        Assert.Equal(TextFormatter.Format(square.Result), TextFormatter.Format(residues.Result));
        Assert.Contains(residues.Steps, step => step.RuleId == "laplace.residues.complex");
        Assert.False(original.IsZero);
    }

    [Fact]
    public void Task6_ShowsTheComplexResidue_AndTwiceTheRealPart()
    {
        Assert.True(ResidueInverse.TryExplain(R("(s+4)/(s^2+4*s+13)"), out Solution? solution, out _));
        SolutionStep step = solution.Steps.Single(s => s.RuleId == "laplace.residues.complex");
        Assert.Contains("K = 1/2 − j/3", step.Body.ToPlainText(), StringComparison.Ordinal);
        Assert.StartsWith("2·Re", TextFormatter.Format(step.Formulas[1]), StringComparison.Ordinal);
        Assert.Contains(solution.Steps, s => s.RuleId == "laplace.residues.conjugate");
    }
}
