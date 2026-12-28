using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Plots;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>The window „Wykres rozwiązania” (LDZ-011): a line and the points of the simulation, x(0⁺) and x(∞), the readout.</summary>
public sealed class SolutionPlotFormTests
{
    [Fact]
    public void TheSolvedEquation_HasItsPlot()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationBox.Text = "3x' + e^(-t) + x = 4, x(0+) = 1";
        Assert.True(form.Solve());

        using SolutionPlotForm plot = form.ShowPlot()!;

        Assert.Equal(15, plot.End, 6);
        Assert.Equal(2, plot.Chart.Series.Count);
        Assert.False(plot.Chart.Series[0].Dots);
        Assert.True(plot.Chart.Series[1].Dots);
        Assert.Equal(["x(0⁺) = 1", "x(∞) = 4"], plot.Chart.Annotations.Select(note => note.Label));
        Assert.NotEmpty(plot.Simulated);
    }

    [Fact]
    public void TheCursor_ReadsTheValue()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationBox.Text = "3x' + e^(-t) + x = 4, x(0+) = 1";
        Assert.True(form.Solve());
        using SolutionPlotForm plot = form.ShowPlot()!;

        plot.Chart.MoveCursor(plot.Chart.Frame!.PixelX(5));

        Assert.Contains("x(t)", plot.Readout, StringComparison.Ordinal);
        Assert.NotEqual(Ui.SolutionPlotHint, plot.Readout);
    }

    [Fact]
    public void ARectangularPulse_IsPlottedWithItsDelay()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationBox.Text = "x' + x = 1(t) - 1(t-2), x(0) = 0";
        Assert.True(form.Solve());

        using SolutionPlotForm plot = form.ShowPlot()!;

        Assert.True(plot.End >= 7, $"{plot.End}");
        Assert.NotEmpty(plot.Simulated);
        Assert.Equal(["x(0⁺) = 0", "x(∞) = 0"], plot.Chart.Annotations.Select(note => note.Label));
    }

    [Fact]
    public void WithoutAnEquation_ThereIsNoPlot()
    {
        using LaplaceForm form = new(Theme.Light);

        Assert.Null(form.ShowPlot());
        Assert.Equal(Ui.SolutionPlotNothing, form.StatusText);
    }

    [Fact]
    public void ADotSeries_IsDrawnAsPoints()
    {
        using var chart = new LineChartView { Width = 300, Height = 200 };
        chart.Series = [new PlotSeries("p", [0, 1, 2], [0, 1, 0], Dots: true)];
        using var picture = new Bitmap(300, 200);

        chart.DrawToBitmap(picture, new Rectangle(0, 0, 300, 200));

        Assert.True(chart.Series[0].Dots);
    }
}
