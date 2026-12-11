using BlokLab.Engine.Diagrams;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

public class PartialFractionsExplainerTests
{
    private static Solution Explain(string function) => PartialFractionsExplainer.Explain(BlockValues.Parse(function), Symbol.S);

    // Expansions calculated by hand (residues, comparing coefficients).
    [Theory]
    [InlineData("1/(s*(s+1))", "1/s - 1/(s+1)")]
    [InlineData("(s+3)/((s+1)*(s+2))", "2/(s+1) - 1/(s+2)")]
    [InlineData("(s^2+1)/(s*(s+1))", "1 + 1/s - 2/(s+1)")]
    [InlineData("2/(s*(s+1)*(s+2))", "1/s - 2/(s+1) + 1/(s+2)")]
    [InlineData("1/(s^2*(s+1))", "-1/s + 1/s^2 + 1/(s+1)")]
    [InlineData("1/(s*(s^2+1))", "1/s - s/(s^2+1)")]
    [InlineData("1/(s+1)^2", "1/(s+1)^2")]
    [InlineData("1/((s+1)*(s^2+2*s+5))", "(1/4)/(s+1) - ((s+1)/4)/(s^2+2*s+5)")]
    [InlineData("1/(s^2*(s+1)^2)", "-2/s + 1/s^2 + 2/(s+1) + 1/(s+1)^2")]
    [InlineData("3/(s*(s+3))", "1/s - 1/(s+3)")]
    public void Explanation_ChecksTheExpectedExpansion(string function, string expected)
    {
        Solution solution = Explain(function);

        Assert.Contains("sumowanie ułamków", solution.VerifiedBy);
        Assert.Equal(BlockValues.Parse(function), BlockValues.Parse(expected));
        Assert.Equal(BlockValues.Parse(expected), PartialFractionsOf(function));
    }

    private static RationalFunction PartialFractionsOf(string function) =>
        BlokLab.Algebra.Numeric.PartialFractions.Of(BlockValues.Parse(function), Symbol.S).ToRationalFunction();

    [Fact]
    public void SimplePoles_UseCoveringUp()
    {
        Solution solution = Explain("1/(s*(s+1))");

        Assert.Contains(solution.Steps, step => step.RuleId == "laplace.pf.cover-up");
        Assert.DoesNotContain(solution.Steps, step => step.RuleId == "laplace.pf.coefficients");
    }

    [Fact]
    public void RepeatedAndQuadraticFactors_UseComparingCoefficients()
    {
        Assert.Contains(Explain("1/(s^2*(s+1))").Steps, step => step.RuleId == "laplace.pf.coefficients");
        Assert.Contains(Explain("1/(s*(s^2+1))").Steps, step => step.RuleId == "laplace.pf.coefficients");
    }

    [Fact]
    public void ImproperFunction_StartsWithTheWholePart()
    {
        Solution solution = Explain("(s^2+1)/(s*(s+1))");

        Assert.Equal("laplace.pf.whole", solution.Steps[1].RuleId);
    }

    [Fact]
    public void Steps_AreNumberedFromOne()
    {
        Solution solution = Explain("1/((s+1)*(s+2))");

        Assert.Equal(Enumerable.Range(1, solution.Steps.Length), solution.Steps.Select(step => step.Number));
    }
}
