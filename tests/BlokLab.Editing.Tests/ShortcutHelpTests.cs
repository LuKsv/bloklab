using BlokLab.Editing;

namespace BlokLab.Editing.Tests;

public sealed class ShortcutHelpTests
{
    [Fact]
    public void Help_GroupsInDocumentOrderAndMergesAlternativeKeys()
    {
        ShortcutRegistry shortcuts = new();
        shortcuts.Register("help", "?", "Pomoc skrótów", () => { }, requiresShift: true, group: ShortcutGroup.Help);
        shortcuts.Register("undo", "z", "Cofnij", () => { }, requiresControlOrMeta: true);
        shortcuts.Register("redo", "y", "Ponów", () => { }, requiresControlOrMeta: true);
        shortcuts.Register("redo-shift", "z", "Ponów", () => { }, requiresControlOrMeta: true, requiresShift: true);
        shortcuts.Describe("add-input", "U", "Dodaj wejście", ShortcutGroup.Elements);
        shortcuts.Describe("fit", "Ctrl+0", "Dopasuj widok", ShortcutGroup.View);

        ShortcutHelpItem[] help = [.. shortcuts.Help];

        Assert.Equal(
            [
                new ShortcutHelpItem(ShortcutGroup.Elements, "U", "Dodaj wejście"),
                new ShortcutHelpItem(ShortcutGroup.Editing, "Ctrl+Z", "Cofnij"),
                new ShortcutHelpItem(ShortcutGroup.Editing, "Ctrl+Y / Ctrl+Shift+Z", "Ponów"),
                new ShortcutHelpItem(ShortcutGroup.View, "Ctrl+0", "Dopasuj widok"),
                new ShortcutHelpItem(ShortcutGroup.Help, "?", "Pomoc skrótów"),
            ],
            help);
    }

    [Fact]
    public void Describe_IsListedButNotDispatchedAndCanBeRemoved()
    {
        ShortcutRegistry shortcuts = new();
        shortcuts.Describe("delete", "Delete", "Usuń zaznaczone", ShortcutGroup.Editing);

        Assert.Empty(shortcuts.Actions);
        Assert.False(shortcuts.Dispatch("Delete", ctrlKey: false, metaKey: false, shiftKey: false, isTextInput: false));
        Assert.Single(shortcuts.Help);

        Assert.True(shortcuts.Unregister("delete"));
        Assert.Empty(shortcuts.Help);
    }

    [Fact]
    public void Describe_RejectsIdUsedByRegisteredAction()
    {
        ShortcutRegistry shortcuts = new();
        shortcuts.Register("undo", "z", "Cofnij", () => { }, requiresControlOrMeta: true);

        Assert.Throws<ArgumentException>(() => shortcuts.Describe("undo", "Ctrl+Z", "Cofnij", ShortcutGroup.Editing));
    }

    [Theory]
    [InlineData("z", true, false, "Ctrl+Z")]
    [InlineData("z", true, true, "Ctrl+Shift+Z")]
    [InlineData("?", false, true, "?")]
    [InlineData("Enter", true, false, "Ctrl+Enter")]
    public void Display_FormatsKeyCombination(string key, bool control, bool shift, string expected) =>
        Assert.Equal(expected, ShortcutRegistry.Display(new ShortcutAction("id", key, "opis", control, shift)));
}
