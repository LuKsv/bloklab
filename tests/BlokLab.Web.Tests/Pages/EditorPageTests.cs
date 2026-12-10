using BlokLab.Editing;
using BlokLab.Web.Pages;
using BlokLab.Engine.Diagrams;
using BlokLab.Web.Services;
using BlokLab.Web.State;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Pages;

public sealed class EditorPageTests : BunitContext
{
    private readonly Bunit.BunitJSModuleInterop _module;

    public EditorPageTests()
    {
        Services.AddScoped<BrowserApi>();
        Services.AddSingleton(Ui.EditorTexts);
        Services.AddScoped<EditorState>();
        Services.AddScoped<SolutionState>();
        Services.AddScoped<StepPlayback>();
        Services.AddScoped<LearningMode>();
        Services.AddScoped<NotificationCenter>();
        Services.AddScoped<Shortcuts>();
        _module = JSInterop.SetupModule("./js/interop.js");
        _module.Setup<string?>("getStorageItem", _ => true).SetResult(null);
        _module.Setup<ElementSize>("getElementSize", _ => true).SetResult(new ElementSize(800, 600));
        _module.SetupVoid("setStorageItem", _ => true).SetVoidResult();
        _module.SetupVoid("registerShortcuts", _ => true).SetVoidResult();
        _module.SetupVoid("unregisterShortcuts", _ => true).SetVoidResult();
    }

