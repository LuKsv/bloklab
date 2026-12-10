using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Tests.Numeric;

public class StepMeasuresTests
{
    private static StepMeasures Of(string transfer)
    {
        RationalFunction function = BlockValues.Parse(transfer);
        return StepMeasures.Of(function, StepResponse.Of(function));
    }

    // Closed-form step response of ωn²/(s² + 2ζωn s + ωn²), ζ < 1.
    private static Func<double, double> Exact(double zeta, double wn)
    {
        double wd = wn * Math.Sqrt(1 - (zeta * zeta));
        return t => 1 - (Math.Exp(-zeta * wn * t) * (Math.Cos(wd * t) + (zeta * wn / wd * Math.Sin(wd * t))));
    }

    private static double Bisect(Func<double, double> f, double level, double from, double to)
    {
        for (int i = 0; i < 100; i++)
        {
            double mid = (from + to) / 2;
            if (f(mid) < level)
            {
                from = mid;
            }
            else
            {
                to = mid;
            }
        }

        return from;
    }

    [Fact]
    public void SecondOrder_ZetaHalf_MatchesTheFormulas()
    {
        double zeta = 0.5, wn = 2;
        StepMeasures measures = Of("4/(s^2 + 2*s + 4)");
        Func<double, double> y = Exact(zeta, wn);

        double overshoot = 100 * Math.Exp(-Math.PI * zeta / Math.Sqrt(1 - (zeta * zeta)));
        double peak = Math.PI / (wn * Math.Sqrt(1 - (zeta * zeta)));
        double rise = Bisect(y, 0.9, 0, peak) - Bisect(y, 0.1, 0, peak);

        Assert.True(measures.IsAvailable);
        Assert.Equal(1, measures.FinalValue, 9);
        Assert.Equal(overshoot, measures.OvershootPercent, 1);
        Assert.Equal(peak, measures.PeakTime, 1);
        Assert.InRange(measures.RiseTime!.Value / rise, 0.99, 1.01);
        Assert.InRange(overshoot, 16.2, 16.4);
    }

    [Fact]
    public void SecondOrder_SettlingTime_IsTheLastExitFromTheBand()
    {
        StepMeasures measures = Of("4/(s^2 + 2*s + 4)");
        Func<double, double> y = Exact(0.5, 2);

        double last = 0;
        for (double t = 0; t < 8; t += 1e-4)
        {
            if (Math.Abs(y(t) - 1) > 0.02)
            {
                last = t;
            }
        }

        Assert.InRange(measures.SettlingTime!.Value / last, 0.99, 1.01);
    }

    [Fact]
    public void FirstOrder_NoOvershoot_RiseIsLn9TimesTau_SettlingIsAbout3_9Tau()
    {
        StepMeasures measures = Of("2/(3*s+1)");

        Assert.Equal(2, measures.FinalValue, 9);
        Assert.Equal(0, measures.OvershootPercent);
        Assert.InRange(measures.RiseTime!.Value / (3 * Math.Log(9)), 0.99, 1.01);
        Assert.InRange(measures.SettlingTime!.Value / (3 * Math.Log(50)), 0.99, 1.01);
    }

    [Fact]
    public void NegativeSteadyValue_IsMeasuredRelativeToIt()
    {
        StepMeasures measures = Of("-2/(s+2)");

        Assert.Equal(-1, measures.FinalValue, 9);
        Assert.Equal(0, measures.OvershootPercent);
        Assert.InRange(measures.RiseTime!.Value / (Math.Log(9) / 2), 0.99, 1.01);
    }

    [Theory]
    [InlineData("1/(s*(s+1))", "całkuje")]
    [InlineData("1/(s-1)", "niestabilny")]
    [InlineData("s/(s+1)", "równa 0")]
    [InlineData("s^2/(s+1)", "niewłaściwa")]
    public void NoSteadyValue_MeansNoMeasures_WithAPolishReason(string transfer, string reason)
    {
        StepMeasures measures = Of(transfer);

        Assert.False(measures.IsAvailable);
        Assert.Contains(reason, measures.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Constant_SettlesAtOnce()
    {
        StepMeasures measures = Of("3");

        Assert.Equal(0, measures.SettlingTime);
        Assert.Equal(0, measures.OvershootPercent);
    }
}
