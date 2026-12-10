using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Web.Pages;
using BlokLab.Web.Services;
using BlokLab.Web.State;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Pages;

public sealed class EditorValidationTests : BunitContext
{
    public EditorValidationTests()
    {
        Services.AddScoped<BrowserApi>();
        Services.AddSingleton(Ui.EditorTexts);
        Services.AddScoped<EditorState>();
        Services.AddScoped<SolutionState>();
        Services.AddScoped<StepPlayback>();
        Services.AddScoped<LearningMode>();
        Services.AddScoped<NotificationCenter>();
        Services.AddScoped<Shortcuts>();
        Services.AddSingleton<ExampleLibrary>();
        Bunit.BunitJSModuleInterop module = JSInterop.SetupModule("./js/interop.js");
        module.Setup<string?>("getStorageItem", _ => true).SetResult(null);
        module.Setup<ElementSize>("getElementSize", _ => true).SetResult(new ElementSize(800, 600));
        module.SetupVoid("setStorageItem", _ => true).SetVoidResult();
        module.SetupVoid("registerShortcuts", _ => true).SetVoidResult();
        module.SetupVoid("unregisterShortcuts", _ => true).SetVoidResult();
    }

    private EditorState Editor => Services.GetRequiredService<EditorState>();

    [Fact]
    public void EmptyDiagram_SolveDisabledWithHint()
    {
        IRenderedComponent<EditorPage> page = Render<EditorPage>();

        Assert.True(page.Find(".editor-solve").HasAttribute("disabled"));
        Assert.Equal(Ui.EditorSolveNeedsDiagram, page.Find(".solve-blocked-reason").TextContent);
        Assert.Empty(page.FindAll(".editor-issue"));
    }

    [Fact]
    public void CompleteExample_SolveShowsBothMethods()
    {
        Editor.Load(Services.GetRequiredService<ExampleLibrary>().Load("01-pojedyncza-petla.blok"), "Otwórz przykład 01");
        IRenderedComponent<EditorPage> page = Render<EditorPage>();

        Assert.False(page.Find(".editor-solve").HasAttribute("disabled"));
        Assert.Contains(Ui.EditorStatusOk, page.Find(".editor-status-ok").TextContent, StringComparison.Ordinal);
        page.Find(".editor-solve").Click();

        Assert.Equal($"{Ui.EditorSolutionTransfer} Y/U", page.Find(".editor-transfer").GetAttribute("aria-label"));
        Assert.Equal(
            [Ui.SolutionTabResult, Ui.SolutionTabSteps, Ui.SolutionTabMason, Ui.SolutionTabEquations, Ui.SolutionTabNumeric],
            page.FindAll("[role=tab]").Select(tab => tab.TextContent));
        Assert.Equal("true", page.Find("[role=tab][data-tab=Result]").GetAttribute("aria-selected"));

        page.Find("[role=tab][data-tab=Mason]").Click();
        Assert.Contains("Wzór Masona", page.Find("[role=tabpanel]").TextContent, StringComparison.Ordinal);

        page.Find("[role=tab][data-tab=Mason]").KeyDown("ArrowRight");
        Assert.Equal("true", page.Find("[role=tab][data-tab=Equations]").GetAttribute("aria-selected"));
        Assert.Contains("Cramer", page.Find("[role=tabpanel]").TextContent, StringComparison.Ordinal);

        page.Find("[role=tab][data-tab=Steps]").Click();
        Assert.NotEmpty(page.FindAll(".step-card"));
    }

