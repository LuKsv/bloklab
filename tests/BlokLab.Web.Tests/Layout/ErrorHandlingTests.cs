using BlokLab.Editing;
using BlokLab.Web.Layout;
using BlokLab.Web.Services;
using BlokLab.Web.State;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Layout;

public class ErrorHandlingTests : BunitContext
{
    private const string FailureMessage = "Testowa awaria strony";

    public ErrorHandlingTests()
    {
        Services.AddScoped<BrowserApi>();
        Services.AddSingleton(Ui.EditorTexts);
        Services.AddScoped<EditorState>();
        Services.AddScoped<SolutionState>();
        Services.AddScoped<StepPlayback>();
        Services.AddScoped<LearningMode>();
        Services.AddScoped<Shortcuts>();
        Services.AddScoped<NotificationCenter>();
        var Module = JSInterop.SetupModule("./js/interop.js");
        Module.SetupVoid("registerShortcuts", _ => true).SetVoidResult();
        Module.SetupVoid("unregisterShortcuts", _ => true).SetVoidResult();
    }

    // Shared switch: while Failing is true, the page throws when it renders.
    private sealed class FailureSwitch
    {
        public bool Failing { get; set; } = true;
    }

    private sealed class FailingPage : ComponentBase
    {
        [Parameter]
        public FailureSwitch Switch { get; set; } = default!;

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            if (Switch.Failing)
            {
                throw new InvalidOperationException(FailureMessage);
            }

            builder.AddMarkupContent(0, "<p class=\"page\">Strona działa</p>");
        }
    }

    private IRenderedComponent<MainLayout> RenderPage(FailureSwitch failure) =>
        Render<MainLayout>(p => p.Add(l => l.Body, (RenderFragment)(b =>
        {
            b.OpenComponent<FailingPage>(0);
            b.AddComponentParameter(1, nameof(FailingPage.Switch), failure);
            b.CloseComponent();
        })));

    [Fact]
    public void PageThrows_ShowsFriendlyMessageInsteadOfPage()
    {
        IRenderedComponent<MainLayout> layout = RenderPage(new FailureSwitch());

        var panel = layout.Find("main .error-panel");
        Assert.Equal("alert", panel.GetAttribute("role"));
        Assert.Equal(Ui.ErrorTitle, panel.QuerySelector("h1")!.TextContent);
        Assert.Equal(Ui.ErrorRetry, panel.QuerySelector("button")!.TextContent);
        Assert.Empty(layout.FindAll("p.page"));
    }

    [Fact]
    public void PageThrows_TopBarAndFooterStay()
    {
        IRenderedComponent<MainLayout> layout = RenderPage(new FailureSwitch());

        Assert.Single(layout.FindAll("header.topbar"));
        Assert.Single(layout.FindAll("footer.footer"));
    }

    [Fact]
    public void PageThrows_DetailsToCopyContainTheError()
    {
        IRenderedComponent<MainLayout> layout = RenderPage(new FailureSwitch());

        var details = layout.Find(".error-details textarea");
        Assert.True(details.HasAttribute("readonly"));
        Assert.Equal(Ui.ErrorDetailsLabel, details.GetAttribute("aria-label"));
        Assert.Contains(FailureMessage, details.TextContent, StringComparison.Ordinal);
        Assert.Contains(nameof(InvalidOperationException), details.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Retry_AfterTheCauseIsGone_ShowsThePageAgain()
    {
        var failure = new FailureSwitch();
        IRenderedComponent<MainLayout> layout = RenderPage(failure);

        failure.Failing = false;
        layout.Find(".error-panel button").Click();

        Assert.Equal("Strona działa", layout.Find("p.page").TextContent);
        Assert.Empty(layout.FindAll(".error-panel"));
    }

    [Fact]
    public void Retry_WhileStillFailing_ShowsTheMessageAgain()
    {
        IRenderedComponent<MainLayout> layout = RenderPage(new FailureSwitch());

        layout.Find(".error-panel button").Click();

        Assert.Single(layout.FindAll(".error-panel"));
    }

    [Fact]
    public void NavigationToAnotherPage_AfterError_ShowsTheNewPage()
    {
        IRenderedComponent<MainLayout> layout = RenderPage(new FailureSwitch());

        layout.Render(p => p.Add(l => l.Body, (RenderFragment)(b => b.AddMarkupContent(0, "<p class=\"other\">Inna strona</p>"))));

        Assert.Equal("Inna strona", layout.Find("p.other").TextContent);
        Assert.Empty(layout.FindAll(".error-panel"));
    }

    [Fact]
    public void ReportLink_OpensNewIssue()
    {
        IRenderedComponent<MainLayout> layout = RenderPage(new FailureSwitch());

        var link = layout.Find(".error-actions a");
        Assert.Equal(Ui.IssuesUrl, link.GetAttribute("href"));
        Assert.Equal("noopener", link.GetAttribute("rel"));
    }
}
