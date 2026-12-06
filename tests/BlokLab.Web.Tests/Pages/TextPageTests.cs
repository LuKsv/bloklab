using BlokLab.Web.Pages;
using BlokLab.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Pages;

public sealed class TextPageTests : BunitContext
{
    public TextPageTests()
    {
        Services.AddScoped<BrowserApi>();
    }

    [Fact]
    public void StarterExample_ResolvesWithMasonAndEquations()
    {
        IRenderedComponent<TextPage> page = Render<TextPage>();

        page.Find("button.text-resolve").Click();

        Assert.Empty(page.FindAll(".text-errors"));
        Assert.Single(page.FindAll(".text-transfer"));
        Assert.Equal(2, page.FindAll(".solution-view").Count);
        Assert.Equal(["Wzór Masona", "Wzory Cramera"], page.FindAll(".solution-method").Select(method => method.TextContent));
        Assert.Contains("Y/U", page.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void Resolve_AllInputOutputPairs_ShowsEachTransferWithBothMethods()
    {
        IRenderedComponent<TextPage> page = Render<TextPage>();
        page.Find("#diagram-script").Input("wejścia: U, Z\nwyjścia: Y, E\nU -> G1 -> Y\nZ -> G2 -> E");

        page.Find("button.text-resolve").Click();

        Assert.Empty(page.FindAll(".text-errors"));
        Assert.Equal(4, page.FindAll(".text-transfer").Count);
        Assert.Equal(8, page.FindAll(".solution-view").Count);
    }

    [Fact]
    public void ParseError_ShowsLineAndColumnAndMarksScriptInvalid()
    {
        IRenderedComponent<TextPage> page = Render<TextPage>();
        page.Find("#diagram-script").Input("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\noczekiwane Y/Q = G1");

        page.Find("button.text-resolve").Click();

        Assert.Contains("Linia 4, kolumna", page.Find(".text-errors").TextContent, StringComparison.Ordinal);
        Assert.Equal("true", page.Find("#diagram-script").GetAttribute("aria-invalid"));
        Assert.Empty(page.FindAll(".text-transfer"));
    }
}
