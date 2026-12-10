using BlokLab.Web.Components.Charts;

namespace BlokLab.Web.Tests.Components.Charts;

public class LineChartTests : BunitContext
{
    private static ChartSeries Sine(string name = "sin", double scale = 1)
    {
        double[] x = [.. Enumerable.Range(0, 101).Select(i => i * 0.0628)];
        return new ChartSeries(name, x, [.. x.Select(t => scale * Math.Sin(t))]);
    }

    [Fact]
    public void DrawsAnAxisLabelledGrid_AndOnePolylinePerSeries()
    {
        IRenderedComponent<LineChart> chart = Render<LineChart>(p => p.Add(c => c.Series, [Sine()]));

        Assert.Single(chart.FindAll("polyline.chart-line"));
        Assert.NotEmpty(chart.FindAll(".chart-grid-line"));
        Assert.Contains("0", chart.FindAll(".chart-tick-x").Select(t => t.TextContent));
        Assert.Contains("−1", chart.FindAll(".chart-tick-y").Select(t => t.TextContent));
        Assert.Equal("Wykres", chart.Find("svg").GetAttribute("aria-label"));
    }

    [Fact]
    public void AxisNames_AreShown()
    {
        IRenderedComponent<LineChart> chart = Render<LineChart>(p => p.Add(c => c.Series, [Sine()]).Add(c => c.XLabel, "t [s]").Add(c => c.YLabel, "y"));

        string[] labels = [.. chart.FindAll(".chart-axis-label").Select(t => t.TextContent)];
        Assert.Equal(["t [s]", "y"], labels);
    }

    [Fact]
    public void SeveralSeries_GetOwnColoursAndALegend_OneSeriesNoLegend()
    {
        IRenderedComponent<LineChart> two = Render<LineChart>(p => p.Add(c => c.Series, [Sine("a"), Sine("b", 0.5)]));
        IRenderedComponent<LineChart> one = Render<LineChart>(p => p.Add(c => c.Series, [Sine("a")]));

        Assert.Equal(["a", "b"], two.FindAll(".chart-legend-item").Select(i => i.TextContent));
        Assert.Single(two.FindAll("polyline.chart-series-1"));
        Assert.Empty(one.FindAll(".chart-legend"));
    }

    [Fact]
    public void Hovering_ShowsACursorWithTheReadout()
    {
        IRenderedComponent<LineChart> chart = Render<LineChart>(p => p.Add(c => c.Series, [Sine()]));
        Assert.Empty(chart.FindAll(".chart-cursor"));
        Assert.Empty(chart.FindAll(".chart-readout"));

        chart.FindAll(".chart-hover")[25].PointerEnter();

        Assert.Single(chart.FindAll(".chart-cursor"));
        string readout = chart.Find(".chart-readout").TextContent;
        Assert.Contains("t = ", readout, StringComparison.Ordinal);
        Assert.Contains("y = ", readout, StringComparison.Ordinal);
    }

    [Fact]
    public void LongSeries_GetAtMostAHundredAndTwentyHoverStrips()
    {
        double[] x = [.. Enumerable.Range(0, 2000).Select(i => i * 0.01)];
        ChartSeries series = new("s", x, [.. x.Select(Math.Cos)]);

        IRenderedComponent<LineChart> chart = Render<LineChart>(p => p.Add(c => c.Series, [series]));

        Assert.Equal(120, chart.FindAll(".chart-hover").Count);
    }

    [Fact]
    public void NoDrawablePoints_RendersAnEmptyFrameWithoutFailing()
    {
        ChartSeries bad = new("x", [double.NaN, 1], [1, double.PositiveInfinity]);

        IRenderedComponent<LineChart> chart = Render<LineChart>(p => p.Add(c => c.Series, [bad]));

        Assert.Empty(chart.FindAll("polyline"));
        Assert.Empty(chart.FindAll(".chart-grid-line"));
    }

    [Fact]
    public void FlatSeries_StillGetsARange()
    {
        ChartSeries flat = new("f", [0, 1, 2], [5, 5, 5]);

        IRenderedComponent<LineChart> chart = Render<LineChart>(p => p.Add(c => c.Series, [flat]));

        Assert.Contains("5", chart.FindAll(".chart-tick-y").Select(t => t.TextContent));
    }
}
