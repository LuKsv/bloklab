using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Tests.Diagrams.SignalFlow;

public sealed class ForwardPathFinderTests
{
    [Theory]
    [InlineData("10-*", "G1G2", "G3")]
    [InlineData("15-*", "G1G2G3", "G4")]
    public void Find_Examples_ReturnsExpectedForwardPathGains(string pattern, string firstGain, string secondGain)
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        string example = Directory.EnumerateFiles(examples, pattern + ".blok").Single();
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(example));
        InputElement input = Assert.IsType<InputElement>(diagram.FindByName("U"));
        OutputElement output = Assert.IsType<OutputElement>(diagram.FindByName("Y"));
        SignalFlowGraph graph = DiagramToGraph.Build(diagram, input.Name, output.Name);

        ImmutableArray<ForwardPath> paths = ForwardPathFinder.Find(graph, input.Id, $"sink:{output.Id}");

        Assert.Equal(2, paths.Length);
        Assert.Equal([firstGain, secondGain], paths.Select(PathGain));
        Assert.All(paths, path => Assert.Equal(Sign.Plus, path.Sign));
        Assert.All(paths, path => Assert.Equal(path.NodeIds.Length - 1, path.Branches.Length));
    }

    [Fact]
    public void Find_HandlesLoopsAsSimplePathsAndMultipliesSignsExactly()
    {
        SignalFlowNode source = new("u", "U", SignalFlowNodeKind.Source, null);
        SignalFlowNode middle = new("x", "X", SignalFlowNodeKind.Internal, null);
        SignalFlowNode sink = new("y", "Y*", SignalFlowNodeKind.Sink, null);
        SignalFlowBranch forward = new("b1", "u", "x", Monomial.Of(new Symbol("G1")), Sign.Minus);
        SignalFlowBranch loop = new("b2", "x", "u", Monomial.Of(new Symbol("H1")));
        SignalFlowBranch finish = new("b3", "x", "y", Monomial.One, Sign.Minus);
        SignalFlowGraph graph = new([source, middle, sink], [forward, loop, finish]);

        ImmutableArray<ForwardPath> paths = ForwardPathFinder.Find(graph, "u", "y");

        ForwardPath path = Assert.Single(paths);
        Assert.Equal(["u", "x", "y"], path.NodeIds);
        Assert.Equal([forward, finish], path.Branches);
        Assert.Equal(Sign.Plus, path.Sign);
        Assert.Equal(Monomial.Of(new Symbol("G1")), path.Gain);
    }

    [Fact]
    public void Find_ReportsLimitOnlyWhenAnAdditionalPathExists()
    {
        SignalFlowGraph graph = new(
            [
                new("u", "U", SignalFlowNodeKind.Source, null),
                new("a", "A", SignalFlowNodeKind.Internal, null),
                new("b", "B", SignalFlowNodeKind.Internal, null),
                new("y", "Y*", SignalFlowNodeKind.Sink, null),
            ],
            [
                new("b1", "u", "a", Monomial.One),
                new("b2", "a", "y", Monomial.One),
                new("b3", "u", "b", Monomial.One),
                new("b4", "b", "y", Monomial.One),
            ]);

        DiagramException exception = Assert.Throws<DiagramException>(() => ForwardPathFinder.Find(graph, "u", "y", maxPaths: 1));

        Assert.Contains("limit 1", exception.Message);
        Assert.Equal(2, ForwardPathFinder.Find(graph, "u", "y", maxPaths: 2).Length);
        Assert.Empty(ForwardPathFinder.Find(graph, "a", "b", maxPaths: 1));
    }

    private static string PathGain(ForwardPath path) => string.Concat(path.Branches
        .Where(branch => !branch.Gain.IsOne)
        .SelectMany(branch => branch.Gain.Factors.SelectMany(factor => Enumerable.Repeat(factor.Symbol.Name, factor.Exponent))));
}
