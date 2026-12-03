using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Tests.Diagrams.SignalFlow;

public sealed class NonTouchingLoopSetFinderTests
{
    [Fact]
    public void Find_Example04_ReturnsOneNonTouchingPair()
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        string example = Directory.EnumerateFiles(examples, "04-*.blok").Single();
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(example));
        InputElement input = Assert.IsType<InputElement>(diagram.FindByName("U"));
        OutputElement output = Assert.IsType<OutputElement>(diagram.FindByName("Y"));
        SignalFlowGraph graph = DiagramToGraph.Build(diagram, input.Name, output.Name);

        ImmutableArray<SignalFlowLoop> loops = LoopFinder.Find(graph);
        ImmutableArray<ImmutableArray<SignalFlowLoop>> sets = NonTouchingLoopSetFinder.Find(loops);

        ImmutableArray<SignalFlowLoop> pair = Assert.Single(sets);
        Assert.Equal(2, pair.Length);
    }

    [Fact]
    public void Find_ThreeIndependentLoops_ReturnsThreePairsAndOneTripleInStableOrder()
    {
        SignalFlowLoop[] loops =
        [
            MakeLoop("a", "b"),
            MakeLoop("c", "d"),
            MakeLoop("e", "f"),
        ];

        ImmutableArray<ImmutableArray<SignalFlowLoop>> sets = NonTouchingLoopSetFinder.Find(loops);

        Assert.Equal(4, sets.Length);
        Assert.Equal([2, 3, 2, 2], sets.Select(set => set.Length));
        Assert.Equal(3, sets.Count(set => set.Length == 2));
        Assert.Single(sets, set => set.Length == 3);
        Assert.Equal([loops[0], loops[1]], sets[0]);
        Assert.Equal(loops, sets[1]);
        Assert.Equal([loops[0], loops[2]], sets[2]);
        Assert.Equal([loops[1], loops[2]], sets[3]);
    }

    [Fact]
    public void Find_RejectsPairsThatShareAnyNode()
    {
        SignalFlowLoop[] loops =
        [
            MakeLoop("a", "b"),
            MakeLoop("b", "c"),
            MakeLoop("d", "e"),
        ];

        ImmutableArray<ImmutableArray<SignalFlowLoop>> sets = NonTouchingLoopSetFinder.Find(loops);

        Assert.Equal(2, sets.Length);
        Assert.All(sets, set => Assert.Equal(2, set.Length));
        Assert.Contains(sets, set => set.SequenceEqual([loops[0], loops[2]]));
        Assert.Contains(sets, set => set.SequenceEqual([loops[1], loops[2]]));
    }

    [Fact]
    public void Find_UsesMasksWiderThan64Nodes()
    {
        SignalFlowLoop[] loops =
        [
            MakeLoop("n0", "n1"),
            MakeLoop("n70", "n71"),
        ];

        ImmutableArray<ImmutableArray<SignalFlowLoop>> sets = NonTouchingLoopSetFinder.Find(loops);

        Assert.Single(sets);
        Assert.Equal(loops, sets[0]);
    }

    private static SignalFlowLoop MakeLoop(params string[] nodeIds)
    {
        ImmutableArray<SignalFlowBranch> branches = [.. nodeIds.Select((nodeId, index) =>
            new SignalFlowBranch($"{nodeId}-{nodeIds[(index + 1) % nodeIds.Length]}", nodeId, nodeIds[(index + 1) % nodeIds.Length], Monomial.One))];
        return new SignalFlowLoop([.. nodeIds], branches, Monomial.One, Sign.Plus);
    }
}
