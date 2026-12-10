using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Tests.Numeric;

public class FactoredResultTests
{
    private static SubstitutedTransfer Of(string block) =>
        SubstitutedTransfer.Of(BlokScriptParser.Parse($"wejścia: U\nwyjścia: Y\nU -> G1 -> Y\nG1 = {block}\n"), "U", "Y");

    [Fact]
    public void TenOverSTimesSPlusOne_InBothForms()
    {
        SubstitutedTransfer transfer = Of("10/(s*(s+1))");

        Assert.Equal("10/(s² + s)", UnicodeFormatter.Format(transfer.SubstitutedDisplay!));
        Assert.Equal("10/(s(s + 1))", UnicodeFormatter.Format(transfer.FactoredDisplay!));
        Assert.EndsWith(" = 10/(s² + s)", UnicodeFormatter.Format(transfer.EquationFor(false)!), StringComparison.Ordinal);
        Assert.EndsWith(" = 10/(s(s + 1))", UnicodeFormatter.Format(transfer.EquationFor(true)!), StringComparison.Ordinal);
    }

    [Fact]
    public void DenominatorIsMadeMonic_AndNegativeResultKeepsItsMinus()
    {
        Assert.Equal("5/(s + 1)", UnicodeFormatter.Format(Of("10/(2*s+2)").FactoredDisplay!));
        Assert.Equal("−3/(s + 2)", UnicodeFormatter.Format(Of("-3/(s+2)").FactoredDisplay!));
    }

    [Fact]
    public void ZerosAndRepeatedPoles_AreFactored()
    {
        Assert.Equal("(s − 3)(2s + 1)/(s²(s + 2)³)", UnicodeFormatter.Format(Of("(s-3)*(2*s+1)/(s^2*(s+2)^3)").FactoredDisplay!));
    }

    [Fact]
    public void PolynomialAndZeroTransfers_Work()
    {
        Assert.Equal("2(s + 1)", UnicodeFormatter.Format(Of("2*s+2").FactoredDisplay!));
        Assert.Equal("0", UnicodeFormatter.Format(Of("0").FactoredDisplay!));
    }

    [Fact]
    public void WithAParameterLeft_ThereIsNoFactoredForm_AndTheEquationStaysExpanded()
    {
        SubstitutedTransfer transfer = Of("K/(s+1)");

        Assert.Null(transfer.FactoredDisplay);
        Assert.Equal(transfer.Equation, transfer.EquationFor(true));
    }
}
