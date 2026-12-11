using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Laplace;

namespace BlokLab.Engine.Tests.Laplace;

public class ValueTheoremsTests
{
    private static RationalFunction F(string text) => BlockValues.Parse(text);

    // y(0+) and y(∞) read from y(t) found by hand.
    [Theory]
    [InlineData("1/(s*(s+1))", "0", "1")]                  // 1 − e^(−t)
    [InlineData("3/(s*(2*s+1))", "0", "3")]                // 3 − 3e^(−t/2)
    [InlineData("1/(s+1)", "1", "0")]                      // e^(−t)
    [InlineData("(s+2)/(s*(s+1))", "1", "2")]              // 2 − e^(−t)
    [InlineData("5/(s*(s^2+2*s+5))", "0", "1")]            // 1 − e^(−t)(cos 2t + ½ sin 2t)
    [InlineData("(s+3)/((s+1)*(s+2)*s)", "0", "3/2")]      // 3/2 − 2e^(−t) + ½e^(−2t)
    public void StableResponses_GiveBothValues(string output, string initial, string last)
    {
        Assert.Equal(F(initial), ValueTheorems.Initial(F(output)).Value);
        ValueTheoremResult final = ValueTheorems.Final(F(output));
        Assert.True(final.Applicable);
        Assert.Equal(F(last), final.Value);
    }

    [Fact]
    public void Initial_AgreesWithTheInverseTransform()
    {
        // y(0) is the sum of the coefficients of the terms that are not zero at t = 0.
        RationalFunction output = F("(s+2)/(s*(s+1))");
        TimeFunction time = InverseLaplace.Of(output);
        BigRational atZero = time.Terms.Where(term => term.Power == 0 && term.Shape != TimeShape.Sine).Aggregate(BigRational.Zero, (sum, term) => sum + term.Coefficient);

        Assert.Equal(RationalFunction.Constant(atZero), ValueTheorems.Initial(output).Value);
    }

    [Fact]
    public void ImproperOutput_HasNoInitialValue()
    {
        ValueTheoremResult result = ValueTheorems.Initial(F("(s+2)/(s+1)"));

        Assert.False(result.Applicable);
        Assert.Contains("impuls", result.Reason);
    }

    [Theory]
    [InlineData("1/(s*(s-1))")]            // grows without limit
    [InlineData("1/(s^2+1)")]              // oscillates
    [InlineData("1/(s^2*(s+1))")]          // ramp of a first-order system: pole at zero in sY
    public void UnstableOrOscillating_FinalValueIsRejected(string output)
    {
        ValueTheoremResult result = ValueTheorems.Final(F(output));

        Assert.False(result.Applicable);
        Assert.Null(result.Value);
        Assert.NotNull(result.Reason);
    }

    [Fact]
    public void PoleCancelledByAZero_IsAllowed()
    {
        // s·Y = (s+1)/(s+1)(s+2) cancels to 1/(s+2): y(∞) = 1/2 for Y = 1/(s(s+2)) ... here Y = (s+1)/(s(s+1)(s+2)).
        ValueTheoremResult result = ValueTheorems.Final(F("(s+1)/(s*(s+1)*(s+2))"));

        Assert.True(result.Applicable);
        Assert.Equal(F("1/2"), result.Value);
    }

    [Fact]
    public void SymbolicParameter_CannotBeDecided_ButTheInitialValueIsExact()
    {
        RationalFunction output = F("K/(s*(s+K))");

        Assert.Null(ValueTheorems.Final(output).Applicable);
        Assert.Equal(RationalFunction.Zero, ValueTheorems.Initial(output).Value);
    }

    [Fact]
    public void ZeroOutput_IsZero()
    {
        Assert.Equal(RationalFunction.Zero, ValueTheorems.Initial(RationalFunction.Zero).Value);
        Assert.Equal(RationalFunction.Zero, ValueTheorems.Final(RationalFunction.Zero).Value);
    }
}
