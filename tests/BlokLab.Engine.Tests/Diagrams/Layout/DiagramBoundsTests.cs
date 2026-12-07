using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;

namespace BlokLab.Engine.Tests.Diagrams.Layout;

public sealed class DiagramBoundsTests
{
    [Fact]
    public void GetBounds_IncludesElementsAndRoutedWireDetours()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new BranchElement("source", "P1", new GridPoint(10, 0)))
            .AddElement(new SumElement("target", "S1", new GridPoint(3, 2), [new(Sign.Minus, Side.Left)], Orientation.Right));
        diagram = diagram.Connect(PortRef.Out("source"), PortRef.In("target"));

        // The feedback runs below the sum (y = 5) and enters its left input from x = 1.
        Assert.Equal(new GridRectangle(1, 0, 9, 5), DiagramBounds.GetBounds(diagram));
    }

    [Fact]
    public void GetBounds_EmptyDiagram_ReturnsOriginRectangle()
    {
        Assert.Equal(new GridRectangle(0, 0, 0, 0), DiagramBounds.GetBounds(Diagram.Empty));
    }

    [Fact]
    public void Fit_CentersAspectPreservingBoundsInsideViewportPadding()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("source", "U", new GridPoint(-4, 2)))
            .AddElement(new OutputElement("target", "Y", new GridPoint(3, 6)));

        ViewportTransform transform = ViewportTransform.Fit(diagram, 200, 100, padding: 10);
        (double left, double top) = transform.Transform(new GridPoint(-4, 2));
        (double right, double bottom) = transform.Transform(new GridPoint(6, 8));

        Assert.Equal(80.0 / 6, transform.Scale, precision: 10);
        Assert.Equal(33.3333333333, left, precision: 8);
        Assert.Equal(10, top, precision: 10);
        Assert.Equal(166.6666666667, right, precision: 8);
        Assert.Equal(90, bottom, precision: 10);
    }

    [Fact]
    public void Fit_PointOnlyBounds_UsesUnitScaleAndCentersPoint()
    {
        Diagram diagram = Diagram.Empty.AddElement(new BranchElement("point", "P1", new GridPoint(-5, 8)));

        ViewportTransform transform = ViewportTransform.Fit(diagram, 100, 80, padding: 5);

        Assert.Equal(1, transform.Scale);
        Assert.Equal((50d, 40d), transform.Transform(new GridPoint(-5, 8)));
    }

    [Theory]
    [InlineData(0d, 100d, 0d)]
    [InlineData(100d, 0d, 0d)]
    [InlineData(100d, 100d, -1d)]
    [InlineData(100d, 100d, 50d)]
    public void Fit_InvalidViewportOrPadding_ReportsArgument(double width, double height, double padding)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ViewportTransform.Fit(Diagram.Empty, width, height, padding));
    }
}
