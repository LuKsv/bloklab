using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Diagrams.SignalFlow;

// Δ = 1 − H1 is not identically zero, but H1 = 1 makes it vanish (docs/MATH.md: Δ ≡ 0 → message instead of a result).
public sealed class SingularAfterSubstitutionTests
{
    private static readonly Diagram Diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> P1 -> Y\nP1 -> H1 -> +S1\nH1 = 1\n");

    [Fact]
    public void Substitute_ZeroDenominatorAfterValues_ReturnsNullInsteadOfThrowing()
    {
        RationalFunction symbolic = MasonSolver.Solve(Diagram, "U", "Y").Result!;

        Assert.Null(MasonValueSubstitutor.Substitute(symbolic, Diagram));
    }

    [Fact]
    public void MasonSolver_KeepsSymbolicResult_AndReportsSingularWithValues()
    {
        MasonResult result = MasonSolver.Solve(Diagram, "U", "Y");

        Assert.False(result.IsSingular);
        Assert.NotNull(result.Result);
        Assert.True(result.IsSingularAfterSubstitution);
        Assert.Null(result.ValueSubstitutedResult);
        Assert.Equal(MasonValueSubstitutor.SingularAfterSubstitutionMessage, result.Message);
    }

    [Fact]
    public void RegularDiagram_IsNotSingularAfterSubstitution()
    {
        Diagram regular = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> P1 -> Y\nP1 -> H1 -> +S1\nH1 = 1/2\n");

        MasonResult result = MasonSolver.Solve(regular, "U", "Y");

        Assert.False(result.IsSingularAfterSubstitution);
        Assert.Equal(new RationalFunction(Polynomial.FromTerms([(Monomial.One, new BigRational(2))]), Polynomial.FromTerms([(Monomial.One, BigRational.One)])), result.ValueSubstitutedResult);
    }

    public static TheoryData<string> Methods() => ["mason", "cramer", "substitution"];

    [Theory]
    [MemberData(nameof(Methods))]
    public void Explanations_EndWithSingularMessage(string method)
    {
        Solution solution = method switch
        {
            "mason" => MasonExplainer.Explain(Diagram, MasonSolver.Solve(Diagram, "U", "Y")),
            "cramer" => CramerExplainer.Explain(Diagram, "U", "Y"),
            _ => SubstitutionSolver.Solve(Diagram, "U", "Y"),
        };

        Assert.Equal("Układ osobliwy", TextFormatter.Format(solution.Result));
        Assert.Contains(MasonValueSubstitutor.SingularAfterSubstitutionMessage, solution.Warnings);
    }

    [Fact]
    public void CrossCheck_StillAgreesOnTheSymbolicResult()
    {
        CrossCheck.Verify(Diagram);
    }
}
