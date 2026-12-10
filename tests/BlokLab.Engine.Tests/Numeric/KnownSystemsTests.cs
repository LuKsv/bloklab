using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Tests.Numeric;

/// <summary>Step-response measures of first- and second-order systems against the textbook formulas (tolerance 1 %).</summary>
public class KnownSystemsTests
{
    private static StepMeasures Measure(string transfer)
    {
        RationalFunction function = BlockValues.Parse(transfer);
        return StepMeasures.Of(function, StepResponse.Of(function));
    }

    // Step response of ωn²/(s² + 2ζωn s + ωn²) in closed form (ζ ≤ 1).
    private static Func<double, double> Closed(double zeta, double wn)
    {
        if (zeta >= 1)
        {
            return t => 1 - ((1 + (wn * t)) * Math.Exp(-wn * t));
        }

        double wd = wn * Math.Sqrt(1 - (zeta * zeta));
        return t => 1 - (Math.Exp(-zeta * wn * t) * (Math.Cos(wd * t) + (zeta * wn / wd * Math.Sin(wd * t))));
    }

    // The last time the closed form is outside ±2 %, found by scanning a fine grid.
    private static double SettlingByScan(Func<double, double> y, double horizon)
    {
        double last = 0;
        const double Dt = 1e-4;
        for (double t = 0; t < horizon; t += Dt)
        {
            if (Math.Abs(y(t) - 1) > 0.02)
            {
                last = t;
            }
        }

        return last;
    }

    [Theory]
    [InlineData(0.2, 1)]
    [InlineData(0.5, 1)]
    [InlineData(0.7, 1)]
    [InlineData(0.5, 3)]
    [InlineData(0.2, 0.5)]
    public void SecondOrder_Overshoot_IsExpMinusPiZetaOverRoot(double zeta, double wn)
    {
        // ωn² / (s² + 2ζωn s + ωn²) with decimal ζ and ωn written as exact rationals.
        string transfer = $"{Text(wn * wn)}/(s^2 + {Text(2 * zeta * wn)}*s + {Text(wn * wn)})";

        StepMeasures measures = Measure(transfer);

        double expected = 100 * Math.Exp(-Math.PI * zeta / Math.Sqrt(1 - (zeta * zeta)));
        Assert.InRange(measures.OvershootPercent / expected, 0.99, 1.01);
        Assert.Equal(1, measures.FinalValue, 9);
        double peak = Math.PI / (wn * Math.Sqrt(1 - (zeta * zeta)));
        Assert.InRange(measures.PeakTime / peak, 0.99, 1.01);
    }

    [Theory]
    [InlineData(0.2, 1)]
    [InlineData(0.5, 1)]
    [InlineData(0.7, 1)]
    [InlineData(1.0, 1)]
    [InlineData(0.5, 3)]
    [InlineData(1.0, 2)]
    public void SecondOrder_SettlingTime_MatchesTheClosedForm(double zeta, double wn)
    {
        string transfer = $"{Text(wn * wn)}/(s^2 + {Text(2 * zeta * wn)}*s + {Text(wn * wn)})";

        StepMeasures measures = Measure(transfer);

        double expected = SettlingByScan(Closed(zeta, wn), 12 / (zeta * wn));
        Assert.InRange(measures.SettlingTime!.Value / expected, 0.99, 1.01);
    }

    [Theory]
    [InlineData(0.2, 1)]
    [InlineData(0.5, 1)]
    [InlineData(0.7, 1)]
    [InlineData(1.0, 1)]
    public void SecondOrder_RiseTime_MatchesTheClosedForm(double zeta, double wn)
    {
        string transfer = $"{Text(wn * wn)}/(s^2 + {Text(2 * zeta * wn)}*s + {Text(wn * wn)})";
        Func<double, double> y = Closed(zeta, wn);

        double Cross(double level)
        {
            double t = 0;
            while (y(t) < level)
            {
                t += 1e-5;
            }

            return t;
        }

        StepMeasures measures = Measure(transfer);

        Assert.InRange(measures.RiseTime!.Value / (Cross(0.9) - Cross(0.1)), 0.99, 1.01);
    }

    [Fact]
    public void CriticallyDamped_HasNoOvershoot()
    {
        Assert.Equal(0, Measure("1/(s^2 + 2*s + 1)").OvershootPercent);
    }

    [Theory]
    [InlineData(0.5, 1)]
    [InlineData(2, 3)]
    [InlineData(10, 0.5)]
    public void FirstOrder_TimeConstant_GivesRiseAndSettlingTimes(double tau, double gain)
    {
        StepMeasures measures = Measure($"{Text(gain)}/({Text(tau)}*s + 1)");

        Assert.Equal(gain, measures.FinalValue, 9);
        Assert.Equal(0, measures.OvershootPercent);
        Assert.InRange(measures.RiseTime!.Value / (tau * Math.Log(9)), 0.99, 1.01);
        Assert.InRange(measures.SettlingTime!.Value / (tau * Math.Log(50)), 0.99, 1.01);
        Assert.InRange(StepAtTau(tau, gain), 0.99, 1.01);
    }

    // At t = τ the response of a first-order system is 63,2 % of the final value.
    private static double StepAtTau(double tau, double gain)
    {
        RationalFunction function = BlockValues.Parse($"{Text(gain)}/({Text(tau)}*s + 1)");
        StepResponse response = StepResponse.Of(function);
        int index = response.Times.ToList().FindIndex(t => t >= tau);
        double y = response.Values[index - 1] + ((response.Values[index] - response.Values[index - 1]) * (tau - response.Times[index - 1]) / (response.Times[index] - response.Times[index - 1]));
        return y / (gain * (1 - Math.Exp(-1)));
    }

    private static string Text(double value) => value.ToString("0.########", System.Globalization.CultureInfo.InvariantCulture);
}
