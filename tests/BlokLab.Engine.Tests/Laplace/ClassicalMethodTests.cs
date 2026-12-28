using System.Collections.Immutable;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>The classical method (LRR-009) gives exactly the result of the operator method.</summary>
public sealed class ClassicalMethodTests
{
    private static (OdeTask Task, OdeSolution Solution) Solve(string text, DetailLevel level = DetailLevel.Normal)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), error?.Message);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), [], level, out OdeSolution? solution, out string? message), message);
        return (task, solution);
    }

    private static bool Same(ImmutableArray<ParamTimeTerm> a, ImmutableArray<ParamTimeTerm> b) =>
        TimeCalculus.Combine(a.Concat(b.Select(t => t.WithCoefficient(-t.Coefficient)))).All(t => Surds.Reduce(t.Coefficient).IsZero);

    [Theory]
    [MemberData(nameof(SubstitutionCheckTests.Equations), MemberType = typeof(SubstitutionCheckTests))]
    public void TheClassicalMethod_AgreesWithTheOperatorMethod(string text)
    {
        (OdeTask task, OdeSolution solution) = Solve(text);

        Assert.True(OdeClassical.TrySolve(task.Equation, task.ConditionsOrZero(), 1, out ImmutableArray<ParamTimeTerm> classical, out _, out string? error), $"{text}: {error}");
        Assert.True(Same(classical, solution.Result), $"{text}: {TextFormatter.Format(TimeDisplay.Sum(classical))} vs {TextFormatter.Format(TimeDisplay.Sum(solution.Result))}");
    }

    [Fact]
    public void Resonance_MultipliesTheTrialByT()
    {
        (OdeTask task, _) = Solve("x'' + 4x = sin(2t), x(0) = 0, x'(0) = 0");

        Assert.True(OdeClassical.TrySolve(task.Equation, task.ConditionsOrZero(), 1, out _, out SolutionStep? step, out _));
        Assert.Contains("rezonansie", step.Body.ToPlainText(), StringComparison.Ordinal);
        Assert.Contains(step.Formulas.Select(TextFormatter.Format), line => line.StartsWith("x_p(t) = A", StringComparison.Ordinal) && line.Contains("t*cos(2*t)", StringComparison.Ordinal));
    }

    [Fact]
    public void TheDetailedSolution_ShowsTheClassicalStep_AndTheBadgeNamesIt()
    {
        const string Text = "v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4";
        Solution detailed = Solve(Text, DetailLevel.Detailed).Solution.Solution;
        Solution normal = Solve(Text).Solution.Solution;

        SolutionStep classical = detailed.Steps.Single(step => step.RuleId == "sprawdzenie.klasyczna");
        Assert.Equal("zgodne z metodą operatorową", classical.Verdict);
        Assert.Contains("metoda klasyczna", detailed.VerifiedBy);
        Assert.Contains("symulacja numeryczna, różnica < 10⁻⁸", detailed.VerifiedBy);
        Assert.DoesNotContain("symulacja numeryczna, różnica < 10⁻⁸", normal.VerifiedBy);
        Assert.DoesNotContain(normal.Steps, step => step.RuleId == "sprawdzenie.klasyczna");
        Assert.Contains(classical.Formulas.Select(TextFormatter.Format), line => line.Contains("λ = -2 (dwukrotny)", StringComparison.Ordinal));
    }
}
