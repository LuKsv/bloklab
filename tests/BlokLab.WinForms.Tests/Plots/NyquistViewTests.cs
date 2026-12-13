using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Frequency;
using BlokLab.WinForms.Plots;

namespace BlokLab.WinForms.Tests.Plots;

public class NyquistViewTests
{
    private static NyquistView Show(string openLoop) => new() { Plot = NyquistPlot.Of(BlockValues.Parse(openLoop)) };

    [Fact]
    public void TheCurve_HasTwoBranches_MirroredInTheRealAxis()
    {
        using NyquistView view = Show("5/(s+1)^3");

        Assert.Equal([Ui.NyquistPositive, Ui.NyquistNegative], view.Chart.Series.Select(s => s.Name));
        PlotSeries positive = view.Chart.Series[0];
        PlotSeries negative = view.Chart.Series[1];
        Assert.Equal(positive.X.Reverse(), negative.X);
        Assert.Equal(positive.Y.Select(y => -y).Reverse(), negative.Y);
        Assert.Contains(view.Chart.Annotations, note => note.Vertical && note.Value == -1);
        Assert.NotNull(view.Chart.Frame);
    }

    [Fact]
    public void TheSummary_SaysNPZ_AndTheVerdict()
    {
        using NyquistView unstable = Show("10/(s+1)^3");
        using NyquistView stable = Show("5/(s+1)^3");

        Assert.Contains("N = 2", unstable.Summary.Text, StringComparison.Ordinal);
        Assert.Contains("Z = N + P = 2", unstable.Summary.Text, StringComparison.Ordinal);
        Assert.Contains("niestabilny", unstable.Summary.Text, StringComparison.Ordinal);
        Assert.Contains("N = 0", stable.Summary.Text, StringComparison.Ordinal);
        Assert.EndsWith(Ui.NyquistStable, stable.Summary.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void ACurveThroughMinusOne_SaysSo() =>
        Assert.Equal(Ui.NyquistOnPoint, Show("8/(s+1)^3").Summary.Text);

    [Fact]
    public void AnIntegrator_IsClippedToTheWindow()
    {
        using NyquistView view = Show("1/(s*(s+1))");

        Assert.All(view.Chart.Series[0].Points, p => Assert.True(Math.Abs(p.X) <= NyquistView.Window && Math.Abs(p.Y) <= NyquistView.Window));
        Assert.NotEmpty(view.Chart.Series[0].Points);
    }

    [Fact]
    public void AnImproperTransfer_ShowsTheMessageAndNoCurve()
    {
        using NyquistView view = Show("s^2/(s+1)");

        Assert.Empty(view.Chart.Series);
        Assert.Contains("niewłaściwa", view.Summary.Text, StringComparison.Ordinal);
    }
}
