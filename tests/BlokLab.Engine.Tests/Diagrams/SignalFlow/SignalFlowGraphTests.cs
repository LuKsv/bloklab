using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Tests.Diagrams.SignalFlow;

public sealed class SignalFlowGraphTests
{
    private static readonly Symbol G1 = new("G1");
    private static readonly Symbol H1 = new("H1");

    [Fact]
    public void Constructor_PreservesNodeBranchAndAdjacencyOrder()
    {
        SignalFlowNode input = new("u", "U", SignalFlowNodeKind.Source, new InputElement("u", "U", new GridPoint(0, 0)));
        SignalFlowNode first = new("x", "X", SignalFlowNodeKind.Internal, null);
        SignalFlowNode output = new("y", "Y", SignalFlowNodeKind.Sink, new OutputElement("y", "Y", new GridPoint(2, 0)));
        SignalFlowBranch toOutput = new("b2", "x", "y", Monomial.Of(H1));
        SignalFlowBranch toInternal = new("b1", "u", "x", Monomial.Of(G1), Sign.Minus);
        SignalFlowBranch[] branches = [toOutput, toInternal];

        SignalFlowGraph graph = new([input, first, output], branches);
        branches[0] = toInternal;

        Assert.Equal([input, first, output], graph.Nodes);
        Assert.Equal([toOutput, toInternal], graph.Branches);
        Assert.Equal([toOutput], graph.OutgoingBranches("x"));
        Assert.Equal([toInternal], graph.IncomingBranches("x"));
        Assert.Equal(Sign.Minus, graph.Branches[1].Sign);
        Assert.Equal(Monomial.Of(G1), graph.Branches[1].Gain);
    }

    [Fact]
    public void Constructor_PreservesRelativeOrderOfAdjacentBranches()
    {
        SignalFlowBranch first = new("b1", "u", "x", Monomial.Of(G1));
        SignalFlowBranch second = new("b2", "u", "y", Monomial.Of(H1));

        SignalFlowGraph graph = new(
            [new("u", "U", SignalFlowNodeKind.Source, null), new("x", "X", SignalFlowNodeKind.Sink, null), new("y", "Y", SignalFlowNodeKind.Sink, null)],
            [first, second]);

        Assert.Equal([first, second], graph.OutgoingBranches("u"));
        Assert.Empty(graph.IncomingBranches("u"));
    }

    [Fact]
    public void Constructor_RejectsDuplicateIdentifiersAndMissingEndpoints()
    {
        SignalFlowNode source = new("u", "U", SignalFlowNodeKind.Source, null);

        Assert.Throws<ArgumentException>(() => new SignalFlowGraph([source, source], []));
        Assert.Throws<ArgumentException>(() => new SignalFlowGraph([source], [new("b", "u", "missing", Monomial.One)]));
        Assert.Throws<ArgumentException>(() => new SignalFlowGraph([source], [new("b", "u", "u", Monomial.One), new("b", "u", "u", Monomial.One)]));
    }

    [Fact]
    public void AdjacencyForUnknownNode_Throws()
    {
        SignalFlowGraph graph = new([], []);

        Assert.Throws<KeyNotFoundException>(() => graph.OutgoingBranches("missing"));
        Assert.Throws<KeyNotFoundException>(() => graph.IncomingBranches("missing"));
    }
}
