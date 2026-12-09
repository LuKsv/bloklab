using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

public class ReductionStateTests
{
    private static Diagram Example01() =>
        BlokScriptParser.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples", "01-pojedyncza-petla.blok")));

    private static BlockElement Block(Diagram d, string name) => d.Elements.OfType<BlockElement>().Single(b => b.Name == name);

    [Fact]
    public void Start_Example01_EveryBlockIsItsOwnAtom()
    {
        Diagram diagram = Example01();

        ReductionState state = ReductionState.Start(diagram);

        Assert.Same(diagram, state.Diagram);
        Assert.Equal(diagram.Elements.OfType<BlockElement>().Count(), state.Transfers.Count);
        foreach (BlockElement block in diagram.Elements.OfType<BlockElement>())
        {
            Assert.Equal(RationalFunction.Of(new Symbol(block.Name)), state.TransferOf(block.Id));
        }

        Assert.Equal(0, state.SubstituteCount);
    }

    [Fact]
    public void Start_AtomsIgnoreBlockValues()
    {
        Diagram diagram = Example01();
        BlockElement g1 = Block(diagram, "G1");

        ReductionState state = ReductionState.Start(diagram);

        Assert.Equal(RationalFunction.Of(new Symbol("G1")), state.TransferOf(g1.Id));
    }

    [Fact]
    public void TransferOf_UnknownBlock_Throws()
    {
        Assert.Throws<ArgumentException>(() => ReductionState.Start(Example01()).TransferOf("zzz"));
    }

    [Fact]
    public void NextSubstituteName_CountsInOrderOfCreation_AndNeverReusesANumber()
    {
        ReductionState state = ReductionState.Start(Example01());

        (string first, ReductionState afterFirst) = state.NextSubstituteName();
        (string second, ReductionState afterSecond) = afterFirst.NextSubstituteName();

        Assert.Equal("G_z1", first);
        Assert.Equal("G_z2", second);
        Assert.Equal(2, afterSecond.SubstituteCount);
        Assert.Equal(0, state.SubstituteCount); // immutable
        Assert.Equal("G_z1", state.NextSubstituteName().Name);
    }

    [Fact]
    public void NextSubstituteName_SkipsNamesInUse()
    {
        Diagram diagram = Example01();
        diagram = diagram.AddElement(new BlockElement("x", "G_z1", new GridPoint(40, 20), null, Orientation.Right));

        Assert.Equal("G_z2", ReductionState.Start(diagram).NextSubstituteName().Name);
    }

    [Fact]
    public void WithTransfer_SetsAndDoesNotChangeTheOriginal()
    {
        ReductionState state = ReductionState.Start(Example01());
        string id = Block(state.Diagram, "G1").Id;
        RationalFunction product = RationalFunction.Of(new Symbol("G1")) * RationalFunction.Of(new Symbol("G2"));

        ReductionState changed = state.WithTransfer(id, product);

        Assert.Equal(product, changed.TransferOf(id));
        Assert.Equal(RationalFunction.Of(new Symbol("G1")), state.TransferOf(id));
    }

    [Fact]
    public void WithDiagram_DropsTransfersOfRemovedBlocks()
    {
        ReductionState state = ReductionState.Start(Example01());
        BlockElement g1 = Block(state.Diagram, "G1");

        ReductionState smaller = state.WithDiagram(state.Diagram.RemoveElement(g1.Id));

        Assert.Equal(state.Transfers.Count - 1, smaller.Transfers.Count);
        Assert.False(smaller.Transfers.ContainsKey(g1.Id));
    }

    [Fact]
    public void RuleMatch_FromAList_KeepsTheOrder()
    {
        RuleMatch match = new("series", new List<string> { "b", "a" });

        Assert.Equal(["b", "a"], match.ElementIds);
    }
}
