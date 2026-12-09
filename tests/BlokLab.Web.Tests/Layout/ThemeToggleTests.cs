using BlokLab.Editing;
using BlokLab.Web.Layout;
using BlokLab.Web.Services;
using BlokLab.Web.State;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Components;

namespace BlokLab.Web.Tests.Layout;

public class ThemeToggleTests : BunitContext
{
    public ThemeToggleTests()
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

    [Fact]
    public void Click_CyclesSystemLightDarkSystem_OnTheAppElement()
    {
        IRenderedComponent<MainLayout> layout =
            Render<MainLayout>(p => p.Add(l => l.Body, (RenderFragment)(b => b.AddContent(0, "x"))));

        string? Theme() => layout.Find("div.app").GetAttribute("data-theme");
        string Label() => layout.Find("button.theme-toggle").TextContent.Trim();

        Assert.Null(Theme());
        Assert.Equal($"{Ui.ThemeLabel}: {Ui.ThemeSystem}", Label());

        layout.Find("button.theme-toggle").Click();
        Assert.Equal("light", Theme());
        Assert.Equal($"{Ui.ThemeLabel}: {Ui.ThemeLight}", Label());

        layout.Find("button.theme-toggle").Click();
        Assert.Equal("dark", Theme());
        Assert.Equal($"{Ui.ThemeLabel}: {Ui.ThemeDark}", Label());

        layout.Find("button.theme-toggle").Click();
        Assert.Null(Theme());
    }

    [Fact]
    public void Button_HasTitleDescribingTheCycle()
    {
        IRenderedComponent<ThemeToggle> toggle = Render<ThemeToggle>();

        Assert.Equal(Ui.ThemeToggleTitle, toggle.Find("button").GetAttribute("title"));
    }
}