    [Fact]
    public void Render_ContainsEditorSectionsAndStatusBar()
    {
        IRenderedComponent<EditorPage> page = Render<EditorPage>();

        Assert.Equal(Ui.EditorPaletteLabel, page.Find(".editor-palette h2").TextContent);
        Assert.Equal(Ui.EditorCanvasLabel, page.Find(".diagram-canvas").GetAttribute("aria-label"));
        Assert.Equal(Ui.EditorSolutionLabel, page.Find(".editor-solution h2").TextContent);
        Assert.Contains(Ui.EditorPropertiesLabel, page.Find(".editor-status-bar").TextContent, StringComparison.Ordinal);
        Assert.Contains(Ui.EditorStatusLabel, page.Find(".editor-status-bar").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void EmptyCanvas_ShowsFirstStepsHintAndExampleLink_UntilAnElementIsAdded()
    {
        IRenderedComponent<EditorPage> page = Render<EditorPage>();
        Assert.Empty(page.FindAll(".frame-counter"));

        var hint = page.Find(".editor-canvas-area .canvas-empty");
        Assert.Equal(Ui.EditorCanvasEmpty, hint.QuerySelector("p")?.TextContent);
        var link = page.Find(".canvas-empty-example");
        Assert.Equal(Ui.EditorCanvasEmptyOpenExample, link.TextContent);
        Assert.Equal("przyklady", link.GetAttribute("href"));

        EditorState editor = Services.GetRequiredService<EditorState>();
        page.InvokeAsync(() =>
        {
            editor.SetTool(EditorTool.AddInput);
            editor.PlaceElement(new GridPoint(4, 4));
        });

        page.WaitForAssertion(() => Assert.Empty(page.FindAll(".canvas-empty")));

        page.InvokeAsync(() => editor.Undo());
        page.WaitForAssertion(() => Assert.Single(page.FindAll(".canvas-empty")));
    }

#if DEBUG
    [Fact]
    public void FrameCounter_StartsWithFpsQueryInDebugBuilds()
    {
        _module.SetupVoid("startFrameCounter", _ => true).SetVoidResult();
        Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo("/?fps");
        IRenderedComponent<EditorPage> page = Render<EditorPage>();

        Assert.NotNull(page.Find("output.frame-counter"));
        Assert.Equal(Ui.EditorFrameCounter, _module.VerifyInvoke("startFrameCounter").Arguments[1]);
    }
#endif

    [Fact]
    public void ArrangeButton_DisabledWhenEmpty_ArrangesLoadedDiagram()
    {
        IRenderedComponent<EditorPage> page = Render<EditorPage>();
        Assert.True(page.Find(".arrange-button").HasAttribute("disabled"));
        Assert.Equal(Ui.EditorArrangeHint, page.Find(".arrange-button").GetAttribute("title"));

        EditorState editor = Services.GetRequiredService<EditorState>();
        Diagram diagram = BlokLab.Engine.Diagrams.Script.BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n");
        page.InvokeAsync(() => editor.Load(diagram, "test"));
        page.Find(".arrange-button").Click();

        Assert.Equal(Ui.EditorHistoryArrange, editor.UndoDescription);
        Assert.NotEqual(
            diagram.Elements.Select(element => element.Position),
            editor.Diagram.Elements.Select(element => element.Position));
    }

    [Fact]
    public void SolutionPanel_CanCollapseAndPersistWidth()
    {
        IRenderedComponent<EditorPage> page = Render<EditorPage>();

        page.Find(".solution-toggle").Click();
        Assert.Equal("false", page.Find(".solution-toggle").GetAttribute("aria-expanded"));
        Assert.Contains("solution-collapsed", page.Find(".editor-solution").ClassList);

        page.Find(".solution-toggle").Click();
        page.Find("#solution-width").Input("420");
        Assert.Equal("420", _module.VerifyInvoke("setStorageItem").Arguments[1]);
    }

    [Fact]
    public void Render_PaletteToolsHaveSvgIconsLabelsShortcutsAndHints()
    {
        IRenderedComponent<EditorPage> page = Render<EditorPage>();
        string[] labels = [Ui.EditorToolInput, Ui.EditorToolOutput, Ui.EditorToolBlock, Ui.EditorToolSum, Ui.EditorToolBranch];
        string[] shortcuts = [Ui.EditorToolInputShortcut, Ui.EditorToolOutputShortcut, Ui.EditorToolBlockShortcut, Ui.EditorToolSumShortcut, Ui.EditorToolBranchShortcut];
        string[] hints = [Ui.EditorToolInputHint, Ui.EditorToolOutputHint, Ui.EditorToolBlockHint, Ui.EditorToolSumHint, Ui.EditorToolBranchHint];
        string[] icons = ["input", "output", "block", "sum", "branch"];

        var buttons = page.FindAll(".palette-tool");
        Assert.Equal(labels.Length, buttons.Count);
        for (int index = 0; index < buttons.Count; index++)
        {
            var button = buttons[index];
            Assert.Equal(labels[index], button.QuerySelector(".palette-tool-label")?.TextContent);
            Assert.Equal(shortcuts[index], button.QuerySelector("kbd")?.TextContent);
            Assert.Equal(hints[index], button.GetAttribute("title"));
            Assert.Equal($"icons/{icons[index]}.svg", button.QuerySelector("img")?.GetAttribute("src"));
        }

        buttons[^1].Click();
        Assert.Equal(EditorTool.AddBranch, Services.GetRequiredService<EditorState>().Tool);
        Assert.Equal("true", page.FindAll(".palette-tool")[^1].GetAttribute("aria-pressed"));
    }

    [Theory]
    [InlineData(0, EditorTool.AddInput)]
    [InlineData(1, EditorTool.AddOutput)]
    [InlineData(2, EditorTool.AddBlock)]
    [InlineData(3, EditorTool.AddSum)]
    [InlineData(4, EditorTool.AddBranch)]
    public void SecondClickOnTheActivePaletteTool_PutsItDown(int index, EditorTool tool)
    {
        IRenderedComponent<EditorPage> page = Render<EditorPage>();
        EditorState editor = Services.GetRequiredService<EditorState>();

        page.FindAll(".palette-tool")[index].Click();
        Assert.Equal(tool, editor.Tool);
        Assert.Equal("true", page.FindAll(".palette-tool")[index].GetAttribute("aria-pressed"));
        page.FindAll(".palette-tool")[index].Click();

        Assert.Equal(EditorTool.Select, editor.Tool);
        Assert.Equal("false", page.FindAll(".palette-tool")[index].GetAttribute("aria-pressed"));
    }

    [Fact]
    public void SumProperties_EditSignCountAndSide()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        editor.Apply(diagram => diagram.AddElement(new SumElement("e1", "S1", default,
            [new(Sign.Plus, Side.Left), new(Sign.Minus, Side.Bottom)], Orientation.Right)), "Dodaj sumator");
        editor.SelectElement("e1");
        IRenderedComponent<EditorPage> page = Render<EditorPage>();

        page.Find(".sum-sign-toggle").Click();
        page.Find("#sum-input-count").Change("3");
        page.Find("#sum-input-side-2").Change("Top");

        SumElement sum = Assert.IsType<SumElement>(Assert.Single(editor.Diagram.Elements));
        Assert.Equal(Sign.Minus, sum.Inputs[0].Sign);
        Assert.Equal(3, sum.Inputs.Length);
        Assert.Equal(Side.Top, sum.Inputs[1].Side);
        Assert.Empty(page.FindAll(".sum-removal-confirmation"));
    }

    [Fact]
    public void SumProperties_RequiresConfirmationBeforeDisconnectingRemovedInput()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        editor.Apply(diagram => diagram
            .AddElement(new InputElement("e1", "U", default))
            .AddElement(new SumElement("e2", "S1", default,
                [new(Sign.Plus, Side.Left), new(Sign.Plus, Side.Bottom), new(Sign.Minus, Side.Top)], Orientation.Right))
            .Connect(PortRef.Out("e1"), PortRef.In("e2", 2)), "Wczytaj schemat");
        editor.SelectElement("e2");
        IRenderedComponent<EditorPage> page = Render<EditorPage>();

        page.Find("#sum-input-count").Change("2");

        Assert.Single(editor.Diagram.Wires);
        Assert.Contains(Ui.EditorSumRemoveInputConfirm, page.Find(".sum-removal-confirmation").TextContent, StringComparison.Ordinal);
        page.Find(".sum-removal-confirmation button").Click();

        Assert.Empty(editor.Diagram.Wires);
        Assert.Equal(2, Assert.IsType<SumElement>(editor.Diagram.Elements[1]).Inputs.Length);
    }

