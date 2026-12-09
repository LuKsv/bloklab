using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

public class ReductionSolutionTests
{
    private static readonly string Examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));

    private static Diagram Example(string number) => BlokScriptParser.Parse(File.ReadAllText(Directory.EnumerateFiles(Examples, $"{number}-*.blok").Single()));

    [Fact]
    public void Example14_GivesFourSolutions_EachConfirmedByMason()
    {
        Diagram diagram = Example("14");

        var solutions = ReductionSolution.BuildAll(diagram, new ReductionOptions { ExactCheck = true });

        Assert.Equal(4, solutions.Length);
        Assert.All(solutions, solution =>
        {
            Assert.Equal(ReductionSolution.Method, solution.Method);
            Assert.Equal(["Wzór Masona"], solution.VerifiedBy);
            Assert.Empty(solution.Warnings);
            Assert.Equal(ReductionSolution.StartRuleId, solution.Steps[0].RuleId);
            Assert.Equal(Enumerable.Range(1, solution.Steps.Length), solution.Steps.Select(s => s.Number));
            Assert.All(solution.Steps, step => Assert.IsType<Diagram>(step.Snapshot));
        });
        Assert.Equal(
            new[] { "Y/U", "Y/Z", "E/U", "E/Z" }.Order(),
            solutions.Select(s => UnicodeFormatter.Format(s.Result)[..3]).Order());
    }

    [Fact]
    public void Steps_CarryTheDiagramAfterEachRuleAndItsHighlights()
    {
        Diagram diagram = Example("07");
        var pair = diagram.Expectations[0];

        Solution solution = ReductionSolution.Build(diagram, pair.InputName, pair.OutputName, new ReductionOptions { ExactCheck = true });

        Assert.Same(diagram, solution.Steps[0].Snapshot);
        Assert.Contains(solution.Steps.Skip(1), step => step.Highlights.Added.Length > 0);
        Assert.Contains(solution.Steps, s => s.RuleId == "feedback");
    }

    [Fact]
    public void MasonFallback_IsReportedAsAWarning()
    {
        Diagram diagram = Example("07");
        var pair = diagram.Expectations[0];

        Solution solution = ReductionSolution.Build(diagram, pair.InputName, pair.OutputName, new ReductionOptions { MaxMoves = 0, MaxStates = 0, ExactCheck = true });

        Assert.Equal([ReductionResult.FallbackMessage], solution.Warnings);
    }
}
