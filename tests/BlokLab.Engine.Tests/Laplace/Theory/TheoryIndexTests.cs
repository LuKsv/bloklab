using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Theory;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace.Theory;

/// <summary>Every kind of step has a chapter of the compendium, and the search finds chapters by words (LDZ-034).</summary>
public sealed class TheoryIndexTests
{
    private static IEnumerable<SolutionStep> Originals(params string[] functions) => functions.SelectMany(text =>
    {
        Assert.True(TaskSFunctionParser.TryParse(text, out SFunctionTask? task, out _), text);
        Assert.True(OriginalExplainer.TryExplain(task, out Solution? solution, out string? message), message);
        return solution.Steps;
    });

    private static IEnumerable<SolutionStep> Equations(params string[] tasks) => tasks.SelectMany(text =>
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out _), text);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out string? error), error);
        return solution.Solution.Steps;
    });

    [Fact]
    public void EveryKindOfStep_HasAChapter()
    {
        SolutionStep[] steps =
        [
            .. Originals("F(s) = 2/(s^2(3s+1))", "(s+4)/(s^2+4*s+13)", "1/(s(s+1))", "e^(-2s)/(s+1)", "(s^2+1)/(s+2)", "1/(s^2-4)", "4/((s+1)^3)"),
            .. Equations("½(z' + z) = e^(-t), z(0+) = 2", "3x' + e^(-t) + x = 4, x(0+) = 1", "v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4", "y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0"),
        ];

        Assert.All(steps, step =>
        {
            Assert.True(TheoryIndex.TryFindSection(step, out string section), $"{step.RuleId}: {step.Title}");
            Assert.Equal(section, LaplaceTheory.Section(section).Id);
        });
    }

    [Theory]
    [InlineData("W5", "derivative")]
    [InlineData("laplace.residues.multiple", "residues")]
    [InlineData("laplace.table.square", "completing-square")]
    [InlineData("laplace.table.match", "table")]
    [InlineData("laplace.convolution.integral", "convolution")]
    public void AStep_LinksToItsChapter(string rule, string expected)
    {
        Assert.True(TheoryIndex.TryFindSection(rule, out string section));
        Assert.Equal(expected, section);
    }

    [Fact]
    public void AnUnknownRule_HasNoChapter() => Assert.False(TheoryIndex.TryFindSection("mason.loops", out _));

    [Theory]
    [InlineData("residuum", "residues")]
    [InlineData("splot", "convolution")]
    [InlineData("pochodna", "derivative")]
    public void TheSearch_FindsTheChapter(string query, string expected) =>
        Assert.Contains(expected, TheoryIndex.Search(query).Select(section => section.Id));

    [Fact]
    public void AnEmptySearch_GivesEveryChapter() => Assert.Equal(LaplaceTheory.Sections.Length, TheoryIndex.Search("  ").Length);
}
