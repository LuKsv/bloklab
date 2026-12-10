using BlokLab.Editing;
using BlokLab.Web.Components.Canvas;
using BlokLab.Web.Services;
using BlokLab.Web.State;
using AngleSharp.Dom;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Components;

public sealed class DiagramCanvasTests : BunitContext
{
    private readonly Bunit.BunitJSModuleInterop _module;

    public DiagramCanvasTests()
    {
        Services.AddScoped<BrowserApi>();
        Services.AddSingleton(Ui.EditorTexts);
        Services.AddScoped<EditorState>();
        Services.AddScoped<SolutionState>();
        Services.AddScoped<StepPlayback>();
        Services.AddScoped<LearningMode>();
        Services.AddScoped<NotificationCenter>();
        _module = JSInterop.SetupModule("./js/interop.js");
        _module.Setup<ElementSize>("getElementSize", _ => true).SetResult(new ElementSize(400, 300));
        _module.SetupVoid("capturePointer", _ => true).SetVoidResult();
        _module.SetupVoid("releasePointer", _ => true).SetVoidResult();
        _module.SetupVoid("copyText", _ => true).SetVoidResult();
        _module.Setup<string>("readText", _ => true).SetResult(string.Empty);
    }

    [Fact]
    public void Grid_IsDrawnByDefault_AndHiddenWhenTheSettingIsOff()
    {
        Assert.Single(Render<DiagramCanvas>().FindAll("rect.canvas-grid"));

        Assert.Empty(Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.ShowGrid, false)).FindAll("rect.canvas-grid"));
    }

    [Fact]
    public void Render_CreatesSvgCanvasWithViewBoxAndGrid()
    {
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));
        IElement svg = canvas.Find("svg");

        Assert.Equal("0 0 400 300", svg.GetAttribute("viewBox"));
        Assert.Equal(Ui.EditorCanvasLabel, svg.GetAttribute("aria-label"));
        Assert.NotNull(canvas.Find("pattern#diagram-grid"));
    }

    [Fact]
    public void WheelZoom_AndMiddleButtonDrag_UpdateViewportTransform()
    {
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));
        IElement svg = canvas.Find("svg");
        string original = canvas.Find("g").GetAttribute("transform")!;

        svg.TriggerEvent("onwheel", new WheelEventArgs { DeltaY = -100, OffsetX = 120, OffsetY = 80 });
        string zoomed = canvas.Find("g").GetAttribute("transform")!;
        svg.TriggerEvent("onpointerdown", new PointerEventArgs { Button = 1, PointerId = 7, OffsetX = 20, OffsetY = 30 });
        svg.TriggerEvent("onpointermove", new PointerEventArgs { Button = 1, PointerId = 7, OffsetX = 35, OffsetY = 22 });
        string panned = canvas.Find("g").GetAttribute("transform")!;
        svg.TriggerEvent("onpointerup", new PointerEventArgs { Button = 1, PointerId = 7, OffsetX = 35, OffsetY = 22 });

        Assert.NotEqual(original, zoomed);
        Assert.NotEqual(zoomed, panned);
        _module.VerifyInvoke("capturePointer");
        _module.VerifyInvoke("releasePointer");
    }

    [Fact]
    public void SpaceAndLeftButtonDrag_PansCanvas()
    {
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));
        IElement svg = canvas.Find("svg");
        string original = canvas.Find("g").GetAttribute("transform")!;

        svg.TriggerEvent("onkeydown", new KeyboardEventArgs { Code = "Space" });
        svg.TriggerEvent("onpointerdown", new PointerEventArgs { Button = 0, PointerId = 8, OffsetX = 10, OffsetY = 12 });
        svg.TriggerEvent("onpointermove", new PointerEventArgs { Button = 0, PointerId = 8, OffsetX = 14, OffsetY = 19 });
        svg.TriggerEvent("onpointerup", new PointerEventArgs { Button = 0, PointerId = 8, OffsetX = 14, OffsetY = 19 });
        svg.TriggerEvent("onkeyup", new KeyboardEventArgs { Code = "Space" });

        Assert.NotEqual(original, canvas.Find("g").GetAttribute("transform"));
    }

    [Fact]
    public void PlacementTool_ShowsSnappedPreviewInsertsOnClickAndCancelsWithEscape()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        editor.SetTool(EditorTool.AddSum);
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));
        IElement svg = canvas.Find("svg");

        svg.TriggerEvent("onpointermove", new PointerEventArgs { OffsetX = 204, OffsetY = 153 });
        IElement preview = canvas.Find("g.diagram-preview g.diagram-element");
        Assert.Equal("S1", preview.GetAttribute("data-element-name"));
        Assert.Empty(editor.Diagram.Elements);

        svg.TriggerEvent("onpointerdown", new PointerEventArgs { Button = 0, OffsetX = 204, OffsetY = 153 });
        Assert.Equal(new GridPoint(4, 3), Assert.IsType<SumElement>(Assert.Single(editor.Diagram.Elements)).Position);
        Assert.Equal(EditorTool.Select, editor.Tool);
        Assert.DoesNotContain("diagram-preview", canvas.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void PlacementTool_EscapeBeforePlacingCancelsIt()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        editor.SetTool(EditorTool.AddSum);
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));
        IElement svg = canvas.Find("svg");
        svg.TriggerEvent("onpointermove", new PointerEventArgs { OffsetX = 204, OffsetY = 153 });
        Assert.Contains("diagram-preview", canvas.Markup, StringComparison.Ordinal);

        svg.TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "Escape" });

        Assert.Equal(EditorTool.Select, editor.Tool);
        Assert.Empty(editor.Diagram.Elements);
        Assert.DoesNotContain("diagram-preview", canvas.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void DragAndDropPlacementTool_InsertsElementAtSnappedPosition()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        editor.SetTool(EditorTool.AddInput);
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));
        IElement svg = canvas.Find("svg");

        svg.TriggerEvent("ondragover", new DragEventArgs { OffsetX = 201, OffsetY = 152 });
        Assert.Contains("diagram-preview", canvas.Markup, StringComparison.Ordinal);
        svg.TriggerEvent("ondrop", new DragEventArgs { OffsetX = 201, OffsetY = 152 });

        InputElement input = Assert.IsType<InputElement>(Assert.Single(editor.Diagram.Elements));
        Assert.Equal("U", input.Name);
        Assert.Equal(new GridPoint(1, 2), input.Position);
    }

    [Fact]
    public void ElementPointerDown_SelectsAndShiftClickTogglesSelection()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        editor.Apply(diagram => diagram
            .AddElement(new InputElement("e1", "U", new GridPoint(0, 0)))
            .AddElement(new OutputElement("e2", "Y", new GridPoint(10, 10))), "Dodaj elementy");
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));

        canvas.Find("[data-element-id='e1']").TriggerEvent("onpointerdown", new PointerEventArgs { Button = 0 });
        canvas.Find("svg").TriggerEvent("onpointerup", new PointerEventArgs { Button = 0 });
        canvas.Find("[data-element-id='e2']").TriggerEvent("onpointerdown", new PointerEventArgs { Button = 0, ShiftKey = true });
        canvas.Find("svg").TriggerEvent("onpointerup", new PointerEventArgs { Button = 0 });

        Assert.Equal(2, editor.Selection.Count);
        Assert.Contains("selected", canvas.Find("[data-element-id='e1']").ClassList);
        canvas.Find("[data-element-id='e1']").TriggerEvent("onpointerdown", new PointerEventArgs { Button = 0, ShiftKey = true });
        canvas.Find("svg").TriggerEvent("onpointerup", new PointerEventArgs { Button = 0 });
        Assert.Equal(["e2"], editor.Selection);
        Assert.DoesNotContain("selected", canvas.Find("[data-element-id='e1']").ClassList);
    }

    [Fact]
    public void PlacementTool_ClickOnExistingElementStillInsertsAtPointer()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        editor.Apply(diagram => diagram.AddElement(new InputElement("e1", "U", default)), "Dodaj wejĹ›cie");
        editor.SetTool(EditorTool.AddOutput);
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));

        canvas.Find("[data-element-id='e1']").TriggerEvent("onpointerdown", new PointerEventArgs { Button = 0, OffsetX = 25, OffsetY = 25 });

        OutputElement output = Assert.IsType<OutputElement>(editor.Diagram.Elements[^1]);
        Assert.Equal("Y", output.Name);
        Assert.Equal(2, editor.Diagram.Elements.Length);
    }

    [Fact]
    public void DragOnBlankCanvas_SelectsElementsInsideMarquee()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        editor.Apply(diagram => diagram
            .AddElement(new InputElement("e1", "U", new GridPoint(0, 0)))
            .AddElement(new BlockElement("e2", "G1", new GridPoint(20, 20), null, Orientation.Right)), "Dodaj elementy");
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));
        IElement svg = canvas.Find("svg");

        svg.TriggerEvent("onpointerdown", new PointerEventArgs { Button = 0, PointerId = 4, OffsetX = 39, OffsetY = 13 });
        svg.TriggerEvent("onpointermove", new PointerEventArgs { Button = 0, PointerId = 4, OffsetX = 90, OffsetY = 80 });
        Assert.NotEmpty(canvas.FindAll("rect.selection-marquee"));
        svg.TriggerEvent("onpointerup", new PointerEventArgs { Button = 0, PointerId = 4, OffsetX = 90, OffsetY = 80 });

        Assert.Equal(["e1"], editor.Selection);
        Assert.Empty(canvas.FindAll("rect.selection-marquee"));
        _module.VerifyInvoke("capturePointer");
        _module.VerifyInvoke("releasePointer");
    }

    [Fact]
    public void Escape_CancelsActiveSelectionMarquee()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        editor.Apply(diagram => diagram.AddElement(new InputElement("e1", "U", default)), "Dodaj element");
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));
        IElement svg = canvas.Find("svg");

        svg.TriggerEvent("onpointerdown", new PointerEventArgs { Button = 0, PointerId = 4, OffsetX = 199, OffsetY = 149 });
        svg.TriggerEvent("onpointermove", new PointerEventArgs { Button = 0, PointerId = 4, OffsetX = 205, OffsetY = 155 });
        svg.TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "Escape" });
        svg.TriggerEvent("onpointerup", new PointerEventArgs { Button = 0, PointerId = 4, OffsetX = 205, OffsetY = 155 });

        Assert.Empty(editor.Selection);
        Assert.Empty(canvas.FindAll("rect.selection-marquee"));
    }

    [Fact]
    public void DragSelectedElements_SnapsMovementUpdatesWiresAndCreatesOneUndoEntry()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", new GridPoint(0, 0)))
            .AddElement(new BlockElement("e2", "G1", new GridPoint(6, 0), null, Orientation.Right))
            .Connect(PortRef.Out("e1"), PortRef.In("e2"));
        editor.Apply(_ => diagram, "Dodaj schemat");
        editor.SetSelection(["e1", "e2"]);
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));
        IElement svg = canvas.Find("svg");
        ViewportTransform transform = ViewportTransform.Fit(diagram, 400, 300, 12);
        (double X, double Y) start = transform.Transform(new GridPoint(9, 2));
        int[] originalRoute = WireRouter.Route(diagram, diagram.Wires[0]).SelectMany(point => new[] { point.X, point.Y }).ToArray();

        canvas.Find("[data-element-id='e2']").TriggerEvent("onpointerdown", new PointerEventArgs
        {
            Button = 0,
            PointerId = 12,
            OffsetX = start.X,
            OffsetY = start.Y,
        });
        svg.TriggerEvent("onpointermove", new PointerEventArgs
        {
            Button = 0,
            PointerId = 12,
            OffsetX = start.X + (transform.Scale * 2),
            OffsetY = start.Y + transform.Scale,
        });
        svg.TriggerEvent("onpointermove", new PointerEventArgs
        {
            Button = 0,
            PointerId = 12,
            OffsetX = start.X + (transform.Scale * 3),
            OffsetY = start.Y + transform.Scale,
        });
        int[] movedRoute = WireRouter.Route(editor.Diagram, editor.Diagram.Wires[0]).SelectMany(point => new[] { point.X, point.Y }).ToArray();
        svg.TriggerEvent("onpointerup", new PointerEventArgs { Button = 0, PointerId = 12 });

        Assert.Equal(new GridPoint(3, 1), editor.Diagram.Elements[0].Position);
        Assert.Equal(new GridPoint(9, 1), editor.Diagram.Elements[1].Position);
        Assert.NotEqual(originalRoute, movedRoute);
        Assert.True(editor.Undo());
        Assert.Equal(diagram.Elements.Select(element => element.Position), editor.Diagram.Elements.Select(element => element.Position));
        Assert.True(editor.Redo());
        Assert.Equal(new GridPoint(3, 1), editor.Diagram.Elements[0].Position);
        _module.VerifyInvoke("capturePointer");
        _module.VerifyInvoke("releasePointer");
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public void DraggingNearAnotherElementsRow_PullsIntoLineAndShowsAGuide_UnlessAltIsHeld(bool alt, int expectedY)
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        Diagram diagram = Diagram.Empty
            .AddElement(new BlockElement("e1", "G1", new GridPoint(0, 0), null, Orientation.Right))
            .AddElement(new BlockElement("e2", "G2", new GridPoint(20, 3), null, Orientation.Right));
        editor.Apply(_ => diagram, "Dodaj schemat");
        editor.SetSelection(["e2"]);
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));
        IElement svg = canvas.Find("svg");
        ViewportTransform transform = ViewportTransform.Fit(diagram, 400, 300, 12);
        (double X, double Y) start = transform.Transform(new GridPoint(23, 5));

        canvas.Find("[data-element-id='e2']").TriggerEvent("onpointerdown", new PointerEventArgs { Button = 0, PointerId = 14, OffsetX = start.X, OffsetY = start.Y });
        // Two units up: the centres are one unit apart, so the element is pulled to the row of G1.
        svg.TriggerEvent("onpointermove", new PointerEventArgs { Button = 0, PointerId = 14, AltKey = alt, OffsetX = start.X, OffsetY = start.Y - (transform.Scale * 2) });

        Assert.Equal(new GridPoint(20, expectedY), editor.Diagram.Elements[1].Position);
        Assert.Equal(alt ? 0 : 1, canvas.FindAll("line.alignment-guide").Count);
        svg.TriggerEvent("onpointerup", new PointerEventArgs { Button = 0, PointerId = 14 });
        Assert.Empty(canvas.FindAll("line.alignment-guide"));
    }

    [Theory]
    [InlineData("Delete")]
    [InlineData("Backspace")]
    public void DeleteKeys_RemoveSelectedElementAndItsWires(string key)
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        editor.Apply(diagram => diagram
            .AddElement(new InputElement("e1", "U", default))
            .AddElement(new BlockElement("e2", "G1", default, null, Orientation.Right))
            .AddElement(new OutputElement("e3", "Y", default))
            .Connect(PortRef.Out("e1"), PortRef.In("e2"))
            .Connect(PortRef.Out("e2"), PortRef.In("e3")), "Dodaj schemat");
        editor.SelectElement("e2");
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));

        canvas.Find("svg").TriggerEvent("onkeydown", new KeyboardEventArgs { Key = key });

        Assert.Equal(["e1", "e3"], editor.Diagram.Elements.Select(element => element.Id));
        Assert.Empty(editor.Diagram.Wires);
        Assert.Empty(editor.Selection);
    }

    [Fact]
    public void DragFromOutputPort_ShowsCompatibleTargetsAndConnectsAtDrop()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", new GridPoint(0, 0)))
            .AddElement(new SumElement("e2", "S1", new GridPoint(6, 0), [new(Sign.Plus, Side.Left)], Orientation.Right));
        editor.Apply(_ => diagram, "Dodaj schemat");
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));
        IElement svg = canvas.Find("svg");
        GridPoint sourcePosition = new ElementGeometry(diagram.Elements[0]).PortPosition(PortRef.Out("e1"));
        GridPoint targetPosition = new ElementGeometry(diagram.Elements[1]).PortPosition(PortRef.In("e2"));
        ViewportTransform transform = ViewportTransform.Fit(diagram, 400, 300, 12);
        (double X, double Y) target = transform.Transform(targetPosition);

        canvas.Find("circle[data-port-ref='e1.out0']").TriggerEvent("onpointerdown", new PointerEventArgs
        {
            Button = 0,
            PointerId = 18,
            OffsetX = sourcePosition.X,
            OffsetY = sourcePosition.Y,
        });
        Assert.Contains("port-target-valid", canvas.Find("circle[data-port-ref='e2.in0']").ClassList);
        svg.TriggerEvent("onpointermove", new PointerEventArgs { Button = 0, PointerId = 18, OffsetX = target.X, OffsetY = target.Y });
        Assert.NotEmpty(canvas.FindAll("path.connection-preview"));
        svg.TriggerEvent("onpointerup", new PointerEventArgs { Button = 0, PointerId = 18, OffsetX = target.X, OffsetY = target.Y });

        Wire wire = Assert.Single(editor.Diagram.Wires);
        Assert.Equal(PortRef.Out("e1"), wire.From);
        Assert.Equal(PortRef.In("e2"), wire.To);
        _module.VerifyInvoke("capturePointer");
        _module.VerifyInvoke("releasePointer");
    }


    [Fact]
    public void ClickOnDotThenClickOnAnotherDot_ConnectsThem()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", new GridPoint(0, 0)))
            .AddElement(new SumElement("e2", "S1", new GridPoint(6, 0), [new(Sign.Plus, Side.Left)], Orientation.Right));
        editor.Apply(_ => diagram, "Dodaj schemat");
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));
        IElement svg = canvas.Find("svg");
        ViewportTransform transform = ViewportTransform.Fit(diagram, 400, 300, 12);
        (double X, double Y) source = transform.Transform(new ElementGeometry(diagram.Elements[0]).PortPosition(PortRef.Out("e1")));

        canvas.Find("circle[data-port-ref='e1.out0']").TriggerEvent("onpointerdown", new PointerEventArgs { Button = 0, PointerId = 31, OffsetX = source.X, OffsetY = source.Y });
        svg.TriggerEvent("onpointerup", new PointerEventArgs { Button = 0, PointerId = 31, OffsetX = source.X, OffsetY = source.Y });

        Assert.Equal(PortRef.Out("e1"), editor.ConnectionStart);
        Assert.Empty(editor.Diagram.Wires);

        canvas.Find("circle[data-port-ref='e2.in0']").TriggerEvent("onpointerdown", new PointerEventArgs { Button = 0, PointerId = 32 });

        Wire wire = Assert.Single(editor.Diagram.Wires);
        Assert.Equal((PortRef.Out("e1"), PortRef.In("e2")), (wire.From, wire.To));
        Assert.Null(editor.ConnectionStart);
    }

    [Fact]
    public void ClickOnDot_ThenClickOnEmptyCanvas_CancelsTheWaitingConnection()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        Diagram diagram = Diagram.Empty.AddElement(new InputElement("e1", "U", default));
        editor.Apply(_ => diagram, "Dodaj wejście");
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));
        IElement svg = canvas.Find("svg");
        ViewportTransform transform = ViewportTransform.Fit(diagram, 400, 300, 12);
        (double X, double Y) source = transform.Transform(new ElementGeometry(diagram.Elements[0]).PortPosition(PortRef.Out("e1")));
        canvas.Find("circle[data-port-ref='e1.out0']").TriggerEvent("onpointerdown", new PointerEventArgs { Button = 0, PointerId = 33, OffsetX = source.X, OffsetY = source.Y });
        svg.TriggerEvent("onpointerup", new PointerEventArgs { Button = 0, PointerId = 33, OffsetX = source.X, OffsetY = source.Y });
        Assert.NotNull(editor.ConnectionStart);

        svg.TriggerEvent("onpointerdown", new PointerEventArgs { Button = 0, PointerId = 34, OffsetX = 5, OffsetY = 5 });

        Assert.Null(editor.ConnectionStart);
        Assert.Empty(editor.Diagram.Wires);
    }
    [Fact]
    public void DragFromOutputToBlank_ShowsQuickMenuAndInsertsConnectedSum()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        Diagram diagram = Diagram.Empty.AddElement(new InputElement("e1", "U", default));
        editor.Apply(_ => diagram, "Dodaj wejście");
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));
        IElement svg = canvas.Find("svg");
        ViewportTransform transform = ViewportTransform.Fit(diagram, 400, 300, 12);
        (double X, double Y) drop = transform.Transform(new GridPoint(15, 5));

        canvas.Find("circle[data-port-ref='e1.out0']").TriggerEvent("onpointerdown", new PointerEventArgs { Button = 0, PointerId = 24 });
        svg.TriggerEvent("onpointermove", new PointerEventArgs { Button = 0, PointerId = 24, OffsetX = drop.X, OffsetY = drop.Y });
        svg.TriggerEvent("onpointerup", new PointerEventArgs { Button = 0, PointerId = 24, OffsetX = drop.X, OffsetY = drop.Y });

        Assert.Equal(Ui.EditorQuickMenuLabel, canvas.Find(".quick-connect-menu").GetAttribute("aria-label"));
        canvas.Find(".quick-connect-menu-item[aria-label='Sumator']").TriggerEvent("onclick", new EventArgs());

        SumElement sum = Assert.IsType<SumElement>(editor.Diagram.Elements[^1]);
        Assert.Equal(new GridPoint(15, 5), sum.Position);
        Wire wire = Assert.Single(editor.Diagram.Wires);
        Assert.Equal(PortRef.Out("e1"), wire.From);
        Assert.Equal(PortRef.In(sum.Id), wire.To);
        Assert.Empty(canvas.FindAll(".quick-connect-menu"));
    }

    [Fact]
    public void DragFromWireToBlank_ShowsQuickMenuAndSplitsWireForNewSum()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", default))
            .AddElement(new OutputElement("e2", "Y", new GridPoint(8, 0)))
            .Connect(PortRef.Out("e1"), PortRef.In("e2"));
        editor.Apply(_ => diagram, "Dodaj tor");
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));
        IElement svg = canvas.Find("svg");
        ViewportTransform transform = ViewportTransform.Fit(diagram, 400, 300, 12);
        (double X, double Y) wirePoint = transform.Transform(new GridPoint(4, 0));
        (double X, double Y) drop = transform.Transform(new GridPoint(10, 5));

        canvas.Find("path.diagram-wire-hit[data-wire-id='w1']").TriggerEvent("onpointerdown", new PointerEventArgs
        {
            Button = 0,
            PointerId = 25,
            OffsetX = wirePoint.X,
            OffsetY = wirePoint.Y,
        });
        svg.TriggerEvent("onpointermove", new PointerEventArgs { Button = 0, PointerId = 25, OffsetX = drop.X, OffsetY = drop.Y });
        svg.TriggerEvent("onpointerup", new PointerEventArgs { Button = 0, PointerId = 25, OffsetX = drop.X, OffsetY = drop.Y });

        Assert.Single(canvas.FindAll(".quick-connect-menu"));
        canvas.Find(".quick-connect-menu-item[aria-label='Sumator']").TriggerEvent("onclick", new EventArgs());

        Assert.Equal(3, editor.Diagram.Wires.Length);
        Assert.Equal(new GridPoint(4, 1), Assert.Single(editor.Diagram.Elements.OfType<BranchElement>()).Position);
        Assert.Equal(new GridPoint(10, 5), Assert.Single(editor.Diagram.Elements.OfType<SumElement>()).Position);
    }

    [Fact]
    public void QuickFeedback_FromExample01WireAndSum_UsesThreeInteractions()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("u", "U", new GridPoint(0, 0)))
            .AddElement(new SumElement("sum", "S1", new GridPoint(2, 0), [new(Sign.Plus, Side.Left)], Orientation.Right))
            .AddElement(new BlockElement("g", "G1", new GridPoint(5, 0), "G1", Orientation.Right))
            .AddElement(new BranchElement("p", "P1", new GridPoint(8, 0)))
            .AddElement(new OutputElement("y", "Y", new GridPoint(11, 0)))
            .Connect(PortRef.Out("u"), PortRef.In("sum", 0))
            .Connect(PortRef.Out("sum"), PortRef.In("g"))
            .Connect(PortRef.Out("g"), PortRef.In("p"))
            .Connect(PortRef.Out("p"), PortRef.In("y"));
        editor.Apply(_ => diagram, "Otwórz przykład 01");
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));
        IElement svg = canvas.Find("svg");
        ViewportTransform transform = ViewportTransform.Fit(diagram, 400, 300, 12);
        (double X, double Y) wirePoint = transform.Transform(new GridPoint(10, 0));
        IElement wireHit = canvas.Find("path.diagram-wire-hit[data-wire-id='w4']");
        wireHit.TriggerEvent("onpointerdown", new PointerEventArgs { Button = 0, PointerId = 35, OffsetX = wirePoint.X, OffsetY = wirePoint.Y });
        svg.TriggerEvent("onpointerup", new PointerEventArgs { Button = 0, PointerId = 35, OffsetX = wirePoint.X, OffsetY = wirePoint.Y });
        canvas.Find("g.diagram-element[data-element-id='sum']").TriggerEvent("onpointerdown", new PointerEventArgs { Button = 0, ShiftKey = true });
        svg.TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "h" });

        Assert.Single(editor.Diagram.Elements.OfType<BlockElement>(), block => block.Name == "H1" && block.Orientation == Orientation.Left);
        Assert.Equal(Sign.Minus, Assert.Single(editor.Diagram.Elements.OfType<SumElement>()).Inputs[^1].Sign);
    }

    [Fact]
    public void CtrlD_DuplicatesSelectionAndSelectsTheCopy()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        editor.Apply(diagram => diagram.AddElement(new BlockElement("g", "G1", new GridPoint(2, 3), "1/(s+1)", Orientation.Right)), "Dodaj blok");
        editor.SetSelection(["g"]);
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));

        canvas.Find("svg").TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "d", CtrlKey = true });

        BlockElement pasted = Assert.Single(editor.Diagram.Elements.OfType<BlockElement>(), block => block.Name == "G2");
        Assert.Equal(new GridPoint(4, 5), pasted.Position);
        Assert.Equal("1/(s+1)", pasted.Value);
        Assert.Equal([pasted.Id], editor.Selection);
    }

    [Fact]
    public void CtrlC_CopiesSelectedFragmentAsBlokScript()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        editor.Apply(diagram => diagram.AddElement(new BlockElement("g", "G1", new GridPoint(2, 3), "1/(s+1)", Orientation.Right)), "Dodaj blok");
        editor.SetSelection(["g"]);
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));

        canvas.Find("svg").TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "c", CtrlKey = true });

        string script = Assert.IsType<string>(_module.VerifyInvoke("copyText").Arguments[0]);
        Assert.Contains("bloki: G1", script, StringComparison.Ordinal);
        Assert.Contains("G1 = 1/(s+1)", script, StringComparison.Ordinal);
    }

    [Fact]
    public void CtrlV_PastesTheLastCopiedFragmentWhenClipboardReadIsUnavailable()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        editor.Apply(diagram => diagram.AddElement(new BlockElement("g", "G1", new GridPoint(2, 3), "1/(s+1)", Orientation.Right)), "Dodaj blok");
        editor.SetSelection(["g"]);
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));
        IElement svg = canvas.Find("svg");
        svg.TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "c", CtrlKey = true });
        svg.TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "v", CtrlKey = true });

        BlockElement pasted = Assert.Single(editor.Diagram.Elements.OfType<BlockElement>(), block => block.Name == "G2");
        Assert.Equal(new GridPoint(4, 5), pasted.Position);
        Assert.Equal("1/(s+1)", pasted.Value);
    }

    [Fact]
    public void ArrowKeys_MoveTheWholeSelectionByOneOrFiveGridCellsAndUndoSeparately()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("u", "U", new GridPoint(0, 0)))
            .AddElement(new BlockElement("g", "G1", new GridPoint(4, 0), null, Orientation.Right));
        editor.Apply(_ => diagram, "Otwórz schemat");
        editor.SetSelection(["u", "g"]);
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));
        IElement svg = canvas.Find("svg");

        svg.TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "ArrowRight" });
        svg.TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "ArrowDown", ShiftKey = true });

        Assert.Equal([new GridPoint(1, 5), new GridPoint(5, 5)], editor.Diagram.Elements.Select(element => element.Position));
        Assert.True(editor.Undo());
        Assert.Equal([new GridPoint(1, 0), new GridPoint(5, 0)], editor.Diagram.Elements.Select(element => element.Position));
        Assert.True(editor.Undo());
        Assert.Equal(diagram.Elements.Select(element => element.Position), editor.Diagram.Elements.Select(element => element.Position));
    }

    [Fact]
    public void TabAndShiftTab_SelectElementsInReadingOrderAndWrap()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        Diagram diagram = Diagram.Empty
            .AddElement(new OutputElement("y", "Y", new GridPoint(0, 2)))
            .AddElement(new BlockElement("g", "G1", new GridPoint(2, 0), null, Orientation.Right))
            .AddElement(new InputElement("u", "U", new GridPoint(0, 0)));
        editor.Apply(_ => diagram, "Otwórz schemat");
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));
        IElement svg = canvas.Find("svg");

        svg.TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "Tab" });
        Assert.Equal("u", Assert.Single(editor.Selection));
        svg.TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "Tab" });
        Assert.Equal("g", Assert.Single(editor.Selection));
        svg.TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "Tab", ShiftKey = true });
        Assert.Equal("u", Assert.Single(editor.Selection));
        svg.TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "Tab", ShiftKey = true });
        Assert.Equal("y", Assert.Single(editor.Selection));
    }

    [Fact]
    public void ZoomShortcutsAndCanvasControls_AdjustAndFitTheViewport()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("u", "U", new GridPoint(-20, -8)))
            .AddElement(new BlockElement("g", "G1", new GridPoint(28, 12), null, Orientation.Right))
            .AddElement(new OutputElement("y", "Y", new GridPoint(50, 20)));
        editor.Apply(_ => diagram, "Otwórz duży schemat");
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));
        IElement svg = canvas.Find("svg");
        string fitted = canvas.Find("g.diagram-wires").ParentElement!.GetAttribute("transform")!;

        svg.TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "+", CtrlKey = true });
        string zoomed = canvas.Find("g.diagram-wires").ParentElement!.GetAttribute("transform")!;
        Assert.NotEqual(fitted, zoomed);
        svg.TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "-", CtrlKey = true });
        Assert.Equal(fitted, canvas.Find("g.diagram-wires").ParentElement!.GetAttribute("transform"));
        svg.TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "=", Code = "Equal", CtrlKey = true });
        Assert.Equal(zoomed, canvas.Find("g.diagram-wires").ParentElement!.GetAttribute("transform"));
        svg.TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "-", Code = "Minus", CtrlKey = true });
        Assert.Equal(fitted, canvas.Find("g.diagram-wires").ParentElement!.GetAttribute("transform"));

        svg.TriggerEvent("onwheel", new WheelEventArgs { DeltaY = 250, OffsetX = 180, OffsetY = 120 });
        Assert.NotEqual(fitted, canvas.Find("g.diagram-wires").ParentElement!.GetAttribute("transform"));
        svg.TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "0", CtrlKey = true });
        Assert.Equal(fitted, canvas.Find("g.diagram-wires").ParentElement!.GetAttribute("transform"));
        ViewportTransform fitTransform = ViewportTransform.Fit(diagram, 400, 300, 12);
        GridRectangle bounds = DiagramBounds.GetBounds(diagram);
        (double X, double Y) fitTopLeft = fitTransform.Transform(new GridPoint(bounds.X, bounds.Y));
        (double X, double Y) fitBottomRight = fitTransform.Transform(new GridPoint(bounds.Right, bounds.Bottom));
        Assert.True(fitTopLeft.X >= 12 && fitTopLeft.Y >= 12 && fitBottomRight.X <= 388 && fitBottomRight.Y <= 288);

        canvas.Find($"g.canvas-view-control[aria-label='{Ui.EditorCanvasZoomIn}']").TriggerEvent("onclick", new EventArgs());
        Assert.NotEqual(fitted, canvas.Find("g.diagram-wires").ParentElement!.GetAttribute("transform"));
        canvas.Find($"g.canvas-view-control[aria-label='{Ui.EditorCanvasFit}']").TriggerEvent("onclick", new EventArgs());
        Assert.Equal(fitted, canvas.Find("g.diagram-wires").ParentElement!.GetAttribute("transform"));
    }

    [Fact]
    public void PlacementTool_ClickOnWireStillInsertsElementAtPointer()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", default))
            .AddElement(new OutputElement("e2", "Y", new GridPoint(8, 0)))
            .Connect(PortRef.Out("e1"), PortRef.In("e2"));
        editor.Apply(_ => diagram, "Dodaj tor");
        editor.SetTool(EditorTool.AddBlock);
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));
        ViewportTransform transform = ViewportTransform.Fit(diagram, 400, 300, 12);
        (double X, double Y) point = transform.Transform(new GridPoint(4, 1));

        canvas.Find("path.diagram-wire-hit[data-wire-id='w1']").TriggerEvent("onpointerdown", new PointerEventArgs
        {
            Button = 0,
            OffsetX = point.X,
            OffsetY = point.Y,
        });

        Assert.Equal(new GridPoint(4, 1), Assert.IsType<BlockElement>(editor.Diagram.Elements[^1]).Position);
        Assert.Empty(canvas.FindAll(".quick-connect-menu"));
    }

    [Fact]
    public void DoubleClickBlock_ShowsLiveFormulaAndEnterCommitsEdit()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        editor.Apply(diagram => diagram.AddElement(new BlockElement("e1", "G1", default, null, Orientation.Right)), "Dodaj blok");
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));

        canvas.Find("[data-element-id='e1']").TriggerEvent("ondblclick", new MouseEventArgs());
        IElement input = canvas.Find("input.block-edit-input");
        input.TriggerEvent("oninput", new ChangeEventArgs { Value = "G1 = 10/(s+1)" });

        Assert.Contains("aria-label=\"Podgląd wzoru\"", canvas.Markup, StringComparison.Ordinal);
        input.TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "Enter" });

        BlockElement edited = Assert.IsType<BlockElement>(Assert.Single(editor.Diagram.Elements));
        Assert.Equal("G1", edited.Name);
        Assert.Equal("10/(s+1)", edited.Value);
        Assert.Empty(canvas.FindAll("input.block-edit-input"));
        Assert.True(editor.Undo());
        Assert.Null(Assert.IsType<BlockElement>(Assert.Single(editor.Diagram.Elements)).Value);
    }

    [Fact]
    public void BlockEdit_InvalidValueShowsPositionAndEscapeCancels()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        editor.Apply(diagram => diagram.AddElement(new BlockElement("e1", "G1", default, null, Orientation.Right)), "Dodaj blok");
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));

        canvas.Find("[data-element-id='e1']").TriggerEvent("ondblclick", new MouseEventArgs());
        IElement input = canvas.Find("input.block-edit-input");
        input.TriggerEvent("oninput", new ChangeEventArgs { Value = "G2 = 1/(s+" });

        Assert.NotEmpty(canvas.FindAll(".block-edit-error mark"));
        input.TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "Escape" });

        Assert.Empty(canvas.FindAll("input.block-edit-input"));
        Assert.Null(Assert.IsType<BlockElement>(Assert.Single(editor.Diagram.Elements)).Value);
        Assert.Equal("G1", editor.Diagram.Elements[0].Name);
    }

    [Fact]
    public void ClickSumSign_OnCanvasTogglesThatInput()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        editor.Apply(diagram => diagram.AddElement(new SumElement("e1", "S1", default,
            [new(Sign.Plus, Side.Left), new(Sign.Minus, Side.Bottom)], Orientation.Right)), "Dodaj sumator");
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));

        canvas.FindAll(".sum-sign-hit")[1].Click();

        SumElement sum = Assert.IsType<SumElement>(Assert.Single(editor.Diagram.Elements));
        Assert.Equal(Sign.Plus, sum.Inputs[1].Sign);
        Assert.True(editor.Undo());
        Assert.Equal(Sign.Minus, Assert.IsType<SumElement>(editor.Diagram.Elements[0]).Inputs[1].Sign);
    }

    [Fact]
    public void CtrlI_FlipsSelectedBlockAndUndoRestoresOrientation()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        editor.Apply(diagram => diagram.AddElement(new BlockElement("e1", "G1", default, null, Orientation.Right)), "Dodaj blok");
        editor.SelectElement("e1");
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));

        canvas.Find("svg").TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "i", CtrlKey = true });

        Assert.Equal(Orientation.Left, Assert.IsType<BlockElement>(Assert.Single(editor.Diagram.Elements)).Orientation);
        Assert.True(editor.Undo());
        Assert.Equal(Orientation.Right, Assert.IsType<BlockElement>(Assert.Single(editor.Diagram.Elements)).Orientation);
    }

    [Fact]
    public void QuickChainShortcuts_U_S_G_G_Y_CreateConnectedFiveElementDiagram()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));
        IElement svg = canvas.Find("svg");
        ViewportTransform transform = ViewportTransform.Fit(Diagram.Empty, 400, 300, 12);
        GridPoint expectedInputPosition = transform.ToGridPoint(100, 120);
        (double X, double Y) pointer = transform.Transform(expectedInputPosition);
        svg.TriggerEvent("onpointermove", new PointerEventArgs { OffsetX = pointer.X, OffsetY = pointer.Y });

        foreach (string key in new[] { "u", "s", "g", "g", "y" })
        {
            svg.TriggerEvent("onkeydown", new KeyboardEventArgs { Key = key });
        }

        Assert.Equal([typeof(InputElement), typeof(SumElement), typeof(BlockElement), typeof(BlockElement), typeof(OutputElement)],
            editor.Diagram.Elements.Select(element => element.GetType()));
        Assert.Equal(4, editor.Diagram.Wires.Length);
        Assert.Equal(expectedInputPosition, editor.Diagram.Elements[0].Position);
        Assert.Equal(editor.Diagram.Elements[^1].Id, Assert.Single(editor.Selection));
    }

    [Fact]
    public void Render_ExampleSevenElements_MatchesRequiredCanvasSymbols()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", new GridPoint(0, 0)))
            .AddElement(new SumElement("e2", "S1", new GridPoint(4, 0), [new(Sign.Plus, Side.Left), new(Sign.Minus, Side.Bottom)], Orientation.Right))
            .AddElement(new BlockElement("e3", "G1", new GridPoint(8, 0), "10/(s+1)", Orientation.Right))
            .AddElement(new SumElement("e4", "S2", new GridPoint(16, 0), [new(Sign.Plus, Side.Left), new(Sign.Plus, Side.Bottom)], Orientation.Right))
            .AddElement(new BlockElement("e5", "G2", new GridPoint(20, 0), "1/s", Orientation.Right))
            .AddElement(new BranchElement("e6", "P1", new GridPoint(28, 1)))
            .AddElement(new BlockElement("e7", "H1", new GridPoint(20, 6), "0,5", Orientation.Left))
            .AddElement(new OutputElement("e8", "Y", new GridPoint(32, 0)))
            .AddElement(new InputElement("e9", "Z", new GridPoint(16, 6)));
        diagram = diagram.Connect(PortRef.Out("e1"), PortRef.In("e2", 0));
        diagram = diagram.Connect(PortRef.Out("e2"), PortRef.In("e3"));
        diagram = diagram.Connect(PortRef.Out("e3"), PortRef.In("e4", 0));
        diagram = diagram.Connect(PortRef.Out("e9"), PortRef.In("e4", 1));
        diagram = diagram.Connect(PortRef.Out("e4"), PortRef.In("e5"));
        diagram = diagram.Connect(PortRef.Out("e5"), PortRef.In("e6"));
        diagram = diagram.Connect(PortRef.Out("e6"), PortRef.In("e8"));
        diagram = diagram.Connect(PortRef.Out("e6"), PortRef.In("e7"));
        diagram = diagram.Connect(PortRef.Out("e7"), PortRef.In("e2", 1));
        Services.GetRequiredService<EditorState>().Apply(_ => diagram, "Przykład 07");

        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>(parameters => parameters.Add(canvas => canvas.DefaultScale, double.PositiveInfinity));

        Assert.Equal(9, canvas.FindAll("g.diagram-element").Count);
        Assert.Equal(3, canvas.FindAll("rect.block-shape").Count);
        Assert.Equal(2, canvas.FindAll("circle.sum-shape").Count);
        Assert.Single(canvas.FindAll("circle.branch-dot"));
        Assert.Equal(9, canvas.FindAll("path.diagram-wire").Count);
        Assert.True(
            canvas.Markup.IndexOf("class=\"diagram-wires\"", StringComparison.Ordinal)
                < canvas.Markup.IndexOf("data-element-id=\"e1\"", StringComparison.Ordinal));
        Assert.Equal(["G1", "G2", "H1"], canvas.FindAll("text.element-name").Select(label => label.TextContent));
        Assert.Equal(3, canvas.FindAll("foreignObject math").Count);
        Assert.Contains("10", canvas.Find("foreignObject math").TextContent, StringComparison.Ordinal);
    }
}
