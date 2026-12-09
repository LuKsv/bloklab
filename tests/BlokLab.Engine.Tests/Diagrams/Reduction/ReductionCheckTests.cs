using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

public class ReductionCheckTests
{
    // A series rule that multiplies wrongly: the new block gets G1 + G2 instead of G1·G2.
    private sealed class BrokenSeriesRule : IReductionRule
    {
        private readonly SeriesRule _inner = new();

        public string Id => "broken-series";

        public string Title => "Zepsute połączenie szeregowe";

        public IEnumerable<RuleMatch> FindMatches(ReductionState state) => _inner.FindMatches(state);

        public ReductionStep Apply(ReductionState state, RuleMatch match)
        {
            ReductionStep step = _inner.Apply(state, match);
            string created = step.Highlights.Added.Single();
            RationalFunction wrong = state.TransferOf(match.ElementIds[0]) + state.TransferOf(match.ElementIds[1]);
            return step with { RuleId = Id, Title = Title, After = step.After.WithTransfer(created, wrong) };
        }
    }

    private static Diagram Chain() => BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> Y\n");

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void BrokenRule_IsDetected_WithItsName(bool exact)
    {
        ReductionOptions options = new() { Rules = [new BrokenSeriesRule()], ExactCheck = exact };

        ReductionCheckException error = Assert.Throws<ReductionCheckException>(() => ReductionEngine.Solve(Chain(), "U", "Y", options));

        Assert.Equal("broken-series", error.RuleId);
        Assert.Contains("Zepsute połączenie szeregowe", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CorrectRules_PassBothChecks(bool exact)
    {
        ReductionResult result = ReductionEngine.Solve(Chain(), "U", "Y", new ReductionOptions { ExactCheck = exact });

        Assert.True(result.IsComplete);
    }

    [Fact]
    public void EveryExampleWithOneInput_PassesTheExactCheck()
    {
        string dir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples");
        foreach (string file in Directory.EnumerateFiles(dir, "*.blok"))
        {
            Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(file));
            if (diagram.Elements.OfType<InputElement>().Count() != 1 || diagram.Elements.OfType<OutputElement>().Count() != 1)
            {
                continue;
            }

            ReductionResult result = ReductionEngine.Solve(diagram, diagram.Elements.OfType<InputElement>().Single().Name, diagram.Elements.OfType<OutputElement>().Single().Name, new ReductionOptions { ExactCheck = true });

            Assert.NotNull(result.Final);
        }
    }

    [Fact]
    public void Options_DefaultsToTheSimpleRules()
    {
        Assert.Null(new ReductionOptions().Rules);
        Assert.Equal(4, ReductionEngine.SimpleRules.Length);
    }
}
