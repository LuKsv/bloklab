using BlokLab.Editing.Equations;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Formulas;

/// <summary>Copy, cut and paste in the equation field with a clipboard that can be busy: no exception, no stray space.</summary>
public class EquationEditorClipboardTests
{
    private sealed class FakeClipboard
    {
        public string? Text { get; set; }

        public bool Busy { get; set; }

        public int Writes { get; private set; }

        public bool Set(string text)
        {
            Writes++;
            if (Busy)
            {
                return false;
            }

            Text = text;
            return true;
        }

        public string? Get() => Busy ? null : Text;
    }

    private static (EquationEditor Editor, FakeClipboard Clipboard) Editor(string text)
    {
        var clipboard = new FakeClipboard();
        var editor = new EquationEditor { Size = new Size(480, 60) };
        editor.ApplyTheme(Theme.Light);
        editor.CopyToClipboard = clipboard.Set;
        editor.ReadClipboard = clipboard.Get;
        editor.Text = text;
        return (editor, clipboard);
    }

    [Fact]
    public void Copy_GivesTheEquationAsOnPaper()
    {
        (EquationEditor editor, FakeClipboard clipboard) = Editor("x' + x = e^(-t)/2 + t^2 + (t+1)/(s+2)");
        using (editor)
        {
            Assert.True(editor.Copy());
            Assert.Equal("x' + x = (e^(-t))/2 + t^2 + (t+1)/(s+2)", clipboard.Text);
        }
    }

    [Fact]
    public void Copy_OfTheSelection_CopiesOnlyIt()
    {
        (EquationEditor editor, FakeClipboard clipboard) = Editor("x' + x = 1/2");
        using (editor)
        {
            EquationFraction fraction = editor.Document.Root.Items.OfType<EquationFraction>().Single();
            int at = editor.Document.Root.IndexOf(fraction);
            editor.Document.Select(new EquationSelection(editor.Document.Root, at, at + 1));

            Assert.True(editor.Copy());
            Assert.Equal("1/2", clipboard.Text);
        }
    }

    [Fact]
    public void ABusyClipboard_DoesNotThrow_AndSaysSo()
    {
        (EquationEditor editor, FakeClipboard clipboard) = Editor("x' + x = 1");
        using (editor)
        {
            clipboard.Busy = true;
            bool failed = false;
            editor.CopyFailed += (_, _) => failed = true;

            Assert.False(editor.Copy());
            Assert.True(failed);
            editor.Paste();
            Assert.Equal("x' + x = 1", editor.Text);
        }
    }

    [Fact]
    public void AnEmptyField_CopiesNothing()
    {
        (EquationEditor editor, FakeClipboard clipboard) = Editor("");
        using (editor)
        {
            Assert.False(editor.Copy());
            Assert.Equal(0, clipboard.Writes);
        }
    }

    [Fact]
    public void Cut_DeletesTheSelection_AndPasteBringsItBack()
    {
        (EquationEditor editor, FakeClipboard clipboard) = Editor("x' + 4x = 1");
        using (editor)
        {
            editor.Document.Select(new EquationSelection(editor.Document.Root, 5, 7));

            editor.Cut();
            Assert.Equal("4x", clipboard.Text);
            Assert.Equal("x' +  = 1", editor.Text);

            editor.Paste();
            Assert.Equal("x' + 4x = 1", editor.Text);
        }
    }

    [Fact]
    public void Cut_WithoutASelection_DoesNothing()
    {
        (EquationEditor editor, FakeClipboard clipboard) = Editor("x' + 4x = 1");
        using (editor)
        {
            editor.Cut();

            Assert.Equal("x' + 4x = 1", editor.Text);
            Assert.Equal(0, clipboard.Writes);
        }
    }

    [Fact]
    public void TheRightButtonMenu_HasCutCopyPasteSelectAllAndClear()
    {
        (EquationEditor editor, _) = Editor("x' + 4x = 1");
        using (editor)
        {
            Assert.Equal(
                [Ui.EquationMenuCut, Ui.ShortcutCopy, Ui.ShortcutPaste, "", Ui.EquationMenuSelectAll, Ui.EquationMenuClear],
                editor.ContextMenuStrip!.Items.Cast<ToolStripItem>().Select(item => item.Text ?? ""));
            editor.ContextMenuStrip.Items.Cast<ToolStripItem>().Last().PerformClick();
            Assert.True(editor.Document.IsEmpty);
            Assert.True(editor.Document.Undo());
            Assert.Equal("x' + 4x = 1", editor.Text);
        }
    }
}
