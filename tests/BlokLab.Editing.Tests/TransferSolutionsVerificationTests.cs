using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Editing.Tests;

public class TransferSolutionsVerificationTests
{
    [Fact]
    public void FinishedReduction_IsTheThirdMethod()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n");

        TransferSolutions transfer = Assert.Single(TransferSolutions.SolveAll(diagram));

        Assert.Equal(3, transfer.VerifiedMethods.Length);
        Assert.Contains("Przekształcenia schematu", transfer.VerifiedMethods);
    }

    [Fact]
    public void SingularSystem_HasNoReductionAndTwoMethods()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> P1 -> Y\nP1 -> S1\n");

        TransferSolutions transfer = Assert.Single(TransferSolutions.SolveAll(diagram));

        Assert.Null(transfer.Reduction);
        Assert.Equal(2, transfer.VerifiedMethods.Length);
    }
}
