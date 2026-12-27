using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>„Rozpiszemy każdy element po kolei” (LRR-003): one line per term, as in docs/STYL.md §2, for tasks 3–6.</summary>
public sealed class ElementsStepTests
{
    private static SolutionStep Elements(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), error?.Message);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out string? message), message);
        return solution.Solution.Steps.Single(step => step.Title == "Rozpiszemy każdy element po kolei");
    }

    private static string[] Lines(SolutionStep step) => [.. step.Formulas.Select(UnicodeFormatter.Format)];

    [Fact]
    public void Task3_FirstDerivative_Unknown_AndTheForcing()
    {
        string[] lines = Lines(Elements("1/2(dz/dt + z) = e^(-t), z(0+) = 2"));

        Assert.Contains(lines, line => line.Contains("sZ(s) − z(0⁺) = sZ(s) − 2", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains("= Z(s)", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains("1/(s + 1)", StringComparison.Ordinal) && line.Contains("(T", StringComparison.Ordinal));
    }

    [Fact]
    public void Task4_EveryForcingTerm_HasItsTablePosition()
    {
        string[] lines = Lines(Elements("3x' + e^(-t) + x = 4, x(0+) = 1"));

        Assert.Contains(lines, line => line.Contains("4/s", StringComparison.Ordinal) && line.EndsWith(')'));
        Assert.Contains(lines, line => line.Contains("1/(s + 1)", StringComparison.Ordinal) && line.EndsWith(')'));
        Assert.Contains(lines, line => line.Contains("sX(s) − x(0⁺) = sX(s) − 1", StringComparison.Ordinal));
    }

    [Fact]
    public void Task5_SecondDerivative_GeneralSubstitutedResult()
    {
        string[] lines = Lines(Elements("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4"));

        Assert.Contains(lines, line => line.Contains("s²V(s) − sv(0⁺) − v′(0⁺) = s²V(s) − 2s − 4", StringComparison.Ordinal));
        Assert.Equal(3, lines.Length);
    }

    [Fact]
    public void Task6_TheSubstitutedValues_AreHighlighted()
    {
        SolutionStep step = Elements("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0");

        Assert.Contains(Lines(step), line => line.Contains("= s²Y(s) − s", StringComparison.Ordinal));
        Assert.Contains(step.Formulas, formula => Contains(formula, node => node is MathNode.Highlight { Kind: HighlightKind.New }));
    }

    private static bool Contains(MathNode node, Func<MathNode, bool> test) => test(node) || node switch
    {
        MathNode.Equation e => e.Sides.Any(side => Contains(side, test)),
        MathNode.Sum s => s.Terms.Any(term => Contains(term.Node, test)),
        MathNode.Product p => p.Factors.Any(factor => Contains(factor, test)),
        MathNode.Row r => r.Items.Any(item => Contains(item, test)),
        MathNode.Group g => Contains(g.Inner, test),
        MathNode.Highlight h => Contains(h.Inner, test),
        _ => false,
    };
}
