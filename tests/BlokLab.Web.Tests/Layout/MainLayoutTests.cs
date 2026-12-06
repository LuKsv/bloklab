using BlokLab.Web.Layout;
using BlokLab.Web.Services;
using BlokLab.Web.State;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Components;

namespace BlokLab.Web.Tests.Layout;

public class MainLayoutTests : BunitContext
{
    public MainLayoutTests()
    {
        Services.AddScoped<BrowserApi>();
        Services.AddScoped<EditorState>();
        Services.AddScoped<Shortcuts>();
        Services.AddScoped<NotificationCenter>();
        var Module = JSInterop.SetupModule("./js/interop.js");
        Module.SetupVoid("registerShortcuts", _ => true).SetVoidResult();
        Module.SetupVoid("unregisterShortcuts", _ => true).SetVoidResult();
    }

    private IRenderedComponent<MainLayout> RenderWithBody(string text) =>
        Render<MainLayout>(parameters => parameters.Add(p => p.Body, (RenderFragment)(builder => builder.AddContent(0, text))));

    [Fact]
    public void Render_TopBar_ShowsAppNameLinkingHome()
    {
        IRenderedComponent<MainLayout> layout = RenderWithBody("Treść");

        var brand = layout.Find("header.topbar a.brand");
        Assert.Equal(Ui.AppName, brand.QuerySelector(".brand-name")!.TextContent);
        Assert.Equal("", brand.GetAttribute("href"));
        Assert.Equal(Ui.HomeLinkLabel, brand.GetAttribute("aria-label"));
    }

    [Fact]
    public void Render_TopBar_HasLabelledMainMenu()
    {
        IRenderedComponent<MainLayout> layout = RenderWithBody("Treść");

        Assert.Equal(Ui.MainMenuLabel, layout.Find("header.topbar nav").GetAttribute("aria-label"));
    }

    [Fact]
    public void Render_TopBarMenu_LinksToExpressionPage()
    {
        IRenderedComponent<MainLayout> layout = RenderWithBody("Treść");

        var link = layout.Find("header.topbar nav a[href=wyrazenie]");
        Assert.Equal("wyrazenie", link.GetAttribute("href"));
        Assert.Equal(Ui.MenuExpression, link.TextContent);
    }

    [Fact]
    public void Render_TopBarMenu_LinksToTextPage()
    {
        IRenderedComponent<MainLayout> layout = RenderWithBody("Treść");

        var link = layout.Find("header.topbar nav a[href=tekst]");
        Assert.Equal(Ui.MenuText, link.TextContent);
    }

    [Fact]
    public void Render_Body_InsideMain()
    {
        IRenderedComponent<MainLayout> layout = RenderWithBody("Treść strony");

        Assert.Equal("Treść strony", layout.Find("main.content").TextContent.Trim());
    }

    [Fact]
    public void Render_Footer_ShowsAppName()
    {
        IRenderedComponent<MainLayout> layout = RenderWithBody("Treść");

        Assert.Contains(Ui.AppName, layout.Find("footer.footer").TextContent, StringComparison.Ordinal);
    }
}
