using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;

namespace BlokLab.Editing.Tests;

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

    [Fact]
    public void Fit_WithMaximumScale_DoesNotEnlargeASmallDiagram_AndCentresIt()
    {
        Diagram diagram = Diagram.Empty.AddElement(new SumElement("e1", "S1", new GridPoint(10, 20), [new(Sign.Plus, Side.Left)], Orientation.Right));
        CanvasViewState view = new();

        view.Fit(diagram, 800, 600, padding: 12, maximumScale: 20);

        Assert.Equal(20, view.Transform.Scale);
        Assert.Equal(1, view.Zoom);
        // The centre of the 2 × 2 sum (11, 21) is in the middle of the viewport.
        Assert.Equal((400d, 300d), view.Transform.Transform(new GridPoint(11, 21)));
    }

    [Fact]
    public void Fit_EmptyDiagram_WithMaximumScale_UsesThatScaleAroundTheOrigin()
    {
        CanvasViewState view = new();

        view.Fit(Diagram.Empty, 800, 600, maximumScale: 16);

        Assert.Equal(new ViewportTransform(16, 400, 300), view.Transform);
    }

    [Fact]
    public void Fit_LargeDiagram_IsNotAffectedByTheMaximumScale()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", new GridPoint(0, 0)))
            .AddElement(new OutputElement("e2", "Y", new GridPoint(200, 0)));
        CanvasViewState free = new();
        CanvasViewState capped = new();

        free.Fit(diagram, 800, 600);
        capped.Fit(diagram, 800, 600, maximumScale: 20);

        Assert.Equal(free.Transform, capped.Transform);
    }

    [Fact]
    public void Fit_LargeDiagram_IsNotShrunkBelowTheMinimumScale_AndStartsAtItsLeftEdge()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", new GridPoint(0, -1)))
            .AddElement(new OutputElement("e2", "Y", new GridPoint(200, -1)));
        CanvasViewState view = new();

        view.Fit(diagram, 800, 600, padding: 24, maximumScale: 20, minimumScale: 15);

        Assert.Equal(15, view.Transform.Scale);
        Assert.Equal(24, view.Transform.Transform(new GridPoint(0, 0)).X, 6);
        Assert.Equal(300, view.Transform.Transform(new GridPoint(0, 0)).Y, 6);
        view.PanBy(-500, 0);
        Assert.Equal(-476, view.Transform.Transform(new GridPoint(0, 0)).X, 6);
    }

    [Fact]
    public void Fit_ADiagramThatFits_IsNotChangedByTheMinimumScale()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", new GridPoint(0, 0)))
            .AddElement(new OutputElement("e2", "Y", new GridPoint(30, 0)));
        CanvasViewState free = new();
        CanvasViewState floored = new();

        free.Fit(diagram, 800, 600, maximumScale: 20);
        floored.Fit(diagram, 800, 600, maximumScale: 20, minimumScale: 15);

        Assert.Equal(free.Transform, floored.Transform);
    }

    [Fact]
    public void ZoomWithMaximumScale_HasWallsAroundTheStartingSize()
    {
        CanvasViewState view = new();
        view.Fit(Diagram.Empty.AddElement(new InputElement("input", "U", new GridPoint(0, 0))), 800, 600, maximumScale: 14);
        Assert.Equal(14, view.Transform.Scale);

        view.ZoomAt(-100000, 400, 300);
        Assert.Equal(14 * CanvasViewState.MaximumOfMaximumScale, view.Transform.Scale, 6);

        view.ZoomAt(100000, 400, 300);
        Assert.Equal(14 * CanvasViewState.MinimumOfMaximumScale, view.Transform.Scale, 6);
    }

    [Fact]
    public void ZoomWithMaximumScale_BigDiagramKeepsItsOwnFitAsTheLowerWall()
    {
        CanvasViewState view = new();
        Diagram wide = Diagram.Empty
            .AddElement(new InputElement("a", "U", new GridPoint(0, 0)))
            .AddElement(new OutputElement("b", "Y", new GridPoint(2000, 0)));
        view.Fit(wide, 800, 600, maximumScale: 14);
        double fitted = view.Transform.Scale;
        Assert.True(fitted < 14 * CanvasViewState.MinimumOfMaximumScale);

        view.ZoomAt(100000, 400, 300);

        Assert.Equal(fitted, view.Transform.Scale, 6);
    }
}
