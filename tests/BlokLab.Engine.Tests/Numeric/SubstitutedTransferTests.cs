using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Tests.Numeric;

public class SubstitutedTransferTests
{
    private static readonly string Examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));

    private static Diagram Example(string number) => BlokScriptParser.Parse(File.ReadAllText(Directory.EnumerateFiles(Examples, $"{number}-*.blok").Single()));

    [Fact]
    public void Example12_IsFourOverSSquaredPlusTwoSPlusFour_NextToTheGeneralForm()
    {
        SubstitutedTransfer transfer = SubstitutedTransfer.Of(Example("12"), "U", "Y");

        Assert.Equal(BlockValues.Parse("4/(s^2 + 2*s + 4)"), transfer.Substituted);
        Assert.Equal("4/(s² + 2s + 4)", UnicodeFormatter.Format(transfer.SubstitutedDisplay!));
        Assert.Contains("K", UnicodeFormatter.Format(transfer.GeneralDisplay!), StringComparison.Ordinal);
        Assert.Contains(" = 4/(s² + 2s + 4)", UnicodeFormatter.Format(transfer.Equation!), StringComparison.Ordinal);
        Assert.Empty(transfer.RemainingSymbols);
        Assert.Null(transfer.Message);
    }

    [Fact]
    public void Example09_IsTwoOverSSquaredPlusSPlusTwo()
    {
        SubstitutedTransfer transfer = SubstitutedTransfer.Of(Example("09"), "U", "Y");

        Assert.Equal(BlockValues.Parse("2/(s^2 + s + 2)"), transfer.Substituted);
    }

    [Fact]
    public void ParameterWithoutValue_StaysASymbol()
    {
        Diagram diagram = ValuePanel.SetText(Example("12"), "K_p", string.Empty);

        SubstitutedTransfer transfer = SubstitutedTransfer.Of(diagram, "U", "Y");

        Assert.Equal([new Symbol("K_p")], transfer.RemainingSymbols);
        Assert.Equal(BlockValues.Parse("K_p/(s^2 + 2*s + K_p)"), transfer.Substituted);
        Assert.Contains("K", UnicodeFormatter.Format(transfer.SubstitutedDisplay!), StringComparison.Ordinal);
    }

    [Fact]
    public void WithoutAnyValue_GeneralAndSubstitutedAreTheSame_AndEquationIsOneSide()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n");

        SubstitutedTransfer transfer = SubstitutedTransfer.Of(diagram, "U", "Y");

        Assert.Equal(transfer.General, transfer.Substituted);
        Assert.IsNotType<MathNode.Equation>(transfer.Equation);
    }

    [Fact]
    public void SingularAfterSubstitution_HasNoResultAndAMessage()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> -S1\nG1 = -1\n");

        SubstitutedTransfer transfer = SubstitutedTransfer.Of(diagram, "U", "Y");

        Assert.Null(transfer.Substituted);
        Assert.NotNull(transfer.General);
        Assert.Contains("Δ = 0", transfer.Message, StringComparison.Ordinal);
        Assert.Null(transfer.Equation);
    }
}
