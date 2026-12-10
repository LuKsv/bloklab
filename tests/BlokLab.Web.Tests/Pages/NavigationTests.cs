using BlokLab.Editing;
using BlokLab.Web.Layout;
using BlokLab.Web.Services;
using BlokLab.Web.State;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Pages;

public sealed class NavigationTests : BunitContext
{
    public NavigationTests()
    {
        Services.AddScoped<BrowserApi>();
        Services.AddSingleton(Ui.EditorTexts);
        Services.AddScoped<EditorState>();
        Services.AddScoped<SolutionState>();
        Services.AddScoped<StepPlayback>();
        Services.AddScoped<LearningMode>();
        Services.AddScoped<Shortcuts>();
        Services.AddScoped<NotificationCenter>();
        Services.AddSingleton<ExampleLibrary>();
        var Module = JSInterop.SetupModule("./js/interop.js");
        Module.SetupVoid("registerShortcuts", _ => true).SetVoidResult();
        Module.SetupVoid("unregisterShortcuts", _ => true).SetVoidResult();
        Module.Setup<ElementSize>("getElementSize", _ => true).SetResult(new ElementSize(800, 600));
        Module.Setup<string?>("getStorageItem", _ => true).SetResult(null);
        Module.SetupVoid("setStorageItem", _ => true).SetVoidResult();
    }

    [Theory]
    [InlineData("", Ui.SectionsHeading)]
    [InlineData("schematy", Ui.EditorHeading)]
    [InlineData("tekst", Ui.TextHeading)]
    [InlineData("wyrazenie", Ui.ExpressionHeading)]
    [InlineData("przyklady", Ui.ExamplesHeading)]
    [InlineData("pomoc", Ui.HelpHeading)]
    [InlineData("o-projekcie", Ui.AboutHeading)]
    public void Navigation_OpensEveryPage(string path, string heading)
    {
        IRenderedComponent<App> app = Render<App>();
        if (path.Length > 0)
        {
            Services.GetRequiredService<NavigationManager>().NavigateTo($"/{path}");
        }

        app.WaitForAssertion(() => Assert.Equal(heading, app.Find("main h1").TextContent));
    }

    [Fact]
    public void NavigationMenu_ContainsEveryRequiredRoute()
    {
        IRenderedComponent<App> app = Render<App>();

        Assert.Equal(
            ["schematy", "pomoc", "o-projekcie", "ustawienia"],
            app.FindAll("nav.topbar-menu a").Select(link => link.GetAttribute("href")));
    }

    [Fact]
    public void Navigation_UnknownPathShowsNotFoundPage()
    {
        IRenderedComponent<App> app = Render<App>();
        Services.GetRequiredService<NavigationManager>().NavigateTo("/brak-strony");

        app.WaitForAssertion(() => Assert.Equal(Ui.NotFoundHeading, app.Find("main h1").TextContent));
    }
}
