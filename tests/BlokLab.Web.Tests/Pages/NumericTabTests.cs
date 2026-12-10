using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Numeric;
using BlokLab.Web.Components.Solution;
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
    public void NumericParametersGetASlider_WithARangeAroundTheValue_BlocksWithFormulasDoNot()
    {
        IRenderedComponent<EditorPage> page = OpenNumericTab("12-regulator-p.blok");

        AngleSharp.Dom.IElement slider = page.Find(".numeric-value[data-name=\"K_p\"] .numeric-value-slider");
        Assert.Equal(("0", "10", "0.1", "4"), (slider.GetAttribute("min"), slider.GetAttribute("max"), slider.GetAttribute("step"), slider.GetAttribute("value")));
        Assert.Empty(page.FindAll(".numeric-value[data-name=\"G1\"] .numeric-value-slider"));
    }

    [Fact]
    public void MovingTheSlider_RecalculatesAfterTheDelay()
    {
        IRenderedComponent<EditorPage> page = OpenNumericTab("12-regulator-p.blok");

        page.Find(".numeric-value[data-name=\"K_p\"] .numeric-value-slider").Input("6");

        page.WaitForAssertion(() => Assert.Equal("6", ValuePanel.Of(Editor.Diagram).Find("K_p")!.Text), TimeSpan.FromSeconds(5));
        page.WaitForAssertion(() => Assert.Contains("<mn>6</mn>", page.Find(".numeric-result").InnerHtml, StringComparison.Ordinal), TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void WhileTheDelayRuns_TheDiagramIsNotTouched_AndTheSliderKeepsTheNewPosition()
    {
        Editor.Load(Services.GetRequiredService<ExampleLibrary>().Load("12-regulator-p.blok"), "Otwórz przykład");
        IRenderedComponent<NumericTab> tab = Render<NumericTab>(p => p
            .Add(c => c.Diagram, Editor.Diagram).Add(c => c.InputName, "U").Add(c => c.OutputName, "Y").Add(c => c.DebounceMilliseconds, 600_000));
        AngleSharp.Dom.IElement slider = tab.Find(".numeric-value[data-name=\"K_p\"] .numeric-value-slider");

        slider.Input("5");
        slider.Input("7");

        Assert.Equal("4", ValuePanel.Of(Editor.Diagram).Find("K_p")!.Text);
        Assert.Equal("7", tab.Find(".numeric-value[data-name=\"K_p\"] .numeric-value-slider").GetAttribute("value"));
    }

    [Fact]
    public void Overshoot_GrowsWhenTheGainIsRaised()
    {
        IRenderedComponent<EditorPage> page = OpenNumericTab("12-regulator-p.blok");
        string before = page.Find(".step-measure-overshoot").TextContent;

        page.Find(".numeric-value[data-name=\"K_p\"] .numeric-value-slider").Input("9");

        page.WaitForAssertion(() => Assert.NotEqual(before, page.Find(".step-measure-overshoot").TextContent), TimeSpan.FromSeconds(3));
    }


    [Fact]
    public void FormSwitch_ShowsTheResultExpandedOrAsAProduct()
    {
        IRenderedComponent<EditorPage> page = OpenNumericTab("09-liczbowy.blok");
        Assert.Equal("true", page.Find(".numeric-form-expanded").GetAttribute("aria-pressed"));
        string expanded = page.Find(".numeric-result").InnerHtml;

        page.Find(".numeric-form-factored").Click();

        Assert.Equal("true", page.Find(".numeric-form-factored").GetAttribute("aria-pressed"));
        Assert.NotEqual(expanded, page.Find(".numeric-result").InnerHtml);
        page.Find(".numeric-form-expanded").Click();
        Assert.Equal(expanded, page.Find(".numeric-result").InnerHtml);
    }

    [Fact]
    public void NumberFormatSwitch_ShowsPolesAndGainAsFractionsOrDecimals()
    {
        IRenderedComponent<EditorPage> page = OpenNumericTab("12-regulator-p.blok");
        page.Find("#numeric-value-G1").Change("3/(2*s+4)");
        page.Find("#numeric-value-K_p").Change("1");
        Assert.Equal("true", page.Find(".numeric-numbers-fractions").GetAttribute("aria-pressed"));
        Assert.Contains("3/7", page.Find(".numeric-gain").TextContent, StringComparison.Ordinal);
        Assert.Contains("−7/2", page.Find(".numeric-poles").TextContent, StringComparison.Ordinal);

        page.Find(".numeric-numbers-decimals").Click();

        Assert.Equal("true", page.Find(".numeric-numbers-decimals").GetAttribute("aria-pressed"));
        Assert.Contains("0,429", page.Find(".numeric-gain").TextContent, StringComparison.Ordinal);
        Assert.Contains("−3,5", page.Find(".numeric-poles").TextContent, StringComparison.Ordinal);
        page.Find(".numeric-numbers-fractions").Click();
        Assert.Contains("3/7", page.Find(".numeric-gain").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void TabIsListedAfterTheEquations()
    {
        IRenderedComponent<EditorPage> page = OpenNumericTab("12-regulator-p.blok");

        Assert.Equal("Liczbowo", page.FindAll(".solution-tab").Last().TextContent);
        Assert.Equal("true", page.Find(".solution-tab[data-tab=\"Numeric\"]").GetAttribute("aria-selected"));
    }
}
