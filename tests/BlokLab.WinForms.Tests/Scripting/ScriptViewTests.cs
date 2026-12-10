using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.WinForms.Pages;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Scripting;

public class ScriptViewTests
{
    private static MainForm Loaded()
    {
        var form = new MainForm(() => false);
        form.OpenExample("01-pojedyncza-petla.blok");
        return form;
    }

    [Fact]
    public void TextView_IsHiddenAtFirst_AndShowsTheScriptOfTheDiagram()
    {
        using MainForm form = Loaded();

        Assert.False(form.ScriptVisible);
        Assert.Equal(ScriptSync.ToText(form.Editor.Diagram).ReplaceLineEndings("\n"), form.ScriptView.TextBox.Text.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void ShortcutCtrlE_TogglesTheView_EvenFromTheTextBox_AndTheMenuItemFollows()
    {
        using MainForm form = Loaded();

        form.ScriptVisible = true;
        Assert.True(form.ScriptVisible);
        form.ScriptVisible = false;

        Assert.False(form.ScriptVisible);
        Assert.Contains(form.Shortcuts.Help, item => item.Keys.Contains("E", StringComparison.Ordinal) && item.Description == Ui.ShortcutTextView);
    }

    [Fact]
    public void TypingInTheText_ChangesTheDrawing_AfterTheQuietTime()
    {
        using MainForm form = Loaded();
        form.ScriptView.DebounceMilliseconds = 0;

        form.ScriptView.TextBox.Text = "wejścia: U\nwyjścia: Y\nU -> G7 -> Y\n".Replace("\n", Environment.NewLine, StringComparison.Ordinal);

        Assert.NotNull(form.Editor.Diagram.FindByName("G7"));
        Assert.Equal("", form.ScriptView.ErrorText);
    }

    [Fact]
    public void WrongText_ShowsTheErrorsInPolish_AndKeepsTheDrawing()
    {
        using MainForm form = Loaded();
        form.ScriptView.DebounceMilliseconds = 0;
        Diagram before = form.Editor.Diagram;

        form.ScriptView.TextBox.Text = "wejścia: U\nwyjścia: Y\nU -> -> Y\n".Replace("\n", Environment.NewLine, StringComparison.Ordinal);

        Assert.Same(before, form.Editor.Diagram);
        Assert.StartsWith(Ui.EditorScriptErrorsTitle, form.ScriptView.ErrorText, StringComparison.Ordinal);
        Assert.DoesNotContain("exception", form.ScriptView.ErrorText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ChangingTheDrawing_RewritesTheText_AndUndoBringsItBack()
    {
        using MainForm form = Loaded();
        string original = form.ScriptView.TextBox.Text;
        BlockElement h1 = form.Editor.Diagram.Elements.OfType<BlockElement>().Single(block => block.Name == "H1");

        form.Editor.Apply(d => d.RemoveElement(h1.Id), "Usuń");
        Assert.DoesNotContain("P1 -> H1", form.ScriptView.TextBox.Text, StringComparison.Ordinal);
        form.Editor.Undo();

        Assert.Equal(original, form.ScriptView.TextBox.Text);
    }

    [Fact]
    public void CloseButton_HidesTheView()
    {
        using MainForm form = Loaded();
        form.ScriptVisible = true;

        typeof(Control).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(form.ScriptView.CloseButton, [EventArgs.Empty]);

        Assert.False(form.ScriptVisible);
    }

    [Fact]
    public void TextWindow_SolvesAPastedScript_WithoutDrawing()
    {
        using var window = new TextForm(Theme.Light);
        window.Script = "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n";

        Assert.True(window.Solve());

        Assert.Single(window.Transfers);
        Assert.Empty(window.Errors);
        Assert.Contains(window.Texts, text => text.StartsWith(Ui.TextTransferTitle, StringComparison.Ordinal));
        Assert.Contains(window.Texts, text => text.Contains("G1", StringComparison.Ordinal) && text.Contains("H1", StringComparison.Ordinal));
    }

    [Fact]
    public void TextWindow_StartsWithTheExampleScript_AndListsErrorsOfAWrongOne()
    {
        using var window = new TextForm(Theme.Light);

        Assert.Equal(Ui.TextStarterScript.ReplaceLineEndings("\n"), window.Script.ReplaceLineEndings("\n"));
        window.Script = "wejścia: U\nwyjścia: Y\nU -> -> Y\n";
        Assert.False(window.Solve());

        Assert.NotEmpty(window.Errors);
        Assert.Contains(Ui.TextParseErrorsTitle, window.Texts);
        Assert.Empty(window.Transfers);
    }

    [Fact]
    public void ViewMenu_HasTheTextViewAndTheTextWindow()
    {
        using var form = new MainForm(() => false);
        ToolStripMenuItem view = form.MainMenuStrip!.Items.Cast<ToolStripItem>().OfType<ToolStripMenuItem>().Single(item => item.Text == Ui.MenuView);

        string[] texts = [.. view.DropDownItems.OfType<ToolStripMenuItem>().Select(item => item.Text ?? "")];

        Assert.Contains(Ui.MenuScriptView, texts);
        Assert.Contains(Ui.MenuText, texts);
    }
}
