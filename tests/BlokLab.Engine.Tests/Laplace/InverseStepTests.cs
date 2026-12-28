using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>The inverse transform of each part and the result in a box (LRR-006): tasks 3–6 give the results of docs/STYL.md §4.</summary>
public sealed class InverseStepTests
{
    private static OdeSolution Solve(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), error?.Message);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out string? message), message);
        return solution;
    }

    [Theory]
    [InlineData("1/2(dz/dt + z) = e^(-t), z(0+) = 2", "2e^(-t)(t + 1)")]
    [InlineData("3x' + e^(-t) + x = 4, x(0+) = 1", "4 - (7/2)e^(-t/3) + (1/2)e^(-t)")]
    [InlineData("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4", "2e^(-2t)(1 + 4t)")]
    [InlineData("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0", "e^(-2t)(cos(3t) + (2/3)sin(3t))")]
    public void Tasks3To6_GiveTheResultsOfTheSet(string text, string expected)
    {
        OdeSolution solution = Solve(text);
        Assert.True(TimeExprParser.TryParse(expected, out TimeExpr? function, out var error), error?.Message);
        Assert.True(PropertyTransform.TryTransform(function, out DelayedImage? image));

        Assert.True((image.Function - solution.Transform).IsZero, $"{text}: {UnicodeFormatter.Format(solution.Solution.Result)}");
    }

    [Theory]
    [InlineData("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4", "T6")]
    [InlineData("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0", "T10")]
    [InlineData("3x' + e^(-t) + x = 4, x(0+) = 1", "T2")]
    public void EveryPart_IsInvertedFromTheTable_WithItsPosition(string text, string position)
    {
        SolutionStep inverse = Solve(text).Solution.Steps.Single(step => step.Title == "Transformata odwrotna każdej części");

        Assert.Contains(position, inverse.Body.ToPlainText(), StringComparison.Ordinal);
        Assert.All(inverse.Formulas, formula => Assert.StartsWith("ℒ⁻¹", UnicodeFormatter.Format(formula), StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("1/2(dz/dt + z) = e^(-t), z(0+) = 2")]
    [InlineData("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4")]
    public void TheResult_IsExpandedAndFolded_InABox(string text)
    {
        SolutionStep result = Solve(text).Solution.Steps.Single(step => step.Title == "Wynik");
        var equation = Assert.IsType<MathNode.Equation>(result.Formulas[0]);

        Assert.Equal(3, equation.Sides.Count);
        Assert.IsType<MathNode.Boxed>(equation.Sides[^1]);
    }
}
