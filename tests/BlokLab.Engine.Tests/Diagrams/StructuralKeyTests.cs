using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams;

public class StructuralKeyTests
{
    private static Diagram Parse(string script) => BlokScriptParser.Parse(script);

    private const string Loop = "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\nG1 = 1/(s+1)\nH1 = 2\n";

    // A block without a value is the symbol of its name (G1 and G2 are different transfer functions), so the names of
    // blocks count; the names of inputs, outputs, sums and branches do not.
    [Fact]
    public void Key_DoesNotDependOnNamesIdsOrPositions()
    {
        Diagram a = Parse(Loop);
        Diagram renamed = Parse("wejścia: V\nwyjścia: W\nV -> S9 -> K -> P2 -> W\nP2 -> R -> -S9\nK = 1/(s+1)\nR = 2\n");
        Diagram moved = a.Elements.Aggregate(a, (d, e) => d.MoveElement(e.Id, new GridPoint(e.Position.X + 7, e.Position.Y - 3)));

        Assert.Equal(a.StructuralKey(), renamed.StructuralKey());
        Assert.Equal(a.StructuralKey(), moved.StructuralKey());
    }

    [Fact]
    public void Key_DoesNotDependOnElementOrder()
    {
        Diagram a = Parse(Loop);
        Diagram reversed = a.Elements.Reverse().Aggregate(Diagram.Empty, (d, e) => d.AddElement(e));
        reversed = a.Wires.Reverse().Aggregate(reversed, (d, w) => d.Connect(w.From, w.To));

        Assert.Equal(a.StructuralKey(), reversed.StructuralKey());
    }

    [Fact]
    public void Key_ChangesWhenSignConnectionOrTransferChanges()
    {
        string key = Parse(Loop).StructuralKey();

        Assert.NotEqual(key, Parse(Loop.Replace("-S1", "S1", StringComparison.Ordinal)).StructuralKey());
        Assert.NotEqual(key, Parse(Loop.Replace("H1 = 2", "H1 = 3", StringComparison.Ordinal)).StructuralKey());
        Assert.NotEqual(key, Parse(Loop.Replace("P1 -> H1", "U -> H1", StringComparison.Ordinal)).StructuralKey());
    }

    [Fact]
    public void Key_SeriesBlocksInSwappedOrder_DifferWhenTransfersDiffer()
    {
        Diagram ab = Parse("wejścia: U\nwyjścia: Y\nU -> A -> B -> Y\nA = 1/s\nB = 2\n");
        Diagram ba = Parse("wejścia: U\nwyjścia: Y\nU -> A -> B -> Y\nA = 2\nB = 1/s\n");

        Assert.NotEqual(ab.StructuralKey(), ba.StructuralKey());
    }

    [Fact]
    public void Key_SymmetricParallelBlocks_AreRecognisedAsEqual()
    {
        const string Script = "wejścia: U\nwyjścia: Y\nU -> P1\nP1 -> A -> S1\nP1 -> B -> S1\nS1 -> Y\nA = 3\nB = 3\n";
        Diagram a = Parse(Script);
        Diagram swapped = Parse(Script.Replace("A", "X", StringComparison.Ordinal).Replace("B", "A", StringComparison.Ordinal).Replace("X", "B", StringComparison.Ordinal));

        Assert.Equal(a.StructuralKey(), swapped.StructuralKey());
        Assert.DoesNotContain('~', a.StructuralKey());
    }

    [Fact]
    public void Key_SumInputOrder_DoesNotMatter()
    {
        Diagram a = Parse("wejścia: U, Z\nwyjścia: Y\nU -> S1 -> G -> Y\nZ -> -S1\nG = 2\n");
        Diagram b = Parse("wejścia: U, Z\nwyjścia: Y\nZ -> S1 -> G -> Y\nU -> -S1\nG = 2\n");

        Assert.Equal(a.StructuralKey(), b.StructuralKey());
    }

    [Fact]
    public void Key_EquivalentWrittenTransfers_AreTheSame()
    {
        Diagram a = Parse("wejścia: U\nwyjścia: Y\nU -> G -> Y\nG = (s+1)/(s*s+s)\n");
        Diagram b = Parse("wejścia: U\nwyjścia: Y\nU -> G -> Y\nG = 1/s\n");

        Assert.Equal(a.StructuralKey(), b.StructuralKey());
    }

    [Fact]
    public void Key_ParameterValuesAreSubstituted()
    {
        Diagram a = Parse("wejścia: U\nwyjścia: Y\nU -> G -> Y\nG = K/s\nK = 2\n");
        Diagram b = Parse("wejścia: U\nwyjścia: Y\nU -> G -> Y\nG = 2/s\n");

        Assert.Equal(a.StructuralKey(), b.StructuralKey());
    }

    [Fact]
    public void Key_EveryExampleIsStableUnderRenamingAndReordering()
    {
        string dir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples");
        foreach (string file in Directory.EnumerateFiles(dir, "*.blok"))
        {
            Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(file));
            Diagram shuffled = diagram.Elements.Reverse().Aggregate(Diagram.Empty, (d, e) => d.AddElement(e with { Id = "x" + e.Id, Name = e is BlockElement ? e.Name : "N" + e.Name }));
            shuffled = diagram.Wires.Reverse().Aggregate(shuffled, (d, w) => d.Connect(w.From with { ElementId = "x" + w.From.ElementId }, w.To with { ElementId = "x" + w.To.ElementId }));

            Assert.True(diagram.StructuralKey() == shuffled.StructuralKey(), Path.GetFileName(file));
        }
    }
}
