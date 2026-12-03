using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Tests.Diagrams.SignalFlow;

public sealed class LoopFinderTests
{
    [Theory]
    [InlineData("07-*", 3)]
    [InlineData("04-*", 2)]
    public void Find_Examples_ReturnsExpectedLoopCount(string pattern, int expectedCount)
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        string example = Directory.EnumerateFiles(examples, pattern + ".blok").Single();
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(example));
        InputElement input = Assert.IsType<InputElement>(diagram.FindByName("U"));
        OutputElement output = Assert.IsType<OutputElement>(diagram.FindByName("Y"));
        SignalFlowGraph graph = DiagramToGraph.Build(diagram, input.Name, output.Name);

        ImmutableArray<SignalFlowLoop> loops = LoopFinder.Find(graph);

        Assert.Equal(expectedCount, loops.Length);
        Assert.All(loops, loop => Assert.Equal(loop.NodeIds.Length, loop.Branches.Length));
        Assert.All(loops, loop => Assert.Equal(loop.NodeIds.Distinct(StringComparer.Ordinal).Count(), loop.NodeIds.Length));
        Assert.Equal(loops.Length, loops.Select(loop => string.Join("/", loop.Branches.Select(branch => branch.Id))).Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Find_CompleteDirectedGraphWithFiveNodes_Returns84Cycles()
    {
        SignalFlowNode[] nodes = Enumerable.Range(0, 5)
            .Select(index => new SignalFlowNode($"n{index}", $"N{index}", SignalFlowNodeKind.Internal, null))
            .ToArray();
        SignalFlowBranch[] branches = nodes
            .SelectMany(from => nodes.Where(to => to.Id != from.Id)
                .Select(to => new SignalFlowBranch($"{from.Id}-{to.Id}", from.Id, to.Id, Monomial.One)))
            .ToArray();
        SignalFlowGraph graph = new(nodes, branches);

        ImmutableArray<SignalFlowLoop> loops = LoopFinder.Find(graph);

        Assert.Equal(84, loops.Length);
    }

    [Fact]
    public void Find_ParallelAndSelfLoopBranchesRemainDistinct()
    {
        SignalFlowGraph graph = new(
            [new("a", "A", SignalFlowNodeKind.Internal, null), new("b", "B", SignalFlowNodeKind.Internal, null)],
            [
                new("ab1", "a", "b", Monomial.Of(new Symbol("G1"))),
                new("ab2", "a", "b", Monomial.Of(new Symbol("G2"))),
                new("ba", "b", "a", Monomial.One, Sign.Minus),
                new("aa", "a", "a", Monomial.Of(new Symbol("H1"))),
            ]);

        ImmutableArray<SignalFlowLoop> loops = LoopFinder.Find(graph);

        Assert.Equal(3, loops.Length);
        Assert.Equal(3, loops.Select(loop => string.Join("/", loop.Branches.Select(branch => branch.Id))).Distinct(StringComparer.Ordinal).Count());
        Assert.Contains(loops, loop => loop.Branches.Length == 1 && loop.Branches[0].Id == "aa");
        Assert.Equal(2, loops.Count(loop => loop.Branches.Length == 2));
        Assert.All(loops.Where(loop => loop.Branches.Length == 2), loop => Assert.Equal(Sign.Minus, loop.Sign));
    }

    [Fact]
    public void Find_ReportsLimitOnlyWhenAnAdditionalLoopExists()
    {
        SignalFlowGraph graph = new(
            [new("a", "A", SignalFlowNodeKind.Internal, null), new("b", "B", SignalFlowNodeKind.Internal, null)],
            [new("aa", "a", "a", Monomial.One), new("bb", "b", "b", Monomial.One)]);

        DiagramException exception = Assert.Throws<DiagramException>(() => LoopFinder.Find(graph, maxLoops: 1));

        Assert.Contains("limit 1", exception.Message);
        Assert.Single(LoopFinder.Find(new SignalFlowGraph(graph.Nodes.Take(1), graph.Branches.Take(1)), maxLoops: 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => LoopFinder.Find(graph, maxLoops: 0));
    }
}
