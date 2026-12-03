using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Tests.Diagrams.SignalFlow;

public sealed class DiagramToGraphTests
{
    [Fact]
    public void Build_Example01_CreatesExpectedSignalFlowGraphAndMappings()
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        string example = Directory.EnumerateFiles(examples, "01-*.blok").Single();
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(example));

        SignalFlowGraph graph = DiagramToGraph.Build(diagram, "U", "Y");

        Assert.Equal(["U", "S1", "G1", "H1", "Y*"], graph.Nodes.Select(node => node.Name));
        Assert.Equal(
            [
                ("U", "S1", Sign.Plus, Monomial.One),
                ("S1", "G1", Sign.Plus, Monomial.Of(new Symbol("G1"))),
                ("G1", "H1", Sign.Plus, Monomial.Of(new Symbol("H1"))),
                ("H1", "S1", Sign.Minus, Monomial.One),
                ("G1", "Y*", Sign.Plus, Monomial.One),
            ],
            graph.Branches.Select(branch =>
            (
                graph.Nodes.Single(node => node.Id == branch.FromNodeId).Name,
                graph.Nodes.Single(node => node.Id == branch.ToNodeId).Name,
                branch.Sign,
                branch.Gain)));

        SignalFlowNode source = graph.Nodes.Single(node => node.Name == "U");
        Assert.Same(diagram.FindByName("U"), source.Element);
        SignalFlowBranch blockBranch = graph.Branches.Single(branch => branch.Gain == Monomial.Of(new Symbol("H1")));
        Assert.IsType<BlockElement>(blockBranch.DiagramElement);
        Assert.Equal(2, blockBranch.DiagramWires.Length);
        Assert.All(blockBranch.DiagramWires, wire => Assert.Contains(diagram.Wires, candidate => candidate.Id == wire.Id));
    }

    [Fact]
    public void Build_AcceptsElementIdentifiersAndUsesSelectedOutput()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U, Z\nwyjścia: Y, E\nU -> G1 -> Y\nZ -> H1 -> E");
        InputElement input = Assert.IsType<InputElement>(diagram.FindByName("U"));
        OutputElement output = Assert.IsType<OutputElement>(diagram.FindByName("Y"));

        SignalFlowGraph graph = DiagramToGraph.Build(diagram, input.Id, output.Id);

        Assert.DoesNotContain(graph.Nodes, node => node.Name == "Z");
        Assert.DoesNotContain(graph.Nodes, node => node.Name == "E*");
        Assert.Contains(graph.Nodes, node => node.Name == "Y*");
        Assert.Single(graph.Branches, branch => branch.ToNodeId == $"sink:{output.Id}");
    }

    [Fact]
    public void Build_InvalidEndpoints_ExplainsWhichDiagramElementToSelect()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y");

        DiagramException exception = Assert.Throws<DiagramException>(() => DiagramToGraph.Build(diagram, "G1", "Y"));

        Assert.Contains("wejścia", exception.Message);
    }
}
