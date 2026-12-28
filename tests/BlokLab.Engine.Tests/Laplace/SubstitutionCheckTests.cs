using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>The full check (LRR-008): the result put into the equation is an identity for every t; a broken result is caught.</summary>
public sealed class SubstitutionCheckTests
{
    // Orders 1–4, zero and nonzero conditions, steps, exponentials, sines, resonance, parameters.
    public static TheoryData<string> Equations =>
    [
        "½(z' + z) = e^(-t), z(0+) = 2",
        "3x' + e^(-t) + x = 4, x(0+) = 1",
        "v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4",
        "y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0",
        "x'' + 3x' + 2x = 1(t), x(0) = 0, x'(0) = 0",
        "x''' + 6x'' + 11x' + 6x = 6, x(0) = 0, x'(0) = 0, x''(0) = 0",
        "x'' + 3x' + 2x = e^(-3t)cos(2t), x(0) = 0, x'(0) = 1",
        "x'' + 4x = sin(2t), x(0) = 0, x'(0) = 0",
        "x'' + x = cos(t), x(0) = 1, x'(0) = 0",
        "x'''' - x = 0, x(0) = 1, x'(0) = 0, x''(0) = 0, x'''(0) = 0",
        "x' + 2x = t, x(0) = 1",
        "x'' - x = e^t, x(0) = 0, x'(0) = 0",
        "x'' + 2x' + x = t e^(-t), x(0) = 1, x'(0) = -1",
        "L i' + R i = E, i(0) = 0",
        "T y' + y = K 1(t), y(0) = 0",
        "x'' + ω^2 x = 0, x(0) = A, x'(0) = 0",
    ];

    private static (OdeTask Task, OdeSolution Solution) Solve(string text, DetailLevel level = DetailLevel.Normal)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), error?.Message);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), [], level, out OdeSolution? solution, out string? message), message);
        return (task, solution);
    }

    [Theory]
    [MemberData(nameof(Equations))]
    public void EveryResult_IsAnIdentity(string text)
    {
        (OdeTask task, OdeSolution solution) = Solve(text);

        Assert.True(OdeSubstitution.Holds(task.Equation, solution.Result), text);
        Assert.Contains("podstawienie do równania", solution.Solution.VerifiedBy);
    }

    [Theory]
    [MemberData(nameof(Equations))]
    public void ABrokenResult_IsCaught(string text)
    {
        (OdeTask task, OdeSolution solution) = Solve(text);
        // e^(7t) solves none of these homogeneous equations, so adding it breaks the identity (a homogeneous mode would not).
        ParamTimeTerm[] broken = [.. solution.Result, new ParamTimeTerm(RationalFunction.One, 0, RationalFunction.Constant(new BigRational(7)))];

        Assert.False(OdeSubstitution.Holds(task.Equation, broken), text);
        Assert.StartsWith("niezgodne", OdeSubstitution.Step(1, task.Equation, broken).Verdict, StringComparison.Ordinal);
    }

    [Fact]
    public void TheFullStep_IsOnlyInTheDetailedLevel()
    {
        const string Text = "v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4";
        SolutionStep[] detailed = [.. Solve(Text, DetailLevel.Detailed).Solution.Solution.Steps];
        SolutionStep[] normal = [.. Solve(Text).Solution.Solution.Steps];

        SolutionStep full = detailed.Single(step => step.RuleId == "sprawdzenie.rownanie");
        Assert.DoesNotContain(normal, step => step.RuleId == "sprawdzenie.rownanie");
        Assert.Equal(normal.Length + 1, detailed.Count(step => step.RuleId is not "sprawdzenie.klasyczna" and not OdeCharacter.RuleId));
        Assert.Equal("zgodne z równaniem dla każdego t > 0", full.Verdict);
        Assert.Contains(full.Formulas.Select(TextFormatter.Format), line => line.StartsWith("v''(t) + 4*v'(t) + 4*v(t) = (", StringComparison.Ordinal));
    }
}
