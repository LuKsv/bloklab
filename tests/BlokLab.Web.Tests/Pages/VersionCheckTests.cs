using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Web.Pages;
using BlokLab.Web.Services;
using BlokLab.Web.State;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Pages;

public sealed class VersionCheckTests : BunitContext
{
    private const string Branching = "wejścia: U\nwyjścia: Y1, Y2\nU -> P1\nP1 -> G1 -> Y1\nP1 -> H1 -> Y2\n";

    public VersionCheckTests()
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

    private static string Id(Diagram d, string name) => d.Elements.First(e => e.Name == name).Id;

    private static Diagram Disconnect(Diagram d, string from, string to) =>
        d.Disconnect(d.Wires.First(w => w.From.ElementId == Id(d, from) && w.To.ElementId == Id(d, to)).Id);

    private static Diagram MoveBranchBehindBlock(Diagram before)
    {
        Diagram d = Disconnect(Disconnect(Disconnect(before, "U", "P1"), "P1", "G1"), "G1", "Y1");
        return d.Connect(PortRef.Out(Id(d, "U")), PortRef.In(Id(d, "G1")))
            .Connect(PortRef.Out(Id(d, "G1")), PortRef.In(Id(d, "P1")))
            .Connect(PortRef.Out(Id(d, "P1")), PortRef.In(Id(d, "Y1")));
    }

    [Fact]
    public void MyStep_AddsATabCopy_CheckIsDisabledOnTheTask()
    {
        Editor.Load(BlokScriptParser.Parse(Branching), "Otwórz");
        IRenderedComponent<EditorPage> page = Render<EditorPage>();

        Assert.True(page.Find(".version-check").HasAttribute("disabled"));
        page.Find(".version-add").Click();

        Assert.Equal(["Zadanie", "Krok 1"], page.FindAll(".version-tab").Select(tab => tab.TextContent));
        Assert.Equal("true", page.Find(".version-tab[data-version=\"1\"]").GetAttribute("aria-pressed"));
        Assert.False(page.Find(".version-check").HasAttribute("disabled"));
        page.Find(".version-tab[data-version=\"0\"]").Click();
        Assert.Equal("true", page.Find(".version-tab[data-version=\"0\"]").GetAttribute("aria-pressed"));
    }

    [Fact]
    public void UnchangedCopy_IsConfirmed()
    {
        Editor.Load(BlokScriptParser.Parse(Branching), "Otwórz");
        IRenderedComponent<EditorPage> page = Render<EditorPage>();
        page.Find(".version-add").Click();

        page.Find(".version-check").Click();

        Assert.Contains("✓", page.Find(".step-check-ok").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void BranchMovedWithoutCompensation_ShowsTheHint_AndHighlightsAnElement()
    {
        Editor.Load(BlokScriptParser.Parse(Branching), "Otwórz");
        IRenderedComponent<EditorPage> page = Render<EditorPage>();
        page.Find(".version-add").Click();
        Editor.Apply(MoveBranchBehindBlock, "Przenieś odgałęzienie");

        page.Find(".version-check").Click();

        Assert.Contains("✗", page.Find(".step-check-bad").TextContent, StringComparison.Ordinal);
        Assert.Contains("1/G1", page.Find(".step-check-hint").TextContent, StringComparison.Ordinal);
        Assert.NotEmpty(Editor.Highlights);

        Editor.Apply(d => d.RemoveElement(Id(d, "H1")), "Usuń blok");
        Assert.Empty(page.FindAll(".step-check"));
    }

    [Fact]
    public void MyAnswer_EquivalentFormIsCorrect_WrongSignGetsAHint()
    {
        Editor.Load(Services.GetRequiredService<ExampleLibrary>().Load("01-pojedyncza-petla.blok"), "Otwórz przykład 01");
        IRenderedComponent<EditorPage> page = Render<EditorPage>();
        page.Find(".editor-solve").Click();

        page.Find(".my-answer-input").Input("G1/(H1*G1 + 1)");
        page.Find(".my-answer-check").Click();
        Assert.Contains("poprawna", page.Find(".my-answer-result.answer-ok").TextContent, StringComparison.Ordinal);

        page.Find(".my-answer-input").Input("G1/(1 - G1*H1)");
        page.Find(".my-answer-check").Click();
        Assert.Contains("błędna", page.Find(".my-answer-result.answer-bad").TextContent, StringComparison.Ordinal);
        Assert.Contains("znak", page.Find(".my-answer-hint").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Hint_GrowsFromRuleToElementsToTheWholeStep_AndResetsAfterAnEdit()
    {
        Editor.Load(BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> Y\n"), "Otwórz");
        IRenderedComponent<EditorPage> page = Render<EditorPage>();

        page.Find(".step-hint-button").Click();
        Assert.Contains("szeregowe", page.Find(".step-hint-rule").TextContent, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(page.FindAll(".step-hint-elements"));

        page.Find(".step-hint-button").Click();
        Assert.Contains("G1, G2", page.Find(".step-hint-elements").TextContent, StringComparison.Ordinal);
        Assert.Empty(page.FindAll(".step-hint-full"));

        page.Find(".step-hint-button").Click();
        Assert.NotEmpty(page.Find(".step-hint-full").TextContent);

        Editor.Apply(d => d.RemoveElement(d.Elements.First(e => e.Name == "G2").Id), "Usuń blok");
        Assert.Empty(page.FindAll(".step-hint"));
    }
}
