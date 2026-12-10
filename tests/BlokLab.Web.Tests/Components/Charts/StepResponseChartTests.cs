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

public class PoleZeroMapTests : BunitContext
{
    private IRenderedComponent<PoleZeroMap> Show(string transfer) =>
        Render<PoleZeroMap>(p => p.Add(c => c.Roots, BlokLab.Engine.Numeric.PolesAndZeros.Of(BlockValues.Parse(transfer))));

    [Fact]
    public void DrawsPolesAsCrossesAndZerosAsCircles_AtTheirCoordinates()
    {
        IRenderedComponent<PoleZeroMap> map = Show("(s+3)/(s^2 + 2*s + 5)");

        AngleSharp.Dom.IElement[] poles = [.. map.FindAll(".pole-marker")];
        Assert.Equal(2, poles.Length);
        Assert.Equal(["-1", "-1"], poles.Select(p => p.GetAttribute("data-re")!));
        Assert.Equal(["-2", "2"], poles.Select(p => p.GetAttribute("data-im")!).Order());
        AngleSharp.Dom.IElement zero = Assert.Single(map.FindAll(".zero-marker"));
        Assert.Equal("-3", zero.GetAttribute("data-re"));
        Assert.Equal("0", zero.GetAttribute("data-im"));
        Assert.Equal(2, poles[0].QuerySelectorAll("line").Length);
        Assert.Empty(zero.QuerySelectorAll("line"));
    }

    [Fact]
    public void ImaginaryAxisIsHighlighted_WhenZeroIsInRange()
    {
        Assert.Single(Show("1/(s^2 + 4)").FindAll(".pole-zero-imaginary-axis"));
    }

    [Fact]
    public void Hovering_ShowsTheCoordinates_AndLeavingHidesThem()
    {
        IRenderedComponent<PoleZeroMap> map = Show("1/(s^2 + 2*s + 5)");
        Assert.Empty(map.FindAll(".pole-zero-readout"));

        map.FindAll(".pole-marker")[0].PointerEnter();

        string readout = map.Find(".pole-zero-readout").TextContent;
        Assert.Contains("biegun", readout, StringComparison.Ordinal);
        Assert.Contains("−1", readout, StringComparison.Ordinal);
        Assert.Contains("2j", readout, StringComparison.Ordinal);

        map.FindAll(".pole-marker")[0].PointerLeave();
        Assert.Empty(map.FindAll(".pole-zero-readout"));
    }

    [Fact]
    public void RepeatedPole_ShowsItsMultiplicityInTheReadout()
    {
        IRenderedComponent<PoleZeroMap> map = Show("1/(s+1)^3");

        map.Find(".pole-marker").PointerEnter();

        Assert.Contains("(×3)", map.Find(".pole-zero-readout").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void NoPolesOrZeros_StillDrawsTheEmptyPlane()
    {
        IRenderedComponent<PoleZeroMap> map = Show("5");

        Assert.Empty(map.FindAll(".pole-marker"));
        Assert.NotEmpty(map.FindAll(".chart-grid-line"));
    }
}
