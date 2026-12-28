using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// The explainer of a differential equation (LRR-019): the blocks in the order of docs/STYL.md §2, the badge of the three
/// methods and the levels of detail; tasks 3–6 and the equations of the substitution check.
/// </summary>
public sealed class OdeExplainerTests
{
    private static readonly OdeBlock[] AllBlocks =
    [
        OdeBlock.Given, OdeBlock.Elements, OdeBlock.EquationInS, OdeBlock.Transform, OdeBlock.Fractions,
        OdeBlock.Inverse, OdeBlock.Result, OdeBlock.Notes, OdeBlock.Check,
    ];

    private static OdeSolution Explain(string text, DetailLevel level = DetailLevel.Detailed)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), error?.Message);
        Assert.True(OdeExplainer.TryExplain(task, level, out OdeSolution? solution, out string? message), message);
        return solution;
    }

    private static OdeBlock[] Distinct(IReadOnlyList<OdeBlock> blocks) =>
        [.. blocks.Where((block, i) => i == 0 || blocks[i - 1] != block)];

    // Results by hand: z′ + z = 2e^(−t) → z = 2e^(−t) + 2te^(−t); 3x′ + x = 4 − e^(−t) → x = 4 − 7/2·e^(−t/3) + 1/2·e^(−t);
    // v = 2e^(−2t) + 8te^(−2t) (docs/STYL.md §2); y = e^(−2t)(cos 3t + ⅔ sin 3t).
    [Theory]
    [InlineData("1/2(dz/dt + z) = e^(-t), z(0+) = 2", "z(t) = 2*e^(-t)*(1 + t)")]
    [InlineData("3x' + e^(-t) + x = 4, x(0+) = 1", "x(t) = 4 - 7/2*e^(-t/3) + 1/2*e^(-t)")]
    [InlineData("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4", "v(t) = 2*e^(-2*t)*(1 + 4*t)")]
    [InlineData("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0", "y(t) = e^(-2*t)*(cos(3*t) + 2/3*sin(3*t))")]
    public void Tasks3To6_HaveTheBlocksInTheOrderOfTheClasses(string text, string expected)
    {
        OdeSolution solution = Explain(text);

        Assert.Equal(AllBlocks, Distinct(OdeExplainer.Blocks(solution.Solution.Steps)));
        Assert.Equal(expected, TextFormatter.Format(solution.Solution.Result));
        Assert.Equal(Enumerable.Range(1, solution.Solution.Steps.Length), solution.Solution.Steps.Select(s => s.Number));
        Assert.Equal(["Dane", "Rozpiszemy każdy element po kolei", "Równanie w s", "X(s)", "Proste części", "Transformata odwrotna", "Wynik", "Uwagi", "Sprawdzenie"], AllBlocks.Select(OdeExplainer.NameOf));
    }

    [Theory]
    [InlineData(DetailLevel.Brief)]
    [InlineData(DetailLevel.Normal)]
    [InlineData(DetailLevel.Detailed)]
    public void TheBadge_HasTheThreeMethods_AtEveryLevel(DetailLevel level)
    {
        OdeSolution solution = Explain("v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4", level);

        Assert.Contains("podstawienie do równania", solution.Solution.VerifiedBy);
        Assert.Contains("metoda klasyczna", solution.Solution.VerifiedBy);
        Assert.Contains(solution.Solution.VerifiedBy, method => method.StartsWith("symulacja numeryczna", StringComparison.Ordinal));
    }

    [Fact]
    public void TheLevels_ShowFewerSteps_AndTheSameResult()
    {
        const string Text = "y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0";
        OdeSolution brief = Explain(Text, DetailLevel.Brief);
        OdeSolution normal = Explain(Text, DetailLevel.Normal);
        OdeSolution detailed = Explain(Text, DetailLevel.Detailed);

        Assert.True(brief.Solution.Steps.Length <= normal.Solution.Steps.Length);
        Assert.True(normal.Solution.Steps.Length < detailed.Solution.Steps.Length);
        Assert.DoesNotContain(brief.Solution.Steps, s => s.Kind == StepKind.Check);
        Assert.DoesNotContain(normal.Solution.Steps, s => s.Kind == StepKind.Notes);
        Assert.Equal(TextFormatter.Format(detailed.Solution.Result), TextFormatter.Format(brief.Solution.Result));
        Assert.Contains(detailed.Solution.Steps, s => s.RuleId == OdeCharacter.RuleId);
    }

    [Theory]
    [MemberData(nameof(SubstitutionCheckTests.Equations), MemberType = typeof(SubstitutionCheckTests))]
    public void EveryEquation_IsExplained_InOrder_WithTheResultOfTheSolver(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out _));
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? plain, out _));

        OdeSolution solution = Explain(text);
        IReadOnlyList<OdeBlock> blocks = OdeExplainer.Blocks(solution.Solution.Steps);

        Assert.Equal([.. blocks.Order()], blocks);
        Assert.Equal(OdeBlock.Check, blocks[^1]);
        Assert.Equal(TextFormatter.Format(plain.Solution.Result), TextFormatter.Format(solution.Solution.Result));
    }
}
