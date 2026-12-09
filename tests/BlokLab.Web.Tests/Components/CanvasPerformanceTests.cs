using BlokLab.Editing;
using System.Diagnostics;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Web.Components.Canvas;
using BlokLab.Web.Services;
using BlokLab.Web.State;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Components;

public sealed class CanvasPerformanceTests : BunitContext
{
    private readonly ITestOutputHelper _output;

    public CanvasPerformanceTests(ITestOutputHelper output)
    {
        _output = output;
        Services.AddScoped<BrowserApi>();
        Services.AddSingleton(Ui.EditorTexts);
        Services.AddScoped<EditorState>();
        Services.AddScoped<SolutionState>();
        Services.AddScoped<StepPlayback>();
        Services.AddScoped<LearningMode>();
        Services.AddScoped<NotificationCenter>();
        var module = JSInterop.SetupModule("./js/interop.js");
        module.Setup<ElementSize>("getElementSize", _ => true).SetResult(new ElementSize(1200, 800));
        module.SetupVoid("capturePointer", _ => true).SetVoidResult();
        module.SetupVoid("releasePointer", _ => true).SetVoidResult();
    }

    internal static Diagram FortyElementDiagram()
    {
        Diagram diagram = new RandomDiagramGenerator(4040, new RandomDiagramOptions(14, 8, 3)).Generate();
        return AutoLayout.Arrange(diagram);
    }

    [Fact]
    public void DraggingOneElementAmongForty_RedrawsOnlyThatElementAndItsWires()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        Diagram diagram = FortyElementDiagram();
        editor.Load(diagram, "test");
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>();
        Element moved = diagram.Elements.OfType<BlockElement>().First();
        canvas.InvokeAsync(() => editor.SelectElement(moved.Id));

        Stopwatch stopwatch = Stopwatch.StartNew();
        const int Steps = 40;
        for (int step = 0; step < Steps; step++)
        {
            canvas.Find("svg").KeyDown(step % 2 == 0 ? "ArrowDown" : "ArrowUp");
        }

        stopwatch.Stop();
        int elementRenders = canvas.FindComponents<DiagramElementView>().Sum(view => view.RenderCount - 1);
        int wireRenders = canvas.FindComponents<DiagramWireView>().Sum(view => view.RenderCount - 1);
        Assert.InRange(diagram.Elements.Length, 35, 45);
        Assert.Equal(Steps + 1, elementRenders); // the selection, then one redraw per step
        Assert.True(wireRenders <= Steps * 4, $"Too many wire redraws: {wireRenders}.");
        _output.WriteLine($"elements {diagram.Elements.Length}, wires {diagram.Wires.Length}, {stopwatch.Elapsed.TotalMilliseconds / Steps:0.00} ms per step, element renders {elementRenders}, wire renders {wireRenders}");
    }

    [Fact]
    public void PointerMoveWithinSameGridCell_DoesNotRenderCanvas()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        editor.Load(FortyElementDiagram(), "test");
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>();
        int before = canvas.RenderCount;

        canvas.Find("svg").PointerMove(new Microsoft.AspNetCore.Components.Web.PointerEventArgs { OffsetX = 100, OffsetY = 100 });
        canvas.Find("svg").PointerMove(new Microsoft.AspNetCore.Components.Web.PointerEventArgs { OffsetX = 101, OffsetY = 100 });

        Assert.Equal(before, canvas.RenderCount);

        canvas.InvokeAsync(() => editor.SetTool(EditorTool.AddSum));
        int afterTool = canvas.RenderCount;
        canvas.Find("svg").PointerMove(new Microsoft.AspNetCore.Components.Web.PointerEventArgs { OffsetX = 300, OffsetY = 200 });

        Assert.True(canvas.RenderCount > afterTool, "Moving the placement preview must redraw the canvas.");
        Assert.NotEmpty(canvas.FindAll(".diagram-preview"));
    }
}
