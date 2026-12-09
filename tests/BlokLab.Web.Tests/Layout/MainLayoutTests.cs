using BlokLab.Editing;
using BlokLab.Web.Layout;
using BlokLab.Web.Services;
using BlokLab.Web.State;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Components;
using AngleSharp.Dom;

namespace BlokLab.Web.Tests.Layout;

public class MainLayoutTests : BunitContext
{
    public MainLayoutTests()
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

    [Fact]
    public void HistoryButtons_ReflectDescriptionsAndUndoRedoState()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        IRenderedComponent<MainLayout> layout = RenderWithBody("Treść");
        IElement undo = layout.Find(".history-button[aria-label='Cofnij']");
        IElement redo = layout.Find(".history-button[aria-label='Ponów']");

        Assert.True(undo.HasAttribute("disabled"));
        Assert.True(redo.HasAttribute("disabled"));
        editor.Apply(diagram => diagram.WithTitle("Tytuł"), "Zmień tytuł");

        Assert.False(undo.HasAttribute("disabled"));
        Assert.Equal("Cofnij: Zmień tytuł (Ctrl+Z)", undo.GetAttribute("title"));
        undo.Click();
        Assert.Equal(string.Empty, editor.Diagram.Title);
        Assert.True(undo.HasAttribute("disabled"));
        Assert.False(redo.HasAttribute("disabled"));
        Assert.Equal("Ponów: Zmień tytuł (Ctrl+Y lub Ctrl+Shift+Z)", redo.GetAttribute("title"));
        redo.Click();
        Assert.Equal("Tytuł", editor.Diagram.Title);
    }

    [Fact]
    public void HistoryShortcuts_SupportCtrlZCtrlYAndCtrlShiftZ()
    {
        EditorState editor = Services.GetRequiredService<EditorState>();
        IRenderedComponent<MainLayout> _ = RenderWithBody("Treść");
        Shortcuts shortcuts = Services.GetRequiredService<Shortcuts>();
        editor.Apply(diagram => diagram.WithTitle("Tytuł"), "Zmień tytuł");

        Assert.True(shortcuts.OnKeyDown("z", ctrlKey: true, metaKey: false, shiftKey: false, isTextInput: false));
        Assert.Equal(string.Empty, editor.Diagram.Title);
        Assert.True(shortcuts.OnKeyDown("z", ctrlKey: true, metaKey: false, shiftKey: true, isTextInput: false));
        Assert.Equal("Tytuł", editor.Diagram.Title);
        Assert.True(shortcuts.OnKeyDown("z", ctrlKey: true, metaKey: false, shiftKey: false, isTextInput: false));
        Assert.True(shortcuts.OnKeyDown("y", ctrlKey: true, metaKey: false, shiftKey: false, isTextInput: false));
        Assert.Equal("Tytuł", editor.Diagram.Title);
    }
}
