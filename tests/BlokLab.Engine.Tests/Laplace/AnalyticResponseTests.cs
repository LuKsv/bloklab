using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

public class AnalyticResponseTests
{
    private static AnalyticResponse Of(string transfer, ResponseInput input) => AnalyticResponse.Of(BlockValues.Parse(transfer), input);

    // y(t) for G(s) = 1/(s+1) found by hand: step 1 − e^(−t), impulse e^(−t), ramp t − 1 + e^(−t).
    [Fact]
    public void FirstOrder_Step()
    {
        Assert.Equal([new TimeTerm(1, 0, 0), new TimeTerm(-1, 0, -1)], Of("1/(s+1)", ResponseInput.Step).Time.Terms);
    }

    [Fact]
    public void FirstOrder_Impulse()
    {
        Assert.Equal([new TimeTerm(1, 0, -1)], Of("1/(s+1)", ResponseInput.Impulse).Time.Terms);
    }

    [Fact]
    public void FirstOrder_Ramp()
    {
        Assert.Equal([new TimeTerm(-1, 0, 0), new TimeTerm(1, 1, 0), new TimeTerm(1, 0, -1)], Of("1/(s+1)", ResponseInput.Ramp).Time.Terms);
    }

    // G = 2/(s+2)/(s+1)... with time constant: K/(Ts+1) with K=3, T=2 gives 3 − 3e^(−t/2).
    [Fact]
    public void FirstOrderWithGainAndTimeConstant_Step()
    {
        AnalyticResponse response = Of("3/(2*s+1)", ResponseInput.Step);

        Assert.Equal([new TimeTerm(3, 0, 0), new TimeTerm(-3, 0, new BigRational(-1, 2))], response.Time.Terms);
    }

    // G = 1/((s+1)(s+2)): y = 1/2 − e^(−t) + 1/2 e^(−2t).
    [Fact]
    public void SecondOrderOverdamped_Step()
    {
        Assert.Equal(
            [new TimeTerm(new BigRational(1, 2), 0, 0), new TimeTerm(-1, 0, -1), new TimeTerm(new BigRational(1, 2), 0, -2)],
            Of("1/((s+1)*(s+2))", ResponseInput.Step).Time.Terms);
    }

    // G = 5/(s²+2s+5) (ωn² = 5, ζ = 1/√5): y = 1 − e^(−t)(cos 2t + ½ sin 2t).
    [Fact]
    public void SecondOrderUnderdamped_Step()
    {
        Assert.Equal(
            [new TimeTerm(1, 0, 0), new TimeTerm(-1, 0, -1, TimeShape.Cosine, 2), new TimeTerm(new BigRational(-1, 2), 0, -1, TimeShape.Sine, 2)],
            Of("5/(s^2+2*s+5)", ResponseInput.Step).Time.Terms);
    }

    // Undamped 1/(s²+1): y = 1 − cos t.
    [Fact]
    public void Undamped_Step_OscillatesForever()
    {
        AnalyticResponse response = Of("1/(s^2+1)", ResponseInput.Step);

        Assert.Equal([new TimeTerm(1, 0, 0), new TimeTerm(-1, 0, 0, TimeShape.Cosine, 1)], response.Time.Terms);
        Assert.False(response.Time.Decays);
    }

    [Theory]
    [InlineData("1/(s+1)", ResponseInput.Step)]
    [InlineData("1/(s+1)", ResponseInput.Ramp)]
    [InlineData("1/((s+1)*(s+2))", ResponseInput.Impulse)]
    [InlineData("1/(s*(s+1))", ResponseInput.Step)]
    [InlineData("(s+3)/(s^2+2*s+5)", ResponseInput.Step)]
    [InlineData("4/(s^2+2*s+5)", ResponseInput.Ramp)]
    public void TransformOfTheResult_IsYOfS(string transfer, ResponseInput input)
    {
        AnalyticResponse response = Of(transfer, input);

        Assert.Equal(response.Output, response.Time.ToLaplace());
    }

    [Fact]
    public void Explanation_HasThreeStepsAndIsVerified()
    {
        Solution solution = Of("1/(s+1)", ResponseInput.Step).Explain();

        Assert.Equal(3, solution.Steps.Length);
        Assert.Contains("transformata wyniku", solution.VerifiedBy);
        Assert.Contains(solution.Warnings, warning => warning.Contains("nie wygasa", StringComparison.Ordinal));
    }

    [Fact]
    public void ImpulseOfABiproperFunction_IsRejected() =>
        Assert.Throws<ArgumentException>(() => Of("(s+2)/(s+1)", ResponseInput.Impulse));
}
