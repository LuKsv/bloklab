using BlokLab.Editing;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Web.Pages;
using BlokLab.Web.Services;
using BlokLab.Web.State;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Pages;

public sealed class SolutionResultTabTests : BunitContext
{
    private readonly Bunit.BunitJSModuleInterop _module;

    public SolutionResultTabTests()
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
        _module = JSInterop.SetupModule("./js/interop.js");
        _module.Setup<string?>("getStorageItem", _ => true).SetResult(null);
        _module.Setup<ElementSize>("getElementSize", _ => true).SetResult(new ElementSize(800, 600));
        _module.SetupVoid("setStorageItem", _ => true).SetVoidResult();
        _module.SetupVoid("registerShortcuts", _ => true).SetVoidResult();
        _module.SetupVoid("unregisterShortcuts", _ => true).SetVoidResult();
        _module.SetupVoid("copyText", _ => true).SetVoidResult();
    }

    private IRenderedComponent<EditorPage> SolveExample(string file)
    {
        Services.GetRequiredService<EditorState>().Load(Services.GetRequiredService<ExampleLibrary>().Load(file), "test");
        IRenderedComponent<EditorPage> page = Render<EditorPage>();
        page.Find(".editor-solve").Click();
        return page;
    }

    [Fact]
    public void Example06_HasTwoPairs_ChoosingOneShowsItsResult()
    {
        IRenderedComponent<EditorPage> page = SolveExample("06-zaklocenie.blok");

        var pairs = page.FindAll(".solution-pair");
        Assert.Equal(["Y/U", "Y/Z"], pairs.Select(pair => pair.TextContent));
        Assert.Equal("true", pairs[0].GetAttribute("aria-checked"));
        Assert.Equal($"{Ui.EditorSolutionTransfer} Y/U", page.Find(".solution-result").GetAttribute("aria-label"));

        page.FindAll(".solution-pair")[1].Click();

        Assert.Equal("true", page.FindAll(".solution-pair")[1].GetAttribute("aria-checked"));
        Assert.Equal($"{Ui.EditorSolutionTransfer} Y/Z", page.Find(".solution-result").GetAttribute("aria-label"));
        TransferSolutions selected = Services.GetRequiredService<SolutionState>().SelectedPair!;
        Assert.Equal(("Z", "Y"), (selected.InputName, selected.OutputName));
        Assert.Contains("<math", page.Find(".solution-result").InnerHtml, StringComparison.Ordinal);
    }

    [Fact]
    public void SinglePair_HasNoPairChoice()
    {
        IRenderedComponent<EditorPage> page = SolveExample("01-pojedyncza-petla.blok");

        Assert.Empty(page.FindAll(".solution-pair"));
        Assert.Empty(page.FindAll(".solution-result-values"));
        Assert.Single(page.FindAll(".solution-result"));
    }

    [Fact]
    public void Example09_ShowsSymbolicAndValueSubstitutedResult()
    {
        IRenderedComponent<EditorPage> page = SolveExample("09-liczbowy.blok");

        string[] headings = [.. page.FindAll(".solution-result h3").Select(heading => heading.TextContent)];
        Assert.Equal([Ui.SolutionResultSymbolic, Ui.SolutionResultWithValues], headings);
        TransferSolutions pair = Services.GetRequiredService<SolutionState>().SelectedPair!;
        Assert.Contains("G1", TextFormatter.Format(pair.Equation!), StringComparison.Ordinal);
        Assert.DoesNotContain("G1", TextFormatter.Format(pair.EquationWithValues!), StringComparison.Ordinal);
        Assert.Contains("s", TextFormatter.Format(pair.EquationWithValues!), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0, "Y/U")]
    [InlineData(1, "frac{Y}{U}")]
    [InlineData(2, "<math")]
    public void CopyButtons_CopyTextLatexAndMathML(int button, string expected)
    {
        IRenderedComponent<EditorPage> page = SolveExample("01-pojedyncza-petla.blok");
        var buttons = page.FindAll(".solution-result .math-copy button");
        Assert.Equal([Ui.CopyAsText, Ui.CopyAsLatex, Ui.CopyAsMathML], buttons.Select(item => item.TextContent));

        buttons[button].Click();

        Assert.Contains(expected, _module.VerifyInvoke("copyText").Arguments[0] as string, StringComparison.Ordinal);
    }

    [Fact]
    public void Example07_HoveringEachLoop_HighlightsExactlyThatLoop()
    {
        IRenderedComponent<EditorPage> page = SolveExample("07-ogata-zazebione.blok");
        page.Find("[role=tab][data-tab=Mason]").Click();
        EditorState editor = Services.GetRequiredService<EditorState>();
        MasonResult analysis = Services.GetRequiredService<SolutionState>().SelectedPair!.Analysis!;
        Dictionary<string, SignalFlowNode> nodes = analysis.Graph!.Nodes.ToDictionary(node => node.Id);

        Assert.Equal(analysis.Paths.Length, page.FindAll(".mason-paths .mason-item").Count);
        Assert.Equal(analysis.Loops.Length, page.FindAll(".mason-loops .mason-item").Count);
        Assert.True(analysis.Loops.Length >= 3);
        for (int index = 0; index < analysis.Loops.Length; index++)
        {
            page.Find($".mason-loops .mason-item[data-loop='{index + 1}']").MouseEnter();

            string[] expected = [.. analysis.Loops[index].NodeIds.Select(id => nodes[id].Element?.Name).OfType<string>().Order(StringComparer.Ordinal)];
            string[] highlighted = [.. page.FindAll("g.diagram-element.hl-path").Select(element => element.GetAttribute("data-element-name")!).Order(StringComparer.Ordinal)];
            Assert.Equal(expected, highlighted);
            Assert.NotEmpty(page.FindAll("path.diagram-wire.hl-path"));

            page.Find($".mason-loops .mason-item[data-loop='{index + 1}']").MouseLeave();
            Assert.Empty(page.FindAll(".hl-path"));
        }

        Assert.Empty(editor.Highlights);
    }

    [Fact]
    public void NonTouchingSet_HighlightsEveryLoopOfTheSet_AndKeyboardFocusWorks()
    {
        IRenderedComponent<EditorPage> page = SolveExample("04-petle-niestykajace.blok");
        page.Find("[role=tab][data-tab=Mason]").Click();
        EditorState editor = Services.GetRequiredService<EditorState>();
        MasonResult analysis = Services.GetRequiredService<SolutionState>().SelectedPair!.Analysis!;
        Assert.NotEmpty(analysis.NonTouching);

        page.Find(".mason-non-touching .mason-item").Focus();

        Assert.Equal(analysis.NonTouching[0].Length, editor.Highlights.Length);

        page.Find(".mason-non-touching .mason-item").Blur();
        Assert.Empty(editor.Highlights);
        Assert.NotEmpty(page.FindAll(".mason-view .math-view"));
    }

    [Fact]
    public void Example06_EquationsTab_ShowsSubstitutionPerPairAndCollapsedCramer()
    {
        IRenderedComponent<EditorPage> page = SolveExample("06-zaklocenie.blok");

        page.Find("[role=tab][data-tab=Equations]").Click();

        var pairs = page.FindAll(".equations-pair");
        Assert.Equal(
            [string.Format(Ui.SolutionEquationsPair, "Y/U"), string.Format(Ui.SolutionEquationsPair, "Y/Z")],
            pairs.Select(pair => pair.GetAttribute("aria-label")));
        foreach (var pair in pairs)
        {
            string[] stepTitles = [.. pair.QuerySelectorAll(":scope > .solution-view .solution-step h3").Select(title => title.TextContent)];
            Assert.Contains(stepTitles, title => title.Contains("Równania sygnałów", StringComparison.Ordinal));
            Assert.True(stepTitles.Length >= 3, string.Join(" | ", stepTitles));

            var cramer = pair.QuerySelector("details.cramer-details")!;
            Assert.False(cramer.HasAttribute("open"));
            Assert.Equal(Ui.SolutionCramerSummary, cramer.QuerySelector("summary")!.TextContent);
            Assert.Contains("<mtable", cramer.InnerHtml, StringComparison.Ordinal);
        }
    }
}
