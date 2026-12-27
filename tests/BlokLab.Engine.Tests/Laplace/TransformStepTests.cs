using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>The equation in s put in order, X(s) taken out and the division as a chain (LRR-004), for tasks 3–6.</summary>
public sealed class TransformStepTests
{
    private static string[] Lines(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), error?.Message);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out string? message), message);
        SolutionStep step = solution.Solution.Steps.Single(step => step.Title.StartsWith("Wyznaczamy", StringComparison.Ordinal));
        return [.. step.Formulas.Select(UnicodeFormatter.Format)];
    }

    [Theory]
    [InlineData("1/2(dz/dt + z) = e^(-t), z(0+) = 2", "sZ(s) + Z(s) = 2/(s + 1) + 2", "Z(s)(s + 1) = 2/(s + 1) + 2", "Z(s) = (2/(s + 1) + 2)/(s + 1) = (2s + 4)/(s + 1)²")]
    [InlineData("3x' + e^(-t) + x = 4, x(0+) = 1", "3sX(s) + X(s) = 4/s − 1/(s + 1) + 3", "X(s)(3s + 1) = 4/s − 1/(s + 1) + 3", "X(s) = (4/s − 1/(s + 1) + 3)/(3s + 1) = (3s² + 6s + 4)/(s(3s + 1)(s + 1))")]
    [InlineData("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4", "s²V(s) + 4sV(s) + 4V(s) = 2s + 12", "V(s)(s² + 4s + 4) = 2s + 12", "V(s) = (2s + 12)/(s² + 4s + 4) = (2s + 12)/(s + 2)²")]
    [InlineData("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0", "s²Y(s) + 4sY(s) + 13Y(s) = s + 4", "Y(s)(s² + 4s + 13) = s + 4", "Y(s) = (s + 4)/(s² + 4s + 13)")]
    public void OrderFactorDivide_AsAChain(string text, string ordered, string factored, string divided) =>
        Assert.Equal([ordered, factored, divided], Lines(text));
}
