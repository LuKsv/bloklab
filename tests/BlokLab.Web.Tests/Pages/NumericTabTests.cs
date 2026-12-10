using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Numeric;
using BlokLab.Web.Pages;
using BlokLab.Web.Services;
using BlokLab.Web.State;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Pages;

public sealed class NumericTabTests : BunitContext
{
    public NumericTabTests()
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

    private IRenderedComponent<EditorPage> OpenNumericTab(string example)
    {
        Editor.Load(Services.GetRequiredService<ExampleLibrary>().Load(example), "Otwórz przykład");
        IRenderedComponent<EditorPage> page = Render<EditorPage>();
        page.Find(".editor-solve").Click();
        page.Find(".solution-tab[data-tab=\"Numeric\"]").Click();
        return page;
    }

    [Fact]
    public void Example12_ShowsValuesResultPolesStabilityAndBothPlots()
    {
        IRenderedComponent<EditorPage> page = OpenNumericTab("12-regulator-p.blok");

        Assert.Equal(["G1", "K_p"], page.FindAll(".numeric-value").Select(row => row.GetAttribute("data-name")));
        Assert.Contains("<mn>4</mn>", page.Find(".numeric-result").InnerHtml, StringComparison.Ordinal);
        Assert.Contains("−1 ± 1,7321j", page.Find(".numeric-poles").TextContent, StringComparison.Ordinal);
        Assert.Contains("brak", page.Find(".numeric-zeros").TextContent, StringComparison.Ordinal);
        Assert.Contains("stabilny", page.Find(".numeric-verdict").TextContent, StringComparison.Ordinal);
        Assert.Contains("1", page.Find(".numeric-gain").TextContent, StringComparison.Ordinal);
        Assert.NotEmpty(page.FindAll(".step-response polyline.chart-line"));
        Assert.Equal(2, page.FindAll(".pole-marker").Count);
    }

    [Fact]
    public void ChangingAParameter_UpdatesTheResultAndTheEditorDiagram()
    {
        IRenderedComponent<EditorPage> page = OpenNumericTab("12-regulator-p.blok");

        page.Find("#numeric-value-K_p").Change("8");

        Assert.Equal("8", ValuePanel.Of(Editor.Diagram).Find("K_p")!.Text);
        Assert.Contains("<mn>8</mn>", page.Find(".numeric-result").InnerHtml, StringComparison.Ordinal);
        Assert.Contains("1", page.Find(".numeric-gain").TextContent, StringComparison.Ordinal);
        Assert.True(Editor.Undo());
        Assert.Equal("4", ValuePanel.Of(Editor.Diagram).Find("K_p")!.Text);
    }

    [Fact]
    public void ClearedParameter_StaysASymbol_AndThereAreNoPlotsUntilItIsFilledIn()
    {
        IRenderedComponent<EditorPage> page = OpenNumericTab("12-regulator-p.blok");

        page.Find("#numeric-value-K_p").Change("");

        Assert.Contains("K", page.Find(".numeric-result").TextContent, StringComparison.Ordinal);
        Assert.Contains("Bez wartości: K_p", page.Find(".numeric-message").TextContent, StringComparison.Ordinal);
        Assert.Empty(page.FindAll(".numeric-plots"));
        Assert.Contains("zostaje symbolem", page.Find(".numeric-value[data-name=\"K_p\"] .numeric-value-status").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void InvalidValue_ShowsAnErrorInPolish_AndNoResult()
    {
        IRenderedComponent<EditorPage> page = OpenNumericTab("12-regulator-p.blok");

        page.Find("#numeric-value-K_p").Change("2+");

        Assert.Equal("true", page.Find("#numeric-value-K_p").GetAttribute("aria-invalid"));
        Assert.False(string.IsNullOrWhiteSpace(page.Find(".numeric-value-error").TextContent));
        Assert.Empty(page.FindAll(".numeric-result"));
        Assert.Empty(page.FindAll(".numeric-plots"));
    }

    [Fact]
    public void UnstableSystem_IsSaidSo_InTheVerdict()
    {
        IRenderedComponent<EditorPage> page = OpenNumericTab("12-regulator-p.blok");

        page.Find("#numeric-value-G1").Change("1/(s*(s-2))");

        Assert.Contains("niestabilny", page.Find(".numeric-verdict").TextContent, StringComparison.Ordinal);
        Assert.Contains("numeric-unstable", page.Find(".numeric-verdict").ClassList);
    }

    [Fact]
    public void TabIsListedAfterTheEquations()
    {
        IRenderedComponent<EditorPage> page = OpenNumericTab("12-regulator-p.blok");

        Assert.Equal("Liczbowo", page.FindAll(".solution-tab").Last().TextContent);
        Assert.Equal("true", page.Find(".solution-tab[data-tab=\"Numeric\"]").GetAttribute("aria-selected"));
    }
}
