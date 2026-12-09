using System.Collections.Immutable;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Web.Components.Solution;
using BlokLab.Web.State;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Components.Solution;

public sealed class MiniDiagramTests : BunitContext
{
    private static readonly Diagram Loop = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n");

    public MiniDiagramTests() => Services.AddSingleton(Ui.EditorTexts).AddScoped<EditorState>();

    private IRenderedComponent<MiniDiagram> Show(Diagram diagram, params DiagramHighlight[] highlights) =>
        Render<MiniDiagram>(p => p.Add(c => c.Diagram, AutoLayout(diagram)).Add(c => c.Highlights, highlights));

    private static Diagram AutoLayout(Diagram d) => BlokLab.Engine.Diagrams.Layout.AutoLayout.Arrange(d);

    [Fact]
    public void Renders_EveryElementAndWire_ReadOnly()
    {
        Diagram diagram = AutoLayout(Loop);

        IRenderedComponent<MiniDiagram> view = Show(Loop);

        Assert.Equal(diagram.Elements.Length, view.FindAll("g.diagram-element").Count);
        Assert.Equal(diagram.Wires.Length, view.FindAll("path.diagram-wire").Count);
        Assert.Empty(view.FindAll("circle.element-port"));
        Assert.Empty(view.FindAll("path.diagram-wire-hit"));
        Assert.Equal(Ui.MiniDiagramLabel, view.Find("svg.mini-diagram").GetAttribute("aria-label"));
    }

    [Fact]
    public void ViewBox_ContainsTheWholeDiagram_WithAMargin()
    {
        Diagram diagram = AutoLayout(Loop);
        BlokLab.Engine.Diagrams.Layout.GridRectangle bounds = BlokLab.Engine.Diagrams.Layout.DiagramBounds.GetBounds(diagram);

        string[] box = Show(Loop).Find("svg.mini-diagram").GetAttribute("viewBox")!.Split(' ');

        Assert.True(int.Parse(box[0]) < bounds.X);
        Assert.True(int.Parse(box[1]) < bounds.Y);
        Assert.True(int.Parse(box[0]) + int.Parse(box[2]) > bounds.Right);
        Assert.True(int.Parse(box[1]) + int.Parse(box[3]) > bounds.Bottom);
    }

    [Fact]
    public void Highlights_MarkElementsAndWires_WithTheirStyles()
    {
        Diagram diagram = AutoLayout(Loop);
        string g1 = diagram.FindByName("G1")!.Id;
        string h1 = diagram.FindByName("H1")!.Id;
        string wire = diagram.Wires[0].Id;
        DiagramHighlight added = new([g1], [wire], HighlightStyle.New);
        DiagramHighlight removed = new([h1], [], HighlightStyle.Replaced);

        IRenderedComponent<MiniDiagram> view = Show(Loop, added, removed);

        Assert.Contains("hl-new", view.Find($"g[data-element-id='{g1}']").GetAttribute("class"), StringComparison.Ordinal);
        Assert.Contains("hl-replaced", view.Find($"g[data-element-id='{h1}']").GetAttribute("class"), StringComparison.Ordinal);
        Assert.Contains("hl-new", view.Find($"path.diagram-wire[data-wire-id='{wire}']").GetAttribute("class"), StringComparison.Ordinal);
        Assert.Single(view.FindAll("g.hl-replaced"));
    }

    [Fact]
    public void EditorSelectionAndHighlights_DoNotLeakIntoTheThumbnail()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        Diagram diagram = AutoLayout(Loop);
        editor.Apply(_ => diagram, "test");
        editor.SetSelection([diagram.FindByName("G1")!.Id]);

        IRenderedComponent<MiniDiagram> view = Show(Loop);

        Assert.Empty(view.FindAll("g.selected"));
    }

    [Fact]
    public void TwoThumbnails_HaveDifferentArrowMarkers_UsedByTheirWires()
    {
        IRenderedComponent<MiniDiagram> a = Show(Loop);
        IRenderedComponent<MiniDiagram> b = Show(Loop);

        string idA = a.Find("marker").Id!;
        string idB = b.Find("marker").Id!;

        Assert.NotEqual(idA, idB);
        Assert.All(a.FindAll("path.diagram-wire"), w => Assert.Equal($"url(#{idA})", w.GetAttribute("marker-end")));
    }

    [Fact]
    public void EmptyDiagram_RendersAnEmptyFrame()
    {
        IRenderedComponent<MiniDiagram> view = Render<MiniDiagram>(p => p.Add(c => c.Diagram, Diagram.Empty));

        Assert.Empty(view.FindAll("g.diagram-element"));
        Assert.NotEmpty(view.Find("svg.mini-diagram").GetAttribute("viewBox")!);
    }
}