    [Fact]
    public void SolvedThenEdited_ShowsOutdatedMessage_CtrlEnterSolvesAgain()
    {
        Editor.Load(Services.GetRequiredService<ExampleLibrary>().Load("01-pojedyncza-petla.blok"), "Otwórz przykład 01");
        IRenderedComponent<EditorPage> page = Render<EditorPage>();
        page.Find(".editor-solve").Click();
        Assert.Empty(page.FindAll(".solution-outdated"));

        Element block = Editor.Diagram.Elements.OfType<BlockElement>().First();
        page.InvokeAsync(() => Editor.Apply(diagram => diagram.MoveElement(block.Id, block.Position with { Y = block.Position.Y + 2 }), "przesuń"));
        Assert.Equal(Ui.EditorSolutionOutdated, page.Find(".solution-outdated").TextContent);

        Shortcuts shortcuts = Services.GetRequiredService<Shortcuts>();
        page.InvokeAsync(() => shortcuts.OnKeyDown("Enter", ctrlKey: true, metaKey: false, shiftKey: false, isTextInput: false));
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(".solution-outdated")));
    }

    [Fact]
    public void RemovedWire_ShowsProblemPulsingPortAndBlocksSolve()
    {
        Editor.Load(Services.GetRequiredService<ExampleLibrary>().Load("01-pojedyncza-petla.blok"), "Otwórz przykład 01");
        BlockElement g1 = (BlockElement)Editor.Diagram.FindByName("G1")!;
        IRenderedComponent<EditorPage> page = Render<EditorPage>();

        Editor.Apply(diagram => diagram.Disconnect(diagram.Wires.Single(wire => wire.To.ElementId == g1.Id).Id), "Usuń przewód");

        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll(".editor-issue.issue-error")));
        Assert.True(page.Find(".editor-solve").HasAttribute("disabled"));
        Assert.StartsWith("Popraw schemat", page.Find(".solve-blocked-reason").TextContent, StringComparison.Ordinal);
        Assert.Contains(page.FindAll("circle.port-unconnected"), port => port.GetAttribute("data-port-ref") == PortRef.In(g1.Id).ToString());
    }

    [Fact]
    public void ClickOnProblem_SelectsItsElement()
    {
        Editor.Load(Services.GetRequiredService<ExampleLibrary>().Load("01-pojedyncza-petla.blok"), "Otwórz przykład 01");
        BlockElement g1 = (BlockElement)Editor.Diagram.FindByName("G1")!;
        Editor.Apply(diagram => diagram.Disconnect(diagram.Wires.Single(wire => wire.To.ElementId == g1.Id).Id), "Usuń przewód");
        IRenderedComponent<EditorPage> page = Render<EditorPage>();

        page.FindAll(".editor-issue-select").First(button => button.TextContent.Contains("G1", StringComparison.Ordinal)).Click();

        Assert.Contains(g1.Id, Editor.Selection);
    }

    [Fact]
    public void ChangeAfterSolving_MarksSolutionOutdated()
    {
        Editor.Load(Services.GetRequiredService<ExampleLibrary>().Load("01-pojedyncza-petla.blok"), "Otwórz przykład 01");
        IRenderedComponent<EditorPage> page = Render<EditorPage>();
        page.Find(".editor-solve").Click();
        Assert.Empty(page.FindAll(".solution-outdated"));

        Editor.Apply(diagram => diagram.WithTitle("Zmieniony"), "Zmień tytuł");

        page.WaitForAssertion(() => Assert.Equal(Ui.EditorSolutionOutdated, page.Find(".solution-outdated").TextContent));
    }

    [Fact]
    public void ShowLarge_PlaysTheStepOnTheCanvas_ArrowsMove_BeforeAfterAndEscapeReturn()
    {
        Editor.Load(Services.GetRequiredService<ExampleLibrary>().Load("07-ogata-zazebione.blok"), "Otwórz przykład 07");
        IRenderedComponent<EditorPage> page = Render<EditorPage>();
        page.Find(".editor-solve").Click();
        page.Find("[role=tab][data-tab=Steps]").Click();

        page.FindAll(".step-show-large")[1].Click();

        Assert.NotNull(page.Find(".step-player"));
        Assert.Empty(page.FindAll(".diagram-canvas"));
        string first = page.Find(".step-player-position").TextContent;
        Assert.StartsWith("Krok 2 z ", first);

        page.Find(".editor-page").KeyDown("ArrowRight");
        Assert.NotEqual(first, page.Find(".step-player-position").TextContent);
        page.Find(".editor-page").KeyDown("ArrowLeft");
        Assert.Equal(first, page.Find(".step-player-position").TextContent);

        page.Find(".step-player-before").Click();
        Assert.Equal("true", page.Find(".step-player-before").GetAttribute("aria-pressed"));

        page.Find(".editor-page").KeyDown("Escape");
        Assert.Empty(page.FindAll(".step-player"));
        Assert.NotEmpty(page.FindAll(".diagram-canvas"));
    }
}
