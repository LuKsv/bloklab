using System.Collections.Immutable;
using System.Reflection;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Tests.Diagrams;

public class BranchNormalizationTests
{
    [Fact]
    public void NormalizeBranches_InsertsBranchForMultipleOutgoingWires()
    {
        Diagram diagram = CreateDiagram(
            [new InputElement("e1", "U", default), new OutputElement("e2", "Y", default), new OutputElement("e3", "Y2", default)],
            [Wire("w1", "e1", "e2"), Wire("w2", "e1", "e3")]);

        Diagram normalized = diagram.NormalizeBranches();
        BranchElement branch = Assert.IsType<BranchElement>(Assert.Single(normalized.Elements.Where(element => element is BranchElement)));

        Assert.Contains(normalized.Wires, wire => wire.From == PortRef.Out("e1") && wire.To == PortRef.In(branch.Id));
        Assert.Equal(2, normalized.Wires.Count(wire => wire.From == PortRef.Out(branch.Id)));
        Assert.Equal(["e1", "e2", "e3"], diagram.Elements.Select(element => element.Id));
    }

    [Fact]
    public void NormalizeBranches_MergesDirectlyConnectedBranches()
    {
        Diagram diagram = CreateDiagram(
            [new InputElement("e1", "U", default), new BranchElement("e2", "P1", default), new BranchElement("e3", "P2", default), new OutputElement("e4", "Y", default)],
            [Wire("w1", "e1", "e2"), Wire("w2", "e2", "e3"), Wire("w3", "e3", "e4")]);

        Diagram normalized = diagram.NormalizeBranches();

        Assert.DoesNotContain(normalized.Elements, element => element.Id == "e3");
        Assert.Contains(normalized.Wires, wire => wire.From == PortRef.Out("e2") && wire.To == PortRef.In("e4"));
        Assert.DoesNotContain(normalized.Wires, wire => wire.To == PortRef.In("e3"));
    }

    private static Wire Wire(string id, string source, string destination) =>
        new(id, PortRef.Out(source), PortRef.In(destination), [], null);

    private static Diagram CreateDiagram(ImmutableArray<Element> elements, ImmutableArray<Wire> wires)
    {
        ConstructorInfo constructor = typeof(Diagram).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)
            .Single(candidate => candidate.GetParameters().Length == 5);
        return (Diagram)constructor.Invoke([elements, wires, "", ImmutableDictionary<string, string>.Empty, ImmutableArray<DiagramExpectation>.Empty]);
    }
}
