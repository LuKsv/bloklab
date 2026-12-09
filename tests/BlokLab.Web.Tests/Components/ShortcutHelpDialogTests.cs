using BlokLab.Editing;
using BlokLab.Web.Components.Help;
using BlokLab.Web.Layout;
using BlokLab.Web.Pages;
using BlokLab.Web.Services;
using BlokLab.Web.State;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Components;

public class ShortcutHelpDialogTests : BunitContext
{
    public ShortcutHelpDialogTests()
    {
        Services.AddScoped<BrowserApi>();
        Services.AddSingleton(Ui.EditorTexts);
        Services.AddScoped<EditorState>();
        Services.AddScoped<SolutionState>();
        Services.AddScoped<StepPlayback>();
        Services.AddScoped<LearningMode>();
        Services.AddScoped<Shortcuts>();
        Services.AddScoped<NotificationCenter>();
        var module = JSInterop.SetupModule("./js/interop.js");
        module.Setup<string?>("getStorageItem", _ => true).SetResult(null);
        module.Setup<ElementSize>("getElementSize", _ => true).SetResult(new ElementSize(800, 600));
        module.SetupVoid("setStorageItem", _ => true).SetVoidResult();
        module.SetupVoid("registerShortcuts", _ => true).SetVoidResult();
        module.SetupVoid("unregisterShortcuts", _ => true).SetVoidResult();
        JSInterop.SetupVoid("Blazor._internal.domWrapper.focus", _ => true).SetVoidResult();
    }

    [Fact]
    public void Hidden_RendersNothing()
    {
        IRenderedComponent<ShortcutHelpDialog> dialog = Render<ShortcutHelpDialog>(parameters => parameters.Add(p => p.Visible, false));

        Assert.Empty(dialog.FindAll("[role=dialog]"));
    }

    [Fact]
    public void Visible_ListsRegistryGroupedAndClosesOnEscape()
    {
        Shortcuts shortcuts = Services.GetRequiredService<Shortcuts>();
        shortcuts.Register("undo", "z", Ui.ShortcutUndo, () => { }, requiresControlOrMeta: true);
        shortcuts.Describe("add-sum", "S", Ui.ShortcutAddSum, ShortcutGroup.Elements);
        int closed = 0;

        IRenderedComponent<ShortcutHelpDialog> dialog = Render<ShortcutHelpDialog>(parameters => parameters
            .Add(p => p.Visible, true)
            .Add(p => p.OnClose, () => closed++));

        var section = dialog.Find("[role=dialog]");
        Assert.Equal("true", section.GetAttribute("aria-modal"));
        Assert.Equal(Ui.ShortcutHelpTitle, dialog.Find("#shortcut-help-title").TextContent);
        string[] captions = [.. dialog.FindAll("caption").Select(caption => caption.TextContent)];
        Assert.Equal([Ui.ShortcutGroupElements, Ui.ShortcutGroupEditing], captions);
        Assert.Equal(["S", "Ctrl+Z"], dialog.FindAll("tbody kbd").Select(key => key.TextContent));

        section.KeyDown("Escape");
        Assert.Equal(1, closed);
    }

    [Fact]
    public void Layout_QuestionMarkAndButtonOpenHelpWithEditorShortcuts()
    {
        IRenderedComponent<MainLayout> layout = Render<MainLayout>(parameters => parameters
            .Add(p => p.Body, (RenderFragment)(builder =>
            {
                builder.OpenComponent<EditorPage>(0);
                builder.CloseComponent();
            })));
        Shortcuts shortcuts = Services.GetRequiredService<Shortcuts>();

        layout.InvokeAsync(() => shortcuts.OnKeyDown("?", ctrlKey: false, metaKey: false, shiftKey: true, isTextInput: false));

        layout.WaitForAssertion(() => Assert.Single(layout.FindAll("[role=dialog]")));
        string text = layout.Find("[role=dialog]").TextContent;
        Assert.Contains(Ui.ShortcutAddInput, text, StringComparison.Ordinal);
        Assert.Contains(Ui.ShortcutTextView, text, StringComparison.Ordinal);
        Assert.Contains("Ctrl+Y / Ctrl+Shift+Z", text, StringComparison.Ordinal);
        Assert.Contains(Ui.ShortcutGroupHelp, text, StringComparison.Ordinal);

        layout.Find(".shortcut-help-close").Click();
        Assert.Empty(layout.FindAll("[role=dialog]"));

        layout.Find(".shortcut-help-button").Click();
        Assert.Single(layout.FindAll("[role=dialog]"));
    }
}
