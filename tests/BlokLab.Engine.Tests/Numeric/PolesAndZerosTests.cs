using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Tests.Numeric;

public class PolesAndZerosTests
{
    private static readonly string Examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));

    private static PolesAndZeros Of(string transfer) => PolesAndZeros.Of(BlockValues.Parse(transfer));

    [Fact]
    public void Example12_HasAComplexPairWrittenWithPlusMinus()
    {
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(Directory.EnumerateFiles(Examples, "12-*.blok").Single()));

        PolesAndZeros result = SubstitutedTransfer.Of(diagram, "U", "Y").PolesAndZeros!;

        Assert.Equal(["−1 ± 1,7321j"], result.PoleTexts);
        Assert.Empty(result.Zeros);
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void PairWithIntegerParts_IsMinusOnePlusMinusTwoJ()
    {
        Assert.Equal(["−1 ± 2j"], Of("1/(s^2 + 2*s + 5)").PoleTexts);
    }

    [Fact]
    public void RealPolesAndZeros_KeepMultiplicities_AndExactFractions()
    {
        PolesAndZeros result = Of("(s - 3)*(2*s + 1)/(s^2*(s + 2)^3)");

        Assert.Equal(["−2 (×3)", "0 (×2)"], result.PoleTexts);
        Assert.Equal(["−1/2", "3"], result.ZeroTexts);
    }

    [Fact]
    public void PurelyImaginaryPair_IsPlusMinusJOmega_AndUnitImaginaryPartIsJustJ()
    {
        Assert.Equal(["± 2j"], Of("1/(s^2 + 4)").PoleTexts);
        Assert.Equal(["± j"], Of("1/(s^2 + 1)").PoleTexts);
    }

    [Fact]
    public void Constant_HasNoPolesOrZeros_AndZeroTransferHasNone()
    {
        Assert.Empty(Of("5").Poles);
        Assert.Empty(Of("5").Zeros);
        Assert.Empty(Of("0").Zeros);
    }

    [Fact]
    public void ParametersLeft_AreRejected()
    {
        Assert.Throws<ArgumentException>(() => Of("K/(s+1)"));
    }

    [Fact]
    public void CancelledUnstablePole_GetsTheStrongestWarning()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> Y\nG1 = (s-1)/(s+2)\nG2 = 1/(s-1)\n");

        SubstitutedTransfer transfer = SubstitutedTransfer.Of(diagram, "U", "Y");

        Assert.Equal(BlockValues.Parse("1/(s+2)"), transfer.Substituted);
        PolesAndZeros result = transfer.PolesAndZeros!;
        Assert.Equal(["−2"], result.PoleTexts);
        string warning = Assert.Single(result.Warnings);
        Assert.Contains("niestabilnym biegunem 1", warning, StringComparison.Ordinal);
    }

    [Fact]
    public void CancelledStablePole_IsAMilderWarning_AndNothingCancelledMeansNoWarnings()
    {
        Diagram cancelled = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> Y\nG1 = (s+1)/(s+2)\nG2 = 1/(s+1)\n");
        Diagram plain = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> Y\nG1 = 1/(s+2)\nG2 = 1/(s+1)\n");

        string warning = Assert.Single(SubstitutedTransfer.Of(cancelled, "U", "Y").PolesAndZeros!.Warnings);

        Assert.DoesNotContain("niestabilnym", warning, StringComparison.Ordinal);
        Assert.Contains("−1", warning, StringComparison.Ordinal);
        Assert.Empty(SubstitutedTransfer.Of(plain, "U", "Y").PolesAndZeros!.Warnings);
    }

    [Fact]
    public void SymbolsLeft_MeansNoPolesAndZeros()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\nG1 = K/(s+1)\n");

        Assert.Null(SubstitutedTransfer.Of(diagram, "U", "Y").PolesAndZeros);
    }
}
