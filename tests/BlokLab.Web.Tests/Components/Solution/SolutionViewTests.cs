using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;
using BlokLab.Web.Components.Solution;
using BlokLab.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using EngineSolution = BlokLab.Engine.Solutions.Solution;

namespace BlokLab.Web.Tests.Components.Solution;

public sealed class SolutionViewTests : BunitContext
{
    public SolutionViewTests()
    {
        Services.AddScoped<BrowserApi>();
    }

    [Fact]
    public void Render_MasonSolution_ShowsStepsFormulasWarningsVerificationAndReferences()
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        string example = Directory.EnumerateFiles(examples, "07-*.blok").Single();
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(example));
        EngineSolution explained = MasonExplainer.Explain(diagram, MasonSolver.Solve(diagram, "U", "Y"));
        EngineSolution solution = new(
            explained.Title,
            explained.Method,
            explained.Steps,
            explained.Result,
            ["Ostrzeżenie testowe."],
            ["Wzór Masona", "Metoda Cramera"]);
        List<ImmutableArray<string>> hovered = [];
        EventCallback<ImmutableArray<string>> callback = EventCallback.Factory.Create<ImmutableArray<string>>(
            this,
            elementIds => hovered.Add(elementIds));

        IRenderedComponent<SolutionView> view = Render<SolutionView>(parameters => parameters
            .Add(component => component.Solution, solution)
            .Add(component => component.OnRefHover, callback));

        Assert.Equal(diagram.Title, view.Find(".solution-header h2").TextContent);
        Assert.Equal(solution.Method, view.Find(".solution-method").TextContent);
        Assert.Equal(6, view.FindAll(".solution-step").Count);
        Assert.Equal("1. Ścieżki w przód", view.Find(".solution-step h3").TextContent);
        Assert.NotEmpty(view.FindAll(".solution-formulas math"));
        Assert.NotEmpty(view.FindAll(".solution-result math"));
        Assert.Equal(Ui.SolutionWarningsTitle, view.Find(".solution-warnings h3").TextContent);
        Assert.Equal("Ostrzeżenie testowe.", view.Find(".solution-warnings li").TextContent);
        Assert.Equal(["Wzór Masona", "Metoda Cramera"], view.FindAll(".solution-method-chip").Select(chip => chip.TextContent));

        view.Find(".rich-text-reference").TriggerEvent("onmouseenter", new MouseEventArgs());

        Assert.Single(hovered);
        Assert.NotEmpty(hovered[0]);
    }
}
