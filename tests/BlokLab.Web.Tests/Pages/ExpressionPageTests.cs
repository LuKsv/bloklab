using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Web.Pages;
using BlokLab.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Pages;

public class ExpressionPageTests : BunitContext
{
    public ExpressionPageTests()
    {
        Services.AddScoped<BrowserApi>();
    }

    private IRenderedComponent<ExpressionPage> Type(string text)
    {
        IRenderedComponent<ExpressionPage> page = Render<ExpressionPage>();
        page.Find("#expression-input").Input(text);
        return page;
    }

    [Fact]
    public void SumOfFractions_ShowsSimplifiedFraction()
    {
        IRenderedComponent<ExpressionPage> page = Type("1/(s+1) + 1/(s+2)");

        // (2s + 3)/(s² + 3s + 2), built independently of the page.
        Polynomial s = Polynomial.Of(Symbol.S);
        MathNode expected = DisplayBuilder.FromRational(new RationalFunction((2 * s) + 3, s.Pow(2) + (3 * s) + 2));
        Assert.Equal("(2s + 3)/(s² + 3s + 2)", UnicodeFormatter.Format(expected));

        var results = page.FindAll(".expression-result");
        Assert.Equal(2, results.Count);
        Assert.Equal(Ui.ExpressionSimplified, results[1].QuerySelector("h2")!.TextContent);
        results[1].QuerySelector("math")!.MarkupMatches(MathMLFormatter.Format(expected, block: true));
        Assert.Empty(page.FindAll(".expression-error"));
    }

    [Fact]
    public void TypedFormula_ShownAsTyped()
    {
        IRenderedComponent<ExpressionPage> page = Type("K/(Ts+1)");

        var asTyped = page.FindAll(".expression-result")[0];
        Assert.Equal(Ui.ExpressionAsTyped, asTyped.QuerySelector("h2")!.TextContent);
        asTyped.QuerySelector("math")!.MarkupMatches(
            MathMLFormatter.Format(DisplayBuilder.FromExpr(BlokLab.Algebra.Parsing.ExprParser.Parse("K/(Ts+1)").Value!), block: true));
    }

    [Fact]
    public void Error_ShowsMessageAndMarksThePlace()
    {
        IRenderedComponent<ExpressionPage> page = Type("1/(s+1))");

        var error = page.Find(".expression-error");
        Assert.Equal("alert", error.GetAttribute("role"));
        Assert.Equal(")", error.QuerySelector("mark")!.TextContent);
        Assert.Equal("1/(s+1))", error.QuerySelector("code")!.TextContent);
        Assert.Equal("true", page.Find("#expression-input").GetAttribute("aria-invalid"));
        Assert.Empty(page.FindAll(".expression-result"));
    }

    [Fact]
    public void UnfinishedFormula_MarksTheEnd()
    {
        IRenderedComponent<ExpressionPage> page = Type("1/(s+");

        Assert.Equal(" ", page.Find(".expression-error mark").TextContent);
    }

    [Fact]
    public void DivisionByZero_ExplainedWithoutMark()
    {
        IRenderedComponent<ExpressionPage> page = Type("1/(s-s)");

        Assert.Contains(Ui.ExpressionDivideByZero, page.Find(".expression-error").TextContent, StringComparison.Ordinal);
        Assert.Empty(page.FindAll(".expression-error mark"));
        Assert.Single(page.FindAll(".expression-result"));
    }

    [Fact]
    public void Empty_ShowsHint()
    {
        IRenderedComponent<ExpressionPage> page = Render<ExpressionPage>();

        Assert.Equal(Ui.ExpressionHint, page.Find(".expression-hint").TextContent);
        Assert.Equal("false", page.Find("#expression-input").GetAttribute("aria-invalid"));
    }

    [Fact]
    public void ExampleChip_FillsTheFieldAndShowsResult()
    {
        IRenderedComponent<ExpressionPage> page = Render<ExpressionPage>();

        page.FindAll(".chip")[1].Click();

        Assert.Equal(Ui.ExpressionExamples[1], page.Find("#expression-input").GetAttribute("value"));
        Assert.Equal(2, page.FindAll(".expression-result").Count);
    }

    [Fact]
    public void Simplified_IsCopyable()
    {
        IRenderedComponent<ExpressionPage> page = Type("1/(s+1)");

        Assert.Empty(page.FindAll(".expression-result")[0].QuerySelectorAll(".math-copy"));
        Assert.Single(page.FindAll(".expression-result")[1].QuerySelectorAll(".math-copy"));
    }
}
