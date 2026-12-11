using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Tests.Numeric;

public class ResponseComparisonTests
{
    private static ResponseComparison Compare(string transfer) => ResponseComparison.Of(BlockValues.Parse(transfer));

    [Theory]
    [InlineData("1/(s+1)")]
    [InlineData("3/(2*s+1)")]
    [InlineData("1/((s+1)*(s+2))")]
    [InlineData("5/(s^2+2*s+5)")]
    [InlineData("1/(s^2+3*s+2)")]
    [InlineData("4/(s^2+4*s+4)")]
    [InlineData("(s+2)/(s+1)")]
    [InlineData("10/((s+1)*(s^2+2*s+5))")]
    public void AnalyticAndSimulatedResponses_AgreeToMicroUnits(string transfer)
    {
        ResponseComparison comparison = Compare(transfer);

        Assert.Null(comparison.Message);
        Assert.NotEmpty(comparison.Times);
        Assert.True(comparison.MaxDifference < 1e-6, $"{transfer}: {comparison.MaxDifference} at t = {comparison.MaxDifferenceTime}");
    }

    [Fact]
    public void FirstOrder_MatchesOneMinusExponential()
    {
        ResponseComparison comparison = Compare("1/(s+1)");

        for (int i = 0; i < comparison.Times.Length; i++)
        {
            Assert.Equal(1 - Math.Exp(-comparison.Times[i]), comparison.Analytic[i], 1e-12);
        }
    }

    [Fact]
    public void ImproperTransfer_GivesAMessage()
    {
        ResponseComparison comparison = Compare("(s^2+1)/(s+1)");

        Assert.NotNull(comparison.Message);
        Assert.Empty(comparison.Times);
    }

    [Fact]
    public void IrrationalPoles_GiveAMessageInPolish()
    {
        ResponseComparison comparison = Compare("1/(s^2+2*s+3)");

        Assert.Contains("niewymierne", comparison.Message);
    }
}
