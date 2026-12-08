using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Web.Components.Canvas;
using BlokLab.Web.State;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Components;

public sealed class DiagramElementViewTests : BunitContext
{
    public DiagramElementViewTests() => Services.AddSingleton(Ui.EditorTexts).AddScoped<EditorState>();

    [Fact]
    public void Block_RendersShapeMathMlValueAndOrientation()
    {
        BlockElement block = new("e1", "G1", new GridPoint(4, 5), "10/(s+1)", Orientation.Left);
        IRenderedComponent<DiagramElementView> view = Render<DiagramElementView>(parameters => parameters.Add(item => item.Element, block));

        Assert.Equal("Left", view.Find(".diagram-block").GetAttribute("data-orientation"));
        Assert.Equal("G1", view.Find("text.element-name").TextContent);
        Assert.NotNull(view.Find("rect.block-shape"));
        Assert.Equal("FOREIGNOBJECT", view.Find("foreignObject").TagName);
        Assert.NotNull(view.Find("math mfrac"));
        Assert.Contains("data-element-id=\"e1\"", view.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void SymbolicBlock_RendersItsNameWithoutValueLabel()
    {
        BlockElement block = new("e1", "G2", default, null, Orientation.Up);
        IRenderedComponent<DiagramElementView> view = Render<DiagramElementView>(parameters => parameters.Add(item => item.Element, block));

        Assert.Empty(view.FindAll("text.element-name"));
        Assert.Equal("Up", view.Find(".diagram-block").GetAttribute("data-orientation"));
        Assert.Equal("G", view.Find("foreignObject mi").TextContent);
        Assert.Equal("2", view.Find("foreignObject mn").TextContent);
    }

    [Fact]
    public void Sum_RendersSignsAndOutputOrientation()
    {
        SumElement sum = new("e1", "S1", default, [new(Sign.Plus, Side.Left), new(Sign.Minus, Side.Bottom)], Orientation.Down);
        IRenderedComponent<DiagramElementView> view = Render<DiagramElementView>(parameters => parameters.Add(item => item.Element, sum));

        Assert.Equal("Down", view.Find(".diagram-sum").GetAttribute("data-orientation"));
        Assert.Equal(["+", "−"], view.FindAll("text.sum-sign").Select(sign => sign.TextContent));
        Assert.Contains("V 2.75", view.Find(".diagram-sum path.signal-direction").GetAttribute("d"), StringComparison.Ordinal);
    }

    [Fact]
    public void BranchInputAndOutput_RenderTheirSvgSymbolsAndNames()
    {
        IRenderedComponent<DiagramElementView> branch = Render<DiagramElementView>(parameters => parameters.Add(
            item => item.Element,
            new BranchElement("branch", "P1", default)));
        IRenderedComponent<DiagramElementView> input = Render<DiagramElementView>(parameters => parameters.Add(
            item => item.Element,
            new InputElement("input", "U", default)));
        IRenderedComponent<DiagramElementView> output = Render<DiagramElementView>(parameters => parameters.Add(
            item => item.Element,
            new OutputElement("output", "Y", default)));

        Assert.NotNull(branch.Find("circle.branch-dot"));
        Assert.Equal("U", input.Find("text.signal-name").TextContent);
        Assert.Equal("Y", output.Find("text.signal-name").TextContent);
        Assert.NotNull(input.Find("path.input-element"));
        Assert.NotNull(output.Find("path.output-element"));
    }
}
