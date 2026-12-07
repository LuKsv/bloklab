using BlokLab.Web.Pages;
using BlokLab.Web.Services;
using BlokLab.Web.State;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Pages;

public sealed class EditorPageTests : BunitContext
{
    private readonly Bunit.BunitJSModuleInterop _module;

    public EditorPageTests()
    {
        Services.AddScoped<BrowserApi>();
        Services.AddScoped<EditorState>();
        Services.AddScoped<NotificationCenter>();
        _module = JSInterop.SetupModule("./js/interop.js");
        _module.Setup<string?>("getStorageItem", _ => true).SetResult(null);
        _module.Setup<ElementSize>("getElementSize", _ => true).SetResult(new ElementSize(800, 600));
        _module.SetupVoid("setStorageItem", _ => true).SetVoidResult();
    }

    [Fact]
    public void Render_ContainsEditorSectionsAndStatusBar()
    {
        IRenderedComponent<EditorPage> page = Render<EditorPage>();

        Assert.Equal(Ui.EditorPaletteLabel, page.Find(".editor-palette h2").TextContent);
        Assert.Equal(Ui.EditorCanvasLabel, page.Find(".diagram-canvas").GetAttribute("aria-label"));
        Assert.Equal(Ui.EditorSolutionLabel, page.Find(".editor-solution h2").TextContent);
        Assert.Contains(Ui.EditorPropertiesLabel, page.Find(".editor-status-bar").TextContent, StringComparison.Ordinal);
        Assert.Contains(Ui.EditorStatusLabel, page.Find(".editor-status-bar").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void SolutionPanel_CanCollapseAndPersistWidth()
    {
        IRenderedComponent<EditorPage> page = Render<EditorPage>();

        page.Find(".solution-toggle").Click();
        Assert.Equal("false", page.Find(".solution-toggle").GetAttribute("aria-expanded"));
        Assert.Contains("solution-collapsed", page.Find(".editor-solution").ClassList);

        page.Find(".solution-toggle").Click();
        page.Find("#solution-width").Input("420");
        Assert.Equal("420", _module.VerifyInvoke("setStorageItem").Arguments[1]);
    }
}
