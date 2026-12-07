using BlokLab.Engine.Diagrams;
using BlokLab.Web.State;

namespace BlokLab.Web.Tests.State;

public sealed class CanvasViewStateTests
{
    [Fact]
    public void Fit_ConvertsScreenPointsBackToNearestGridPoint()
    {
        Diagram diagram = Diagram.Empty.AddElement(new InputElement("input", "U", new GridPoint(-3, 2)));
        CanvasViewState view = new();

        view.Fit(diagram, 400, 300, padding: 20);
        (double x, double y) = view.Transform.Transform(new GridPoint(-1, 3));

        Assert.Equal(new GridPoint(-1, 3), view.ToGridPoint(x, y));
    }

    [Fact]
    public void ZoomAt_PreservesGridPointUnderCursorAndClampsRange()
    {
        CanvasViewState view = new();
        view.Fit(Diagram.Empty, 400, 300);
        GridPoint beforeZoom = view.ToGridPoint(125, 90);

        view.ZoomAt(-100, 125, 90);
        GridPoint afterZoom = view.ToGridPoint(125, 90);
        view.ZoomAt(-10000, 125, 90);

        Assert.Equal(beforeZoom, afterZoom);
        Assert.Equal(4, view.Zoom);
        view.ZoomAt(10000, 125, 90);
        Assert.Equal(0.25, view.Zoom);
    }

    [Fact]
    public void PanBy_MovesGridPointInViewportSpace()
    {
        CanvasViewState view = new();
        view.Fit(Diagram.Empty, 400, 300);
        (double x, double y) = view.Transform.Transform(new GridPoint(0, 0));

        view.PanBy(15, -8);

        Assert.Equal((x + 15, y - 8), view.Transform.Transform(new GridPoint(0, 0)));
    }
}
