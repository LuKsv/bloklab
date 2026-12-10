using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Web.Components.Canvas;
using BlokLab.Web.Services;
using BlokLab.Web.State;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Components;

public sealed class ElementContextMenuTests : BunitContext
{
    private readonly EditorState _editor;

    public ElementContextMenuTests()
    {
        Services.AddScoped<BrowserApi>();
        Services.AddSingleton(Ui.EditorTexts);
        Services.AddScoped<EditorState>();
        Services.AddScoped<SolutionState>();
        Services.AddScoped<StepPlayback>();
        Services.AddScoped<LearningMode>();
        Services.AddScoped<NotificationCenter>();
        var module = JSInterop.SetupModule("./js/interop.js");
        module.Setup<ElementSize>("getElementSize", _ => true).SetResult(new ElementSize(800, 600));
        module.SetupVoid("capturePointer", _ => true).SetVoidResult();
        module.SetupVoid("releasePointer", _ => true).SetVoidResult();
        _editor = Services.GetRequiredService<EditorState>();
        _editor.Load(AutoLayout.Arrange(BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> -S1\nG1 = 2\n")), "test");
    }

    private Element Named(string name) => _editor.Diagram.Elements.Single(element => element.Name == name);

    private static string[] Commands(IRenderedComponent<DiagramCanvas> canvas) =>
        [.. canvas.FindAll(".context-menu-item").Select(item => item.GetAttribute("data-command")!)];

    [Fact]
    public void RightClickOnBlock_SelectsItAndOffersBlockCommands()
    {
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>();

        canvas.Find("g.diagram-element[data-element-name=G1]").ContextMenu();

        Assert.Equal([Named("G1").Id], _editor.Selection);
        Assert.Equal(Ui.EditorContextMenuLabel, canvas.Find("g.context-menu").GetAttribute("aria-label"));
        Assert.Equal(["delete", "flip", "size-Small", "size-Large", "duplicate", "edit"], Commands(canvas));
        Assert.Equal(
            [Ui.EditorContextDelete, Ui.EditorContextFlip, Ui.EditorContextSizeSmall, Ui.EditorContextSizeLarge, Ui.EditorContextDuplicate, Ui.EditorContextEdit],
            canvas.FindAll(".context-menu-item text").Select(text => text.TextContent));
    }

    [Fact]
    public void SizeCommand_ResizesTheBlock_AndCanBeUndone()
    {
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>();
        canvas.Find("g.diagram-element[data-element-name=G1]").ContextMenu();

        canvas.Find(".context-menu-item[data-command=size-Small]").Click();

        Assert.Equal(BlockSize.Small, ((BlockElement)Named("G1")).Size);
        Assert.Empty(canvas.FindAll("g.context-menu"));
        Assert.True(_editor.Undo());
        Assert.Equal(BlockSize.Normal, ((BlockElement)Named("G1")).Size);
    }

    [Fact]
    public void Flip_TurnsTheBlockAndClosesTheMenu()
    {
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>();
        canvas.Find("g.diagram-element[data-element-name=G1]").ContextMenu();

        canvas.Find(".context-menu-item[data-command=flip]").Click();

        Assert.Equal(Orientation.Left, Assert.IsType<BlockElement>(Named("G1")).Orientation);
        Assert.Empty(canvas.FindAll("g.context-menu"));
    }

    [Fact]
    public void SumMenu_AddsAnInput()
    {
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>();
        canvas.Find("g.diagram-element[data-element-name=S1]").ContextMenu();

        Assert.Equal(["delete", "flip", "duplicate", "add-sum-input"], Commands(canvas));
        canvas.Find(".context-menu-item[data-command=add-sum-input]").Click();

        Assert.Equal(3, Assert.IsType<SumElement>(Named("S1")).Inputs.Length);
    }

    [Fact]
    public void DuplicateAndEdit_UseTheEditorActions()
    {
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>();
        int count = _editor.Diagram.Elements.Length;

        canvas.Find("g.diagram-element[data-element-name=G1]").ContextMenu();
        canvas.Find(".context-menu-item[data-command=duplicate]").Click();
        Assert.Equal(count + 1, _editor.Diagram.Elements.Length);

        canvas.Find("g.diagram-element[data-element-name=G1]").ContextMenu();
        canvas.Find(".context-menu-item[data-command=edit]").Click();
        Assert.NotNull(canvas.Find(".block-edit-input"));
    }

    [Fact]
    public void MenuKey_OpensForSelection_EscapeCloses_EnterRunsCommand()
    {
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>();
        canvas.InvokeAsync(() => _editor.SelectElement(Named("G1").Id));

        canvas.Find("svg").KeyDown("ContextMenu");
        Assert.Single(canvas.FindAll("g.context-menu"));

        canvas.Find(".context-menu-item[data-command=delete]").KeyDown("Escape");
        Assert.Empty(canvas.FindAll("g.context-menu"));

        canvas.Find("svg").KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "F10", ShiftKey = true });
        canvas.Find(".context-menu-item[data-command=delete]").KeyDown("Enter");

        Assert.DoesNotContain(_editor.Diagram.Elements, element => element.Name == "G1");
        Assert.Empty(canvas.FindAll("g.context-menu"));
    }

    [Fact]
    public void PointerDownOnCanvas_ClosesTheMenu()
    {
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>();
        canvas.Find("g.diagram-element[data-element-name=G1]").ContextMenu();

        canvas.Find("svg").PointerDown(new Microsoft.AspNetCore.Components.Web.PointerEventArgs { Button = 0, OffsetX = 5, OffsetY = 5 });

        Assert.Empty(canvas.FindAll("g.context-menu"));
    }

    [Fact]
    public void ClickOnWire_SelectsIt_DeleteRemovesIt()
    {
        IRenderedComponent<DiagramCanvas> canvas = Render<DiagramCanvas>();
        string gId = Named("G1").Id;
        Wire wire = _editor.Diagram.Wires.Single(candidate => candidate.From.ElementId == gId);

        canvas.Find($"path.diagram-wire-hit[data-wire-id='{wire.Id}']").PointerDown(new Microsoft.AspNetCore.Components.Web.PointerEventArgs { Button = 0, PointerId = 3, OffsetX = 10, OffsetY = 10 });
        canvas.Find("svg").PointerUp(new Microsoft.AspNetCore.Components.Web.PointerEventArgs { Button = 0, PointerId = 3, OffsetX = 10, OffsetY = 10 });

        Assert.Equal(wire.Id, _editor.SelectedWireId);
        Assert.Contains("selected", canvas.Find($"path.diagram-wire[data-wire-id='{wire.Id}']").ClassList);

        canvas.Find("svg").KeyDown("Delete");

        Assert.DoesNotContain(_editor.Diagram.Wires, candidate => candidate.Id == wire.Id);
        Assert.Empty(canvas.FindAll($"path.diagram-wire[data-wire-id='{wire.Id}']"));
    }
}