    [Fact]
    public void ElementProperties_EditNameValueAndOrientation()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        editor.Apply(diagram => diagram.AddElement(new BlockElement("e1", "G1", default, null, Orientation.Right)), "Dodaj blok");
        editor.SelectElement("e1");
        IRenderedComponent<EditorPage> page = Render<EditorPage>();

        page.Find("#selected-element-name").Change("H1");
        page.Find("#selected-block-value").Change("10/(s+1)");
        page.Find("#selected-element-orientation").Change("Left");

        BlockElement block = Assert.IsType<BlockElement>(Assert.Single(editor.Diagram.Elements));
        Assert.Equal("H1", block.Name);
        Assert.Equal("10/(s+1)", block.Value);
        Assert.Equal(Orientation.Left, block.Orientation);
        Assert.True(editor.Undo());
        Assert.Equal(Orientation.Right, Assert.IsType<BlockElement>(editor.Diagram.Elements[0]).Orientation);
    }

    [Fact]
    public void ElementProperties_InvalidValueShowsPolishErrorAndKeepsLastValidValue()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        editor.Apply(diagram => diagram.AddElement(new BlockElement("e1", "G1", default, "2", Orientation.Right)), "Dodaj blok");
        editor.SelectElement("e1");
        IRenderedComponent<EditorPage> page = Render<EditorPage>();

        page.Find("#selected-block-value").Change("1/(s+");

        Assert.Equal("2", Assert.IsType<BlockElement>(editor.Diagram.Elements[0]).Value);
        Assert.NotEmpty(page.FindAll(".element-property-error"));
    }

    [Fact]
    public void TextButton_TogglesScriptViewWithCurrentDiagram()
    {
        IRenderedComponent<EditorPage> page = Render<EditorPage>();
        Assert.Empty(page.FindAll(".script-view"));

        page.Find(".script-toggle").Click();
        Assert.Single(page.FindAll(".script-view"));
        Assert.Equal("true", page.Find(".script-toggle").GetAttribute("aria-pressed"));

        page.Find(".script-view-close").Click();
        Assert.Empty(page.FindAll(".script-view"));
    }

    [Fact]
    public void CtrlE_IsRegisteredAsShortcutAndTogglesScriptView()
    {
        IRenderedComponent<EditorPage> page = Render<EditorPage>();
        Shortcuts shortcuts = Services.GetRequiredService<Shortcuts>();

        Assert.Contains(shortcuts.Actions, action => action.Key == "e" && action.RequiresControlOrMeta);
        page.InvokeAsync(() => shortcuts.OnKeyDown("e", ctrlKey: true, metaKey: false, shiftKey: false, isTextInput: false));

        page.WaitForAssertion(() => Assert.Single(page.FindAll(".script-view")));
    }
}
