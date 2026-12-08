using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Web.Components.Solution;
using BlokLab.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace BlokLab.Web.Tests.Components.Solution;

public class MathViewTests : BunitContext
{
    private const string ModulePath = "./js/interop.js";
    private const string CopyText = "copyText";

    // G1/(1 + G1·H1)
    private static readonly MathNode Feedback = DisplayBuilder.FromRational(new RationalFunction(
        Polynomial.Of(new Symbol("G1")),
        1 + (Polynomial.Of(new Symbol("G1")) * Polynomial.Of(new Symbol("H1")))));

    public MathViewTests()
    {
        Services.AddScoped<BrowserApi>();
    }

    private IRenderedComponent<MathView> RenderView(bool block = false, bool copyable = false) =>
        Render<MathView>(p => p
            .Add(v => v.Node, Feedback)
            .Add(v => v.Block, block)
            .Add(v => v.Copyable, copyable));

    [Fact]
    public void Inline_RendersMathElementInsideSpan()
    {
        IRenderedComponent<MathView> view = RenderView();

        var math = view.Find("span.math-view > math");
        Assert.Null(math.GetAttribute("display"));
        Assert.NotNull(math.QuerySelector("mfrac"));
    }

    [Fact]
    public void Block_RendersDisplayBlockInsideDiv()
    {
        IRenderedComponent<MathView> view = RenderView(block: true);

        var math = view.Find("div.math-view.math-block > math");
        Assert.Equal("block", math.GetAttribute("display"));
    }

    [Fact]
    public void Markup_IsTheMathMLFormatterOutput()
    {
        IRenderedComponent<MathView> view = RenderView();

        view.Find("span.math-view").MarkupMatches($"<span class=\"math-view\">{MathMLFormatter.Format(Feedback)}</span>");
    }

    [Fact]
    public void NotCopyable_NoButtons()
    {
        Assert.Empty(RenderView().FindAll("button"));
    }

    [Fact]
    public void Copyable_ThreeButtonsWithLabels()
    {
        var buttons = RenderView(copyable: true).FindAll(".math-copy button");

        Assert.Equal([Ui.CopyAsText, Ui.CopyAsLatex, Ui.CopyAsMathML], buttons.Select(b => b.TextContent));
    }

    [Fact]
    public void CopyAsText_PutsParsableTextOnClipboard_AndConfirms()
    {
        var Module = JSInterop.SetupModule(ModulePath);
        Module.SetupVoid(CopyText, _ => true).SetVoidResult();
        IRenderedComponent<MathView> view = RenderView(copyable: true);

        view.FindAll(".math-copy button")[0].Click();

        Assert.Equal("G1/(1 + G1*H1)", Module.VerifyInvoke(CopyText).Arguments[0]);
        Assert.Equal(Ui.Copied, view.Find(".math-copy-status").TextContent);
    }

    [Fact]
    public void CopyAsLatex_PutsLatexOnClipboard()
    {
        var Module = JSInterop.SetupModule(ModulePath);
        Module.SetupVoid(CopyText, _ => true).SetVoidResult();
        IRenderedComponent<MathView> view = RenderView(block: true, copyable: true);

        view.FindAll(".math-copy button")[1].Click();

        Assert.Equal(@"\frac{G_{1}}{1 + G_{1} H_{1}}", Module.VerifyInvoke(CopyText).Arguments[0]);
    }

    [Fact]
    public void Copy_RefusedByBrowser_ExplainsWhatToDo()
    {
        var Module = JSInterop.SetupModule(ModulePath);
        Module.SetupVoid(CopyText, _ => true).SetException(new JSException("NotAllowedError"));
        IRenderedComponent<MathView> view = RenderView(copyable: true);

        view.FindAll(".math-copy button")[0].Click();

        Assert.Equal(Ui.CopyFailed, view.Find(".math-copy-status").TextContent);
    }

    [Fact]
    public void Status_IsAnnouncedToScreenReaders()
    {
        Assert.Equal("status", RenderView(copyable: true).Find(".math-copy-status").GetAttribute("role"));
    }
}
