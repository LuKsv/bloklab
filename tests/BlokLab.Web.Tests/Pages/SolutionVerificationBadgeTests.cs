using System.Collections.Immutable;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Web.Pages;
using BlokLab.Web.Services;
using BlokLab.Web.State;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Pages;

public sealed class SolutionVerificationBadgeTests : BunitContext
{
    private readonly Bunit.BunitJSModuleInterop _module;
    private bool _disagree;

    public SolutionVerificationBadgeTests()
    {
        Services.AddScoped<BrowserApi>();
        Services.AddSingleton(Ui.EditorTexts);
        Services.AddScoped<EditorState>();
        Services.AddScoped(provider => new SolutionState(
            provider.GetRequiredService<EditorState>(),
            provider.GetRequiredService<EditorTexts>(),
            diagram => _disagree ? throw new InternalConsistencyException("U", "Y", null, null) : TransferSolutions.SolveAll(diagram)));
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
        _module.SetupVoid("copyText", _ => true).SetVoidResult();
    }

    private IRenderedComponent<EditorPage> SolveExample07()
    {
        Services.GetRequiredService<EditorState>().Load(Services.GetRequiredService<ExampleLibrary>().Load("07-ogata-zazebione.blok"), "Otwórz przykład 07");
        IRenderedComponent<EditorPage> page = Render<EditorPage>();
        page.Find(".editor-solve").Click();
        return page;
    }

    [Fact]
    public void AllThreeMethodsAgree_ShowsTheBadge()
    {
        IRenderedComponent<EditorPage> page = SolveExample07();

        Assert.Equal(Ui.SolutionResultVerifiedThree, page.Find(".solution-verified-note").TextContent);
    }

    [Fact]
    public void Disagreement_ShowsTheProgramErrorAndCopiesTheDiagram()
    {
        _disagree = true;
        IRenderedComponent<EditorPage> page = SolveExample07();

        Assert.Contains("błąd programu", page.Find(".solution-error").TextContent, StringComparison.Ordinal);
        Assert.Empty(page.FindAll(".solution-verified-note"));

        page.Find(".solution-copy-diagram").Click();

        string script = Assert.IsType<string>(_module.VerifyInvoke("copyText").Arguments[0]);
        Assert.Contains("wejścia:", script, StringComparison.Ordinal);
    }
}
