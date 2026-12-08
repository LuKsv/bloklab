using BlokLab.Editing;

namespace BlokLab.Editing.Tests;

public sealed class ShortcutsTests
{
    [Fact]
    public void OnKeyDown_CtrlOrMetaAndShift_MatchesRegisteredAction()
    {
        ShortcutRegistry shortcuts = new();
        int calls = 0;
        shortcuts.Register("redo", "Z", "Ponów", () => calls++, requiresControlOrMeta: true, requiresShift: true);

        Assert.True(shortcuts.Dispatch("z", ctrlKey: false, metaKey: true, shiftKey: true, isTextInput: false));
        Assert.Equal(1, calls);
        Assert.Equal("Ponów", Assert.Single(shortcuts.Actions).Description);
    }

    [Fact]
    public void OnKeyDown_DoesNotDispatchInTextFieldsOrForDifferentModifiers()
    {
        ShortcutRegistry shortcuts = new();
        int calls = 0;
        shortcuts.Register("undo", "Z", "Cofnij", () => calls++, requiresControlOrMeta: true);

        Assert.False(shortcuts.Dispatch("z", ctrlKey: true, metaKey: false, shiftKey: false, isTextInput: true));
        Assert.False(shortcuts.Dispatch("z", ctrlKey: false, metaKey: false, shiftKey: false, isTextInput: false));
        Assert.False(shortcuts.Dispatch("z", ctrlKey: true, metaKey: false, shiftKey: true, isTextInput: false));
        Assert.Equal(0, calls);
    }

    [Fact]
    public void Register_RejectsDuplicateKeyCombinations()
    {
        ShortcutRegistry shortcuts = new();
        shortcuts.Register("undo", "Z", "Cofnij", () => { }, requiresControlOrMeta: true);

        ArgumentException exception = Assert.Throws<ArgumentException>(() =>
            shortcuts.Register("other", "z", "Inna akcja", () => { }, requiresControlOrMeta: true));

        Assert.Contains("Ten skrót klawiszowy jest już przypisany", exception.Message, StringComparison.Ordinal);
    }
}
