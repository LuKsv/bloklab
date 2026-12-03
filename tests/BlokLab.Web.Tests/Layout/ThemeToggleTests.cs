using BlokLab.Web.Layout;
using Microsoft.AspNetCore.Components;

namespace BlokLab.Web.Tests.Layout;

public class ThemeToggleTests : BunitContext
{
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
