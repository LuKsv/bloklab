using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Web.Pages;
using BlokLab.Web.Services;
using BlokLab.Web.State;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Pages;

public sealed class SolutionEdgeCasesTests : BunitContext
{
    public SolutionEdgeCasesTests()
    {
        Services.AddScoped<BrowserApi>();
        Services.AddSingleton(Ui.EditorTexts);
        Services.AddScoped<EditorState>();
        Services.AddScoped<SolutionState>();
        Services.AddScoped<StepPlayback>();
        Services.AddScoped<LearningMode>();
        Services.AddScoped<NotificationCenter>();
        Services.AddScoped<Shortcuts>();
        var module = JSInterop.SetupModule("./js/interop.js");
        module.Setup<string?>("getStorageItem", _ => true).SetResult(null);
        module.Setup<ElementSize>("getElementSize", _ => true).SetResult(new ElementSize(800, 600));
        module.SetupVoid("setStorageItem", _ => true).SetVoidResult();
        module.SetupVoid("registerShortcuts", _ => true).SetVoidResult();
        module.SetupVoid("unregisterShortcuts", _ => true).SetVoidResult();
    }

    private EditorState Editor => Services.GetRequiredService<EditorState>();

    private IRenderedComponent<EditorPage> Solve(string script)
    {
        Editor.Load(AutoLayout.Arrange(BlokScriptParser.Parse(script)), "test");
        IRenderedComponent<EditorPage> page = Render<EditorPage>();
        page.Find(".editor-solve").Click();
        return page;
    }

    [Fact]
    public void DeltaZero_ShowsSingularMessageInsteadOfFormula()
    {
        IRenderedComponent<EditorPage> page = Solve("wejścia: U\nwyjścia: Y\nU -> S1 -> P1 -> Y\nP1 -> +S1\n");

        Assert.Equal(Ui.SolutionSingular, page.Find(".solution-singular").TextContent);
        Assert.Empty(page.FindAll(".solution-result .math-view"));
    }

    [Fact]
    public void DeltaZeroOnlyWithValues_ShowsSymbolicResultAndWarning()
    {
        IRenderedComponent<EditorPage> page = Solve("wejścia: U\nwyjścia: Y\nU -> S1 -> P1 -> Y\nP1 -> H1 -> +S1\nH1 = 1\n");

        Assert.Single(page.FindAll(".solution-result .math-view"));
        Assert.Empty(page.FindAll(".solution-result-values"));
        Assert.Contains(MasonValueSubstitutor.SingularAfterSubstitutionMessage, page.Find(".solution-result-warnings").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void NoPath_ShowsZeroWithExplanation()
    {
        IRenderedComponent<EditorPage> page = Solve("wejścia: U, Z\nwyjścia: Y, W\nU -> G1 -> Y\nZ -> G2 -> W\n");

        var pairs = page.FindAll(".solution-pair");
        int noPath = pairs.ToList().FindIndex(pair => pair.TextContent == "W/U");
        pairs[noPath].Click();

        Assert.Contains("Brak drogi", page.Find(".solution-result-warnings").TextContent, StringComparison.Ordinal);
        Assert.Contains("0", page.Find(".solution-result .math-view").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void DiagramWithErrors_ListsProblems_ClickSelectsElement()
    {
        Diagram diagram = AutoLayout.Arrange(BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n"));
        Wire last = diagram.Wires.Single(wire => diagram.Elements.Single(element => element.Id == wire.To.ElementId).Name == "Y");
        Editor.Load(diagram.Disconnect(last.Id), "test");
        IRenderedComponent<EditorPage> page = Render<EditorPage>();

        var issues = page.FindAll(".solution-issues .solution-issue");
        Assert.NotEmpty(issues);
        Assert.Equal(Ui.SolutionIssuesTitle, page.Find(".solution-issues p").TextContent);

        issues[0].Click();

        Assert.NotEmpty(Editor.Selection);
    }

    [Fact]
    public void LongFormula_ScrollsInsideItsBlockInsteadOfWideningThePanel()
    {
        IRenderedComponent<EditorPage> page = Solve(
            "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> S2 -> G2 -> S3 -> G3 -> S4 -> G4 -> P1 -> Y\nP1 -> H1 -> -S1\nP1 -> H2 -> -S2\nP1 -> H3 -> -S3\nP1 -> H4 -> -S4\n");

        Assert.NotNull(page.Find(".solution-tab-panel .math-block"));
        string css = File.ReadAllText(RepositoryFiles.PathOf("src/BlokLab.Web/wwwroot/css/app.css"));
        int rule = css.IndexOf(".math-block {", StringComparison.Ordinal);
        string block = css[rule..css.IndexOf('}', rule)];
        Assert.Contains("overflow-x: auto", block, StringComparison.Ordinal);
        Assert.Contains("max-width: 100%", block, StringComparison.Ordinal);
    }
}
