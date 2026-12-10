using BlokLab.Editing;
using BlokLab.Web.Pages;
using BlokLab.Web.Services;
using BlokLab.Web.State;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Pages;

public sealed class SolutionPdfTests : BunitContext
{
    private readonly Bunit.BunitJSModuleInterop _module;

    public SolutionPdfTests()
    {
        Services.AddScoped<BrowserApi>();
        Services.AddSingleton(Ui.EditorTexts);
        Services.AddScoped<EditorState>();
        Services.AddScoped<SolutionState>();
        Services.AddScoped<StepPlayback>();
        Services.AddScoped<LearningMode>();
        Services.AddScoped<NotificationCenter>();
        Services.AddScoped<Shortcuts>();
        Services.AddSingleton<ExampleLibrary>();
        _module = JSInterop.SetupModule("./js/interop.js");
        _module.Setup<string?>("getStorageItem", _ => true).SetResult(null);
        _module.Setup<ElementSize>("getElementSize", _ => true).SetResult(new ElementSize(800, 600));
        _module.SetupVoid("setStorageItem", _ => true).SetVoidResult();
        _module.SetupVoid("registerShortcuts", _ => true).SetVoidResult();
        _module.SetupVoid("unregisterShortcuts", _ => true).SetVoidResult();
        _module.Setup<bool>("printElement", _ => true).SetResult(true);
    }

    private IRenderedComponent<EditorPage> Open()
    {
        Services.GetRequiredService<EditorState>().Load(Services.GetRequiredService<ExampleLibrary>().Load("01-pojedyncza-petla.blok"), "test");
        return Render<EditorPage>();
    }

    [Fact]
    public void Solve_PrintsTheSolutionWithAllMethods_ByDefault()
    {
        IRenderedComponent<EditorPage> page = Open();

        page.Find(".editor-solve").Click();

        page.WaitForAssertion(() => _module.VerifyInvoke("printElement"));
        page.WaitForAssertion(() => Assert.Empty(page.FindAll(".print-source")));
    }

    [Fact]
    public void Solve_WithAutoPdfOff_DoesNotPrintAgain()
    {
        IRenderedComponent<EditorPage> page = Open();
        page.Find(".editor-solve").Click();
        page.WaitForAssertion(() => Assert.Single(_module.Invocations["printElement"]));
        page.Find(".pdf-auto").Change(false);

        page.Find(".editor-solve").Click();

        Assert.Single(_module.Invocations["printElement"]);
    }

    [Fact]
    public void PdfButton_PrintsOnDemand()
    {
        IRenderedComponent<EditorPage> page = Open();
        page.Find(".editor-solve").Click();
        page.WaitForAssertion(() => Assert.Single(_module.Invocations["printElement"]));

        page.Find(".pdf-button").Click();

        page.WaitForAssertion(() => Assert.Equal(2, _module.Invocations["printElement"].Count));
    }
}
