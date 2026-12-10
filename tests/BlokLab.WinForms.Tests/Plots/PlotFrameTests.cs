using System.Numerics;
using BlokLab.Engine.Numeric;
using BlokLab.WinForms.Plots;

namespace BlokLab.WinForms.Tests.Plots;

public class PlotFrameTests
{
    private static PlotFrame Frame() => new(new RectangleF(50, 10, 500, 300), PlotTicks.Nice(0, 10), PlotTicks.Nice(-1, 1));

    [Fact]
    public void Pixels_RunLeftToRight_AndBottomToTop()
    {
        PlotFrame frame = Frame();

        Assert.Equal(50F, frame.PixelX(0), 3);
        Assert.Equal(550F, frame.PixelX(10), 3);
        Assert.Equal(300F, frame.PixelX(5), 3);
        Assert.Equal(310F, frame.PixelY(frame.Y.Min), 3);
        Assert.Equal(10F, frame.PixelY(frame.Y.Max), 3);
        Assert.Equal(160F, frame.PixelY(0), 3);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(3.7)]
    [InlineData(10.0)]
    public void ValueX_IsTheInverseOfPixelX(double x) => Assert.Equal(x, Frame().ValueX(Frame().PixelX(x)), 3);

    [Theory]
    [InlineData(-1.0)]
    [InlineData(0.25)]
    [InlineData(1.0)]
    public void ValueY_IsTheInverseOfPixelY(double y) => Assert.Equal(y, Frame().ValueY(Frame().PixelY(y)), 3);

    [Fact]
    public void AreaFor_LeavesTheMargins_AndNeverCollapses()
    {
        RectangleF area = PlotFrame.AreaFor(new Size(640, 360), 56, 12, 16, 44);

        Assert.Equal(new RectangleF(56, 12, 568, 304), area);
        Assert.True(PlotFrame.AreaFor(new Size(10, 10), 56, 12, 16, 44).Width >= 1);
    }

    [Fact]
    public void Axes_CoverTheDataAndTheReferenceLines()
    {
        PlotSeries series = new("y", [0, 1, 2], [0, 0.5, 1]);

        (PlotAxis x, PlotAxis y)? axes = PlotAxes.For([series], [PlotAnnotation.AtY(1.4, "a"), PlotAnnotation.AtX(2.9, "b")]);

        Assert.NotNull(axes);
        Assert.True(axes.Value.x.Max >= 2.9);
        Assert.True(axes.Value.y.Max >= 1.4);
        Assert.True(axes.Value.x.Min <= 0 && axes.Value.y.Min <= 0);
        Assert.Null(PlotAxes.For([], []));
        Assert.Null(PlotAxes.For([new PlotSeries("n", [double.NaN], [1])], []));
    }

    [Fact]
    public void NearestPoint_FindsTheClosestInX()
    {
        PlotSeries series = new("y", [0, 1, 2, 3], [0, 10, 20, 30]);

        Assert.Equal((2.0, 20.0), PlotAxes.NearestPoint(series, 1.8));
        Assert.Null(PlotAxes.NearestPoint(new PlotSeries("e", [], []), 1));
    }

    [Fact]
    public void LineChart_CursorSnapsToTheNearestPoint_AndLeavesTheArea()
    {
        using var chart = new LineChartView { Size = new Size(640, 360), XLabel = "t", YLabel = "y" };
        chart.Series = [new PlotSeries("y", [0, 1, 2, 3], [0, 10, 20, 30])];
        PlotFrame frame = chart.Frame!;

        chart.MoveCursor(frame.PixelX(1.9F));

        Assert.Equal(2.0, chart.CursorX);
        Assert.Contains("y: t = 2", chart.Readout, StringComparison.Ordinal);
        chart.MoveCursor(5);
        Assert.Null(chart.CursorX);
        Assert.Equal("", chart.Readout);
    }

    [Fact]
    public void PoleZeroMap_PlacesPolesAndZeros_AndFindsTheMarkerUnderThePixel()
    {
        // (s + 1) / (s^2 + 2s + 5): zero -1, poles -1 ± 2j.
        var roots = PolesAndZeros.Of(BlokLab.Engine.Diagrams.BlockValues.Parse("(s + 1)/(s^2 + 2*s + 5)"));
        using var map = new PoleZeroMapView { Size = new Size(640, 360), Roots = roots };

        Assert.Equal(3, map.Markers.Count);
        Assert.Equal(2, map.Markers.Count(marker => marker.IsPole));
        PlotMarker pole = map.Markers.First(marker => marker.IsPole && marker.Value.Imaginary > 0);
        PointF at = new(map.Frame.PixelX(pole.Value.Real), map.Frame.PixelY(pole.Value.Imaginary));

        Assert.Equal(pole, map.MarkerAt(at));
        Assert.Null(map.MarkerAt(new PointF(at.X + 60, at.Y + 60)));
        map.SetHover(pole);
        Assert.StartsWith(Ui.PoleZeroPole, map.Readout, StringComparison.Ordinal);
        Assert.Contains("+ 2j", map.Readout, StringComparison.Ordinal);
        Assert.Equal("−1 − 2j", PoleZeroMapView.Describe(new Complex(-1, -2)));
        Assert.Equal("−3", PoleZeroMapView.Describe(new Complex(-3, 0)));
    }
}
