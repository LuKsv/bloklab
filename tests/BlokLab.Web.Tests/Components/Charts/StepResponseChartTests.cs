using BlokLab.Engine.Diagrams;
using BlokLab.Web.Components.Charts;

namespace BlokLab.Web.Tests.Components.Charts;

public class StepResponseChartTests : BunitContext
{
    private IRenderedComponent<StepResponseChart> Show(string transfer) =>
        Render<StepResponseChart>(p => p.Add(c => c.Transfer, BlockValues.Parse(transfer)));

    [Fact]
    public void SecondOrder_ShowsTheChartWithMeasuresAndAnnotations()
    {
        IRenderedComponent<StepResponseChart> view = Show("4/(s^2 + 2*s + 4)");

        Assert.Single(view.FindAll("polyline.chart-line"));
        Assert.Equal("1", view.Find(".step-measure-final").TextContent);
        Assert.StartsWith("16,", view.Find(".step-measure-overshoot").TextContent, StringComparison.Ordinal);
        Assert.NotEqual("—", view.Find(".step-measure-rise").TextContent);
        Assert.Contains("y(∞) = 1", view.FindAll(".chart-annotation-label").Select(l => l.TextContent));
        Assert.True(view.FindAll(".chart-annotation").Count >= 2);
    }

    [Fact]
    public void Integrator_ShowsTheChartButExplainsWhyThereAreNoMeasures()
    {
        IRenderedComponent<StepResponseChart> view = Show("1/(s*(s+1))");

        Assert.Single(view.FindAll("polyline.chart-line"));
        Assert.Empty(view.FindAll(".step-measures"));
        Assert.Contains("całkuje", view.Find(".step-measures-unavailable").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Unstable_SaysTheChartWasCutOff()
    {
        IRenderedComponent<StepResponseChart> view = Show("1/(s-1)");

        Assert.Contains("niestabilny", view.Find(".step-response-message").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void ImproperTransfer_ShowsOnlyTheMessage()
    {
        IRenderedComponent<StepResponseChart> view = Show("s^2/(s+1)");

        Assert.Empty(view.FindAll("svg"));
        Assert.Contains("niewłaściwa", view.Find(".step-response-message").TextContent, StringComparison.Ordinal);
    }
}

public class StepResponseModeTests : BunitContext
{
    private IRenderedComponent<StepResponseChart> Show(string transfer) =>
        Render<StepResponseChart>(p => p.Add(c => c.Transfer, BlockValues.Parse(transfer)));

    [Fact]
    public void Toggle_SwitchesBetweenStepAndImpulse_AndDropsTheStepMeasures()
    {
        IRenderedComponent<StepResponseChart> view = Show("1/(s+1)");
        Assert.Equal("true", view.Find(".step-mode-step").GetAttribute("aria-pressed"));
        Assert.NotEmpty(view.FindAll(".step-measures"));
        string step = view.Find("polyline.chart-line").GetAttribute("points")!;

        view.Find(".step-mode-impulse").Click();

        Assert.Equal("true", view.Find(".step-mode-impulse").GetAttribute("aria-pressed"));
        Assert.Equal("Odpowiedź impulsowa", view.Find("section").GetAttribute("aria-label"));
        Assert.Empty(view.FindAll(".step-measures"));
        Assert.NotEqual(step, view.Find("polyline.chart-line").GetAttribute("points"));

        view.Find(".step-mode-step").Click();
        Assert.Equal(step, view.Find("polyline.chart-line").GetAttribute("points"));
    }

    [Fact]
    public void EqualDegrees_ImpulseShowsTheDiracNote()
    {
        IRenderedComponent<StepResponseChart> view = Show("(s+2)/(s+1)");

        view.Find(".step-mode-impulse").Click();

        Assert.Contains("Diraca o wadze 1", view.Find(".step-response-dirac").TextContent, StringComparison.Ordinal);
    }
}
