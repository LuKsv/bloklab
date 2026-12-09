using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Solutions;
using BlokLab.Web.Components.Solution;
using BlokLab.Web.Services;
using BlokLab.Web.State;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Components.Solution;

public sealed class StepCardsTests : BunitContext
{
    public StepCardsTests() => Services.AddSingleton(Ui.EditorTexts).AddScoped<EditorState>().AddScoped<BrowserApi>();

    private static Engine.Solutions.Solution Example07()
    {
        string file = Directory.EnumerateFiles(Path.Combine(RepositoryFiles.Root, "examples"), "07-*.blok").Single();
        Diagram diagram = AutoLayout.Arrange(BlokScriptParser.Parse(File.ReadAllText(file)));
        DiagramExpectation pair = diagram.Expectations[0];
        return ReductionSolution.Build(diagram, pair.InputName, pair.OutputName, new ReductionOptions { ExactCheck = true });
    }

    [Fact]
    public void EveryStep_IsACardWithNumberRuleFormulasAndAMiniature()
    {
        Engine.Solutions.Solution solution = Example07();

        IRenderedComponent<StepCards> cards = Render<StepCards>(p => p.Add(c => c.Solution, solution));

        var items = cards.FindAll("li.step-card");
        Assert.Equal(solution.Steps.Length, items.Count);
        Assert.Equal(string.Format(Ui.SolutionStepCardTitle, 1, solution.Steps[0].Title), items[0].QuerySelector("h3")!.TextContent);
        Assert.All(items, item => Assert.NotNull(item.QuerySelector("svg.mini-diagram")));
        Assert.Contains(items, item => item.QuerySelectorAll(".solution-formulas").Length > 0);
        Assert.Equal(solution.Steps.Select(s => s.RuleId), items.Select(item => item.GetAttribute("data-rule")));
    }

    [Fact]
    public void ChangedElements_AreHighlightedInTheMiniature()
    {
        IRenderedComponent<StepCards> cards = Render<StepCards>(p => p.Add(c => c.Solution, Example07()));

        Assert.NotEmpty(cards.FindAll("li.step-card .hl-new"));
    }

    [Fact]
    public void ResultCard_ShowsTheFinalEquation()
    {
        Engine.Solutions.Solution solution = Example07();

        IRenderedComponent<StepCards> cards = Render<StepCards>(p => p.Add(c => c.Solution, solution));

        Assert.Contains(Ui.SolutionResultTitle, cards.Find(".step-result h3").TextContent);
        Assert.NotEmpty(cards.Find(".step-result math, .step-result .math-view").TextContent);
    }
}
