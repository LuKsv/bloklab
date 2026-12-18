using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>A denominator of parameters shared by every part is taken out once, and the parts come in the order used with numbers.</summary>
public sealed class ParamCommonFactorTests
{
    private static OdeSolution Solve(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var parseError), parseError?.Message);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out string? error), error);
        return solution;
    }

    private static string Result(OdeSolution solution) => TextFormatter.Format(solution.Solution.Result);

    private static IReadOnlyList<string> Formulas(OdeSolution solution, string ruleId) =>
        [.. solution.Solution.Steps.Single(s => s.RuleId == ruleId).Formulas.Select(TextFormatter.Format)];

    [Theory]
    [InlineData("x' + a x = sin(ω t)", "x(t) = 1/(a^2 + ω^2)*(ω*e^(-a*t) - ω*cos(ω*t) + a*sin(ω*t))")]
    [InlineData("x' + a x = cos(ω t)", "x(t) = 1/(a^2 + ω^2)*(-a*e^(-a*t) + a*cos(ω*t) + ω*sin(ω*t))")]
    public void TheSharedDenominator_IsTakenOutOnce_InTheResult(string text, string expected)
    {
        OdeSolution solution = Solve(text);

        Assert.Equal(expected, Result(solution));
        Assert.Equal(3, solution.Solution.VerifiedBy.Length);
        string boxed = Formulas(solution, "wynik").Single();
        Assert.Equal(1, Count(boxed, "a^2 + ω^2"));
    }

    [Fact]
    public void TheDecomposition_AndTheInverse_ShowTheFactorOnce()
    {
        OdeSolution solution = Solve("x' + a x = sin(ω t)");

        IReadOnlyList<string> fractions = Formulas(solution, "ulamki");
        Assert.Contains("X(s) = 1/(a^2 + ω^2)*(ω/(s + a) + (-ω*s + a*ω)/(s^2 + ω^2))", fractions);
        IReadOnlyList<string> inverse = Formulas(solution, "tablica");
        Assert.All(inverse, line => Assert.DoesNotContain("a^2 + ω^2", line, StringComparison.Ordinal));
        Assert.Contains("Wspólny czynnik 1/(a² + ω²) zostaje przed nawiasem", SolutionTextWriter.Write(solution.Solution), StringComparison.Ordinal);
    }

    [Fact]
    public void TheParts_ComeInTheOrderUsedWithNumbers_DecayingBeforeOscillating()
    {
        OdeSolution numbers = Solve("x' + 2x = sin(3t)");
        OdeSolution parameters = Solve("x' + a x = sin(ω t)");

        static IEnumerable<string> Shapes(OdeSolution solution) =>
            solution.Result.Select(t => (t.Rate.IsZero ? "" : "e") + t.Shape);
        Assert.Equal(Shapes(numbers), Shapes(parameters));
        Assert.Equal(["e" + TimeShape.Plain, TimeShape.Cosine.ToString(), TimeShape.Sine.ToString()], Shapes(parameters));
    }

    [Theory]
    [InlineData("x' + a x = sin(ω t)")]
    [InlineData("x' + a x = cos(ω t)")]
    [InlineData("x' + a x = e^(-t)")]
    public void TheResult_IsTheSameFunction_ItsTransformIsX(string text)
    {
        OdeSolution solution = Solve(text);

        RationalFunction sum = solution.Result.Aggregate(RationalFunction.Zero, (acc, t) => acc + t.ToLaplace());
        Assert.True(RationalFunction.IsEquivalent(sum, solution.Transform));
    }

    [Theory]
    [InlineData("x' + a x = 1(t)", "x(t) = 1/a - 1/a*e^(-a*t)")]
    [InlineData("x' + 2x = sin(3t)", "x(t) = 3/13*e^(-2*t) - 3/13*cos(3*t) + 2/13*sin(3*t)")]
    public void ASingleParameter_OrNumbers_StayAsTheyWere(string text, string expected) =>
        Assert.Equal(expected, Result(Solve(text)));

    [Fact]
    public void SharedDenominator_NeedsASumAndTwoValues()
    {
        var a = RationalFunction.Of(new Symbol("a"));
        var w = RationalFunction.Of(new Symbol("ω"));
        RationalFunction sum = (a * a) + (w * w);

        Assert.True(ParamValue.SharedDenominator([w / sum, a / sum]) == sum);
        Assert.Null(ParamValue.SharedDenominator([w / sum]));
        Assert.Null(ParamValue.SharedDenominator([RationalFunction.One / a, -RationalFunction.One / a]));
        Assert.Null(ParamValue.SharedDenominator([w / sum, a / (sum + RationalFunction.One)]));
    }

    private static int Count(string text, string part) => (text.Length - text.Replace(part, "", StringComparison.Ordinal).Length) / part.Length;
}
