using BlokLab.Editing;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Plots;
using BlokLab.WinForms.Solving;

namespace BlokLab.WinForms.Tests.Solving;

/// <summary>The chart of the exact and the simulated step response in the „Liczbowo” tab.</summary>
public sealed class ResponseComparisonChartTests
{
    private const string Loop = "wejścia: U\nwyjścia: Y\nU -> S1 -> K_p -> G1 -> P1 -> Y\nP1 -> -S1\nG1 = 1/(s*(s+2))\n";

    private static NumericSection Numbers(string script)
    {
        var form = new MainForm(() => false);
        form.Editor.Load(BlokScriptParser.Parse(script), "test");
        Assert.True(form.Solve());
        form.Solutions.Show(SolutionTab.Numeric);
        return form.SolutionPanel.Content.Controls.OfType<NumericSection>().Single();
    }

    [Fact]
    public void SecondOrderWithRationalFrequency_ShowsTwoLinesAndALegend()
    {
        // 5/(s^2 + 2s + 5): poles -1 +- 2j, so the exact response exists.
        NumericSection section = Numbers(Loop + "K_p = 5\n");

        LineChartView chart = section.ComparisonChart!;

        Assert.Equal([Ui.ComparisonAnalytic, Ui.ComparisonSimulated], chart.Series.Select(series => series.Name));
        Assert.True(chart.ShowLegend);
        Assert.Equal(2, chart.LegendItems.Select(item => item.Color).Distinct().Count());
        Assert.Equal(chart.Series[0].X.Count, chart.Series[1].Y.Count);
        Assert.NotNull(chart.Frame);
    }

    [Fact]
    public void TheLargestDifference_IsWrittenUnderTheChart()
    {
        NumericSection section = Numbers(Loop + "K_p = 5\n");

        Assert.StartsWith("Największa różnica obu odpowiedzi:", section.ComparisonMessage, StringComparison.Ordinal);
        Assert.Contains(section.Texts, text => text == section.ComparisonMessage);
    }

    [Fact]
    public void NoExactResponse_IsAPolishMessage_AndNoSecondChart()
    {
        // 4/(s^2 + 2s + 4): the poles -1 +- j*sqrt(3) are not rational.
        NumericSection section = Numbers(Loop + "K_p = 4\n");

        Assert.Null(section.ComparisonChart);
        Assert.NotNull(section.ComparisonMessage);
        Assert.Contains("niewymierne", section.ComparisonMessage, StringComparison.Ordinal);
        Assert.Contains(section.Texts, text => text == section.ComparisonMessage);
    }

    [Fact]
    public void WithoutValues_ThereIsNothingToCompare()
    {
        NumericSection section = Numbers(Loop);

        Assert.Null(section.ComparisonChart);
        Assert.Null(section.ComparisonMessage);
    }

    [Fact]
    public void ChartWithoutLegend_StillListsItsEntries()
    {
        using var chart = new LineChartView { Series = [new PlotSeries("a", [0, 1], [0, 1]), new PlotSeries("b", [0, 1], [1, 0])] };

        Assert.False(chart.ShowLegend);
        Assert.Equal(["a", "b"], chart.LegendItems.Select(item => item.Name));
    }

    [Fact]
    public void TheLegend_IsDrawnWithoutErrors()
    {
        using var chart = new LineChartView { Size = new Size(400, 240), ShowLegend = true, Series = [new PlotSeries("a", [0, 1], [0, 1]), new PlotSeries("b", [0, 1], [1, 0])] };
        using var bitmap = new Bitmap(400, 240);

        chart.DrawToBitmap(bitmap, new Rectangle(0, 0, 400, 240));

        Assert.Contains(Enumerable.Range(0, 240).SelectMany(y => Enumerable.Range(0, 400).Select(x => bitmap.GetPixel(x, y))), pixel => pixel.ToArgb() != Color.White.ToArgb() && pixel.ToArgb() != chart.BackColor.ToArgb());
    }
}
