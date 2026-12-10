using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Web.Components.Canvas;
using BlokLab.Web.Services;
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
    public void Sum_DefaultStyle_ShowsSigmaAndSigns_WithoutFilledFields()
    {
        SumElement sum = new("e1", "S1", default, [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Minus, Side.Bottom)], Orientation.Right);

        IRenderedComponent<DiagramElementView> view = Render<DiagramElementView>(parameters => parameters.Add(item => item.Element, sum));

        Assert.Equal("Σ", view.Find("text.sum-name").TextContent);
        Assert.Equal(["+", "−"], view.FindAll("text.sum-sign").Select(sign => sign.TextContent));
        Assert.Empty(view.FindAll("path.sum-field-filled"));
        Assert.Empty(view.FindAll("path.sum-field-lines"));
    }

    [Fact]
    public void Sum_FilledFieldStyle_DrawsQuartersAndFillsOnlyTheNegativeInputs()
    {
        SumElement sum = new("e1", "S1", default, [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Minus, Side.Bottom), new SumInput(Sign.Minus, Side.Top)], Orientation.Right);

        IRenderedComponent<DiagramElementView> view = Render<DiagramElementView>(parameters => parameters
            .Add(item => item.Element, sum)
            .Add(item => item.SumStyle, SumStyle.FilledField));

        Assert.NotNull(view.Find("path.sum-field-lines"));
        Assert.Equal(2, view.FindAll("path.sum-field-filled").Count);
        Assert.Empty(view.FindAll("text.sum-sign"));
        Assert.Empty(view.FindAll("text.sum-name"));
        // The click targets that toggle a sign stay, with the sign in the accessible name.
        Assert.Equal(3, view.FindAll("circle.sum-sign-hit").Count);
        Assert.Contains("−", view.FindAll("circle.sum-sign-hit")[1].GetAttribute("aria-label"), StringComparison.Ordinal);
    }

    [Fact]
    public void Sum_ChangingTheStyle_RedrawsTheElement()
    {
        SumElement sum = new("e1", "S1", default, [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Minus, Side.Bottom)], Orientation.Right);
        IRenderedComponent<DiagramElementView> view = Render<DiagramElementView>(parameters => parameters.Add(item => item.Element, sum));
        Assert.Empty(view.FindAll("path.sum-field-filled"));

        view.Render(parameters => parameters.Add(item => item.Element, sum).Add(item => item.SumStyle, SumStyle.FilledField));

        Assert.Single(view.FindAll("path.sum-field-filled"));
    }

    [Fact]
    public void NumberedSumAndPickoff_ShowTheirNumber_EditorNamesStayHidden()
    {
        SumElement numbered = new("e1", "w3", default, [new SumInput(Sign.Plus, Side.Left), new SumInput(Sign.Minus, Side.Bottom)], Orientation.Right);
        BranchElement pickoff = new("e2", "w12", default);
        BranchElement editorNamed = new("e3", "P1", default);

        Assert.Equal("3", Render<DiagramElementView>(parameters => parameters.Add(item => item.Element, numbered)).Find("text.node-number").TextContent);
        Assert.Equal("12", Render<DiagramElementView>(parameters => parameters.Add(item => item.Element, pickoff)).Find("text.node-number").TextContent);
        Assert.Empty(Render<DiagramElementView>(parameters => parameters.Add(item => item.Element, editorNamed)).FindAll("text.node-number"));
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
