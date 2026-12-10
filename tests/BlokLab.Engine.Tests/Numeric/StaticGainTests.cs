using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Tests.Numeric;

public class StaticGainTests
{
    private static readonly string Examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));

    private static StaticGain Of(string transfer) => StaticGain.Of(BlockValues.Parse(transfer));

    [Fact]
    public void Example12_HasGainOne_AndStepSettlesAtOne()
    {
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(Directory.EnumerateFiles(Examples, "12-*.blok").Single()));

        StaticGain gain = StaticGain.Of(SubstitutedTransfer.Of(diagram, "U", "Y").Substituted!);

        Assert.Equal(BigRational.One, gain.Value);
        Assert.Equal(BigRational.One, gain.FinalValue);
        Assert.Null(gain.FinalValueReason);
    }

    [Theory]
    [InlineData("3/(s+2)", "3/2")]
    [InlineData("(s+4)/(2*s^2 + 3*s + 8)", "1/2")]
    [InlineData("-5/(s+1)", "-5")]
    [InlineData("s/(s+1)", "0")]
    public void StableSystem_FinalValueEqualsG0(string transfer, string expected)
    {
        StaticGain gain = Of(transfer);

        Assert.Equal(expected, gain.Value!.Value.ToString());
        Assert.Equal(gain.Value, gain.FinalValue);
    }

    [Fact]
    public void Integrator_HasInfiniteGain_AndNoFinalValue()
    {
        StaticGain gain = Of("2/(s*(s+1))");

        Assert.True(gain.IsInfinite);
        Assert.Null(gain.Value);
        Assert.Null(gain.FinalValue);
        Assert.Contains("całkuje", gain.FinalValueReason, StringComparison.Ordinal);
    }

    [Fact]
    public void UnstableSystem_HasAGain_ButTheTheoremDoesNotApply()
    {
        StaticGain gain = Of("1/(s-2)");

        Assert.Equal(new BigRational(-1, 2), gain.Value);
        Assert.Null(gain.FinalValue);
        Assert.Contains("niestabilny", gain.FinalValueReason, StringComparison.Ordinal);
    }

    [Fact]
    public void MarginalSystem_HasNoFinalValue()
    {
        StaticGain gain = Of("1/(s^2 + 4)");

        Assert.Equal(new BigRational(1, 4), gain.Value);
        Assert.Null(gain.FinalValue);
        Assert.Contains("granicy", gain.FinalValueReason, StringComparison.Ordinal);
    }

    [Fact]
    public void ParametersLeft_AreRejected()
    {
        Assert.Throws<ArgumentException>(() => Of("K/(s+1)"));
    }
}
