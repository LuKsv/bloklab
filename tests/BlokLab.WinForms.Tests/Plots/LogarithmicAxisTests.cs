using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Numeric;
using BlokLab.Editing;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Plots;
using BlokLab.WinForms.Solving;

namespace BlokLab.WinForms.Tests.Plots;

/// <summary>The logarithmic horizontal axis and the Bode plot built on it.</summary>
public class LogarithmicAxisTests
{
    [Fact]
    public void Decades_AreThePowersOfTenAroundTheData()
    {
        PlotAxis axis = PlotTicks.Decades(0.3, 450);

        Assert.True(axis.Logarithmic);
        Assert.Equal([0.1, 1, 10, 100, 1000], axis.Values);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(10, 10)]
    [InlineData(0.5, 0.5)]
    public void Decades_OfASinglePoint_SpanAtLeastOneDecade(double min, double max)
    {
        PlotAxis axis = PlotTicks.Decades(min, max);

        Assert.True(axis.Values.Count >= 2);
        Assert.True(axis.Min <= min && axis.Max >= max);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(1, double.PositiveInfinity)]
    public void Decades_NeedPositiveFiniteLimits(double min, double max) =>
        Assert.Throws<ArgumentException>(() => PlotTicks.Decades(min, max));

    [Fact]
    public void Fraction_IsTheShareOfTheLogarithm()
    {
        PlotAxis axis = PlotTicks.Decades(0.1, 1000);

        Assert.Equal(0, axis.Fraction(0.1), 9);
        Assert.Equal(0.25, axis.Fraction(1), 9);
        Assert.Equal(0.5, axis.Fraction(10), 9);
        Assert.Equal(0.75, axis.Fraction(100), 9);
        Assert.Equal(1, axis.Fraction(1000), 9);
        Assert.Equal(0.5 + (Math.Log10(3) / 4), axis.Fraction(30), 9);
    }

    [Theory]
    [InlineData(0.1)]
    [InlineData(2.5)]
    [InlineData(317.0)]
    [InlineData(1000.0)]
    public void ValueX_IsTheInverseOfPixelX_OnALogarithmicAxis(double x)
    {
        var frame = new PlotFrame(new RectangleF(50, 10, 500, 300), PlotTicks.Decades(0.1, 1000), PlotTicks.Nice(-60, 20));

        // The pixel is a float, so the value comes back with a relative error of about 1e-6.
        Assert.InRange(frame.ValueX(frame.PixelX(x)) / x, 0.9999, 1.0001);
    }

    [Fact]
    public void Axes_DropThePointsThatCannotBeOnALogarithmicAxis()
    {
        PlotSeries series = new("a", [0, -1, 1, 100], [5, 5, 6, 7]);

        (PlotAxis X, PlotAxis Y)? axes = PlotAxes.For([series], [], logarithmicX: true);

        Assert.Equal([1.0, 10, 100], axes!.Value.X.Values);
    }

    [Fact]
    public void TheCursor_FindsTheNearestPointByTheRatio()
    {
        using var chart = new LineChartView { LogarithmicX = true, Series = [new PlotSeries("a", [1, 10, 100], [1, 2, 3])] };

        // 4 is 4x from 1 but only 2.5x from 10; a linear distance would pick 1 (|4 - 1| = 3 < 6).
        chart.SetCursor(4);

        Assert.Equal(10, chart.CursorX);
    }

    [Fact]
    public void TheCursorOfOnePlot_IsFollowedByTheOther()
    {
        using var bode = new BodeView { Response = FrequencyResponse.Of(BlockValues.Parse("1/(s*(s+1))")) };
        double? moved = null;
        bode.PhaseChart.CursorMoved += (_, _) => moved = bode.PhaseChart.CursorX;
        bode.MagnitudeChart.Size = new Size(640, 360);
        PlotFrame frame = bode.MagnitudeChart.Frame!;

        bode.MagnitudeChart.MoveCursor(frame.PixelX(1.0));

        Assert.NotNull(bode.MagnitudeChart.CursorX);
        Assert.Equal(bode.MagnitudeChart.CursorX, bode.PhaseChart.CursorX);
        Assert.Null(moved);
        Assert.Equal(1.0, bode.MagnitudeChart.CursorX!.Value, 1);
        Assert.Contains("ω", bode.PhaseChart.Readout, StringComparison.Ordinal);
    }

    [Fact]
    public void BodeView_ShowsTheMagnitudeAndThePhaseOnLogarithmicAxes()
    {
        FrequencyResponse response = FrequencyResponse.Of(BlockValues.Parse("1/(s*(s+1))"));
        using var bode = new BodeView { Response = response };

        Assert.True(bode.MagnitudeChart.LogarithmicX);
        Assert.True(bode.PhaseChart.LogarithmicX);
        Assert.Equal(response.MagnitudeDb, bode.MagnitudeChart.Series[0].Y);
        Assert.Equal(response.PhaseDegrees, bode.PhaseChart.Series[0].Y);
        Assert.Equal(response.Frequencies, bode.PhaseChart.Series[0].X);
        Assert.NotNull(bode.MagnitudeChart.Frame);
    }

    [Fact]
    public void TheNumericTab_ShowsTheBodePlotOfTheTransfer()
    {
        using var form = new MainForm(() => false);
        form.Editor.Load(BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\nG1 = 1/(s*(s+1))\n"), "test");
        Assert.True(form.Solve());
        form.Solutions.Show(SolutionTab.Numeric);

        NumericSection section = form.SolutionPanel.Content.Controls.OfType<NumericSection>().Single();

        BodeView bode = section.Bode!;
        Assert.NotNull(bode);
        // 1/(jω(jω+1)) at ω = 1: |G| = 1/√2 (-3,01 dB) and the phase -90° - 45°.
        int index = bode.PhaseChart.Series[0].X.Select((x, i) => (x, i)).MinBy(p => Math.Abs(p.x - 1)).i;
        Assert.Equal(-3.0103, bode.MagnitudeChart.Series[0].Y[index], 2);
        Assert.Equal(-135.0, bode.PhaseChart.Series[0].Y[index], 1);
    }
}
