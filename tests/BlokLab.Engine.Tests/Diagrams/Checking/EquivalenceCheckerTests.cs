using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Checking;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Checking;

public class EquivalenceCheckerTests
{
    private const string Loop = "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n";

    private static Diagram Parse(string script) => BlokScriptParser.Parse(script);

    [Fact]
    public void SameDiagram_IsEquivalent()
    {
        EquivalenceResult result = EquivalenceChecker.Compare(Parse(Loop), Parse(Loop));

        Assert.True(result.IsEquivalent);
        Assert.Single(result.Pairs);
        Assert.Empty(result.OnlyInFirst);
        Assert.Empty(result.OnlyInSecond);
    }

    [Fact]
    public void DifferentDrawing_SameTransfer_IsEquivalent()
    {
        EquivalenceResult result = EquivalenceChecker.Compare(
            Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> Y\n"),
            Parse("wejścia: U\nwyjścia: Y\nU -> G2 -> G1 -> Y\n"));

        Assert.True(result.IsEquivalent);
    }

    [Fact]
    public void ParallelPathsInEitherOrder_AreEquivalent_ChangedSignIsNot()
    {
        const string Parallel = "wejścia: U\nwyjścia: Y\nU -> P1\nP1 -> G1 -> S1 -> Y\nP1 -> G2 -> S1\n";
        const string Swapped = "wejścia: U\nwyjścia: Y\nU -> P1\nP1 -> G2 -> S1 -> Y\nP1 -> G1 -> S1\n";
        const string Minus = "wejścia: U\nwyjścia: Y\nU -> P1\nP1 -> G1 -> S1 -> Y\nP1 -> G2 -> -S1\n";

        Assert.True(EquivalenceChecker.Compare(Parse(Parallel), Parse(Swapped)).IsEquivalent);
        EquivalenceResult wrong = EquivalenceChecker.Compare(Parse(Parallel), Parse(Minus));
        Assert.False(wrong.IsEquivalent);
        PairComparison difference = Assert.Single(wrong.Differences);
        Assert.Equal(("U", "Y"), (difference.InputName, difference.OutputName));
        Assert.NotNull(difference.First);
        Assert.NotNull(difference.Second);
    }

    [Fact]
    public void LoopWithPositiveFeedback_DiffersFromNegative()
    {
        EquivalenceResult wrong = EquivalenceChecker.Compare(Parse(Loop), Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> S1\n"));

        Assert.False(wrong.IsEquivalent);
    }

    [Fact]
    public void ExtraInputsAndOutputs_AreOnlyInformation()
    {
        EquivalenceResult result = EquivalenceChecker.Compare(
            Parse("wejścia: U, Z\nwyjścia: Y\nU -> G1 -> S1 -> Y\nZ -> S1\n"),
            Parse("wejścia: U\nwyjścia: Y, W\nU -> G1 -> P1 -> Y\nP1 -> W\n"));

        Assert.True(result.IsEquivalent);
        Assert.Equal(["Z"], result.OnlyInFirst);
        Assert.Equal(["W"], result.OnlyInSecond);
    }

    [Fact]
    public void NoCommonPair_IsNotEquivalent()
    {
        EquivalenceResult result = EquivalenceChecker.Compare(
            Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n"),
            Parse("wejścia: V\nwyjścia: W\nV -> G1 -> W\n"));

        Assert.False(result.IsEquivalent);
        Assert.Empty(result.Pairs);
    }
}
