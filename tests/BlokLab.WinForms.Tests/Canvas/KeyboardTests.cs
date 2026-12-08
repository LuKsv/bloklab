using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Controls;
using Orientation = BlokLab.Engine.Diagrams.Orientation;

namespace BlokLab.WinForms.Tests.Canvas;

/// <summary>Keyboard shortcuts, undo and the clipboard (WIN-009): the same registry and keys as the website.</summary>
public class KeyboardTests
{
    private static (EditorState Editor, DiagramCanvas Canvas, List<string> Notices) Create(string? script = null)
    {
        var editor = new EditorState(Ui.EditorTexts);
        var canvas = new DiagramCanvas(editor) { Size = new Size(800, 600) };
        if (script is not null)
        {
            editor.Load(AutoLayout.Arrange(BlokScriptParser.Parse(script)), "test");
        }

        canvas.FitToView();
        var notices = new List<string>();
        canvas.Notice += (_, message) => notices.Add(message);
        return (editor, canvas, notices);
    }

    private static Element Named(EditorState editor, string name) => editor.Diagram.Elements.Single(e => e.Name == name);

    [Theory]
    [InlineData(Keys.Z, false, "z")]
    [InlineData(Keys.Y, false, "y")]
    [InlineData(Keys.D0, false, "0")]
    [InlineData(Keys.NumPad0, false, "0")]
    [InlineData(Keys.Enter, false, "Enter")]
    [InlineData(Keys.Escape, false, "Escape")]
    [InlineData(Keys.Left, false, "ArrowLeft")]
    [InlineData(Keys.Down, false, "ArrowDown")]
    [InlineData(Keys.Back, false, "Backspace")]
    [InlineData(Keys.OemQuestion, true, "?")]
    [InlineData(Keys.Control | Keys.Shift | Keys.Z, true, "z")]
    public void KeyNames_MatchTheBrowserKeyNames(Keys key, bool shift, string expected)
    {
        Assert.Equal(expected, KeyNames.Of(key, shift));
    }

    [Fact]
    public void KeyNames_KeyWithoutName_IsNull()
    {
        Assert.Null(KeyNames.Of(Keys.F5));
    }

    [Fact]
    public void Window_CtrlZ_CtrlY_CtrlShiftZ_UndoAndRedo_ButNotInATextField()
    {
        using var form = new MainForm();
        form.OpenExample("01-pojedyncza-petla.blok");
        string id = Named(form.Editor, "G1").Id;
        form.Editor.SetSelection([id]);
        form.Editor.MoveSelectionBy(new GridPoint(1, 0));
        GridPoint moved = Named(form.Editor, "G1").Position;

        Assert.False(form.HandleShortcut(Keys.Control | Keys.Z, isTextInput: true));
        Assert.Equal(moved, Named(form.Editor, "G1").Position);

        Assert.True(form.HandleShortcut(Keys.Control | Keys.Z, isTextInput: false));
        Assert.NotEqual(moved, Named(form.Editor, "G1").Position);
        Assert.True(form.HandleShortcut(Keys.Control | Keys.Y, isTextInput: false));
        Assert.Equal(moved, Named(form.Editor, "G1").Position);
        Assert.True(form.HandleShortcut(Keys.Control | Keys.Z, isTextInput: false));
        Assert.True(form.HandleShortcut(Keys.Control | Keys.Shift | Keys.Z, isTextInput: false));
        Assert.Equal(moved, Named(form.Editor, "G1").Position);
        Assert.False(form.HandleShortcut(Keys.Z, isTextInput: false));
    }

    [Fact]
    public void Window_CtrlEnter_SolvesOnlyACompleteDiagram()
    {
        using var form = new MainForm();
        int solved = 0;
        form.SolveRequested += (_, _) => solved++;

        form.HandleShortcut(Keys.Control | Keys.Enter, isTextInput: false);
        Assert.Equal(0, solved);

        form.OpenExample("01-pojedyncza-petla.blok");
        Assert.True(form.HandleShortcut(Keys.Control | Keys.Enter, isTextInput: false));
        Assert.Equal(1, solved);
    }

    [Fact]
    public void Window_ShortcutHelp_ListsTheWebsiteShortcuts()
    {
        using var form = new MainForm();
        string[] keys = [.. form.Shortcuts.Help.Select(line => line.Keys)];

        Assert.Contains("Ctrl+Z", keys);
        Assert.Contains("Ctrl+Y / Ctrl+Shift+Z", keys);
        Assert.Contains("Ctrl+Enter", keys);
        foreach (string expected in new[] { "U", "G", "S", "Y", "H", "Enter", "Tab", "Ctrl+C", "Ctrl+V", "Ctrl+D", "Ctrl+I", "Ctrl+0", "Esc" })
        {
            Assert.Contains(expected, keys);
        }
    }

    [Fact]
    public void Canvas_ChainBuiltWithKeysOnly_IsSolvable()
    {
        (EditorState editor, DiagramCanvas canvas, List<string> notices) = Create();

        canvas.PressKey(Keys.U);
        canvas.PressKey(Keys.G);
        canvas.PressKey(Keys.G);
        canvas.PressKey(Keys.Y);

        Assert.Empty(notices);
        Assert.Equal(["U", "G1", "G2", "Y"], editor.Diagram.Elements.Select(e => e.Name));
        Assert.Equal(3, editor.Diagram.Wires.Length);
        Assert.Equal(
            BlokLab.Algebra.Parsing.ExprParser.Parse("G1*G2").Value!.ToRationalFunction(),
            MasonSolver.Solve(editor.Diagram, "U", "Y").Result);
    }

    [Fact]
    public void Canvas_EnterEditsSelectedBlock_TabSelectsNext_ArrowsMove()
    {
        (EditorState editor, DiagramCanvas canvas, _) = Create("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n");

        canvas.PressKey(Keys.Tab);
        Assert.Single(editor.Selection);
        while (!editor.Selection.Contains(Named(editor, "G1").Id))
        {
            canvas.PressKey(Keys.Tab);
        }

        canvas.PressKey(Keys.Enter);
        Assert.Equal(Named(editor, "G1").Id, canvas.BlockEdit?.BlockId);
        canvas.CloseBlockEdit();

        GridPoint start = Named(editor, "G1").Position;
        canvas.PressKey(Keys.Right);
        canvas.PressKey(Keys.Shift | Keys.Down);
        Assert.Equal(new GridPoint(start.X + 1, start.Y + 5), Named(editor, "G1").Position);

        canvas.PressKey(Keys.Control | Keys.I);
        Assert.Equal(Orientation.Left, ((BlockElement)Named(editor, "G1")).Orientation);

        canvas.PressKey(Keys.Delete);
        Assert.DoesNotContain(editor.Diagram.Elements, e => e.Name == "G1");
    }

    [Fact]
    public void Canvas_CopyPasteAndDuplicate_UseTheClipboard()
    {
        (EditorState editor, DiagramCanvas canvas, List<string> notices) = Create("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\nG1 = 1/(s+1)\n");
        string? clipboard = null;
        canvas.CopyText = text =>
        {
            clipboard = text;
            return true;
        };
        canvas.ReadText = () => clipboard;
        editor.SetSelection([Named(editor, "G1").Id]);

        canvas.PressKey(Keys.Control | Keys.C);
        Assert.NotNull(clipboard);
        canvas.PressKey(Keys.Control | Keys.V);
        Assert.Contains(editor.Diagram.Elements, e => e.Name == "G2");

        canvas.PressKey(Keys.Control | Keys.D);
        Assert.Contains(editor.Diagram.Elements, e => e.Name == "G3");
        Assert.Empty(notices);
    }

    [Fact]
    public void Canvas_PasteFromEmptyClipboard_ExplainsWhatToDo()
    {
        (EditorState editor, DiagramCanvas canvas, List<string> notices) = Create("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n");
        canvas.ReadText = () => null;
        Diagram before = editor.Diagram;

        canvas.PressKey(Keys.Control | Keys.V);

        Assert.Same(before, editor.Diagram);
        Assert.Equal([Ui.ClipboardEmptyWindows], notices);
    }

    [Fact]
    public void Canvas_FeedbackKeyWithoutSelection_ExplainsWhatToSelect()
    {
        (_, DiagramCanvas canvas, List<string> notices) = Create("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n");

        canvas.PressKey(Keys.H);

        Assert.Equal([Ui.EditorQuickFeedbackSelectionError], notices);
    }

    [Fact]
    public void Canvas_CtrlPlusMinusZero_ZoomAndFit()
    {
        (_, DiagramCanvas canvas, _) = Create("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n");
        double fitted = canvas.View.Transform.Scale;

        canvas.PressKey(Keys.Control | Keys.Oemplus);
        Assert.True(canvas.View.Transform.Scale > fitted);
        canvas.PressKey(Keys.Control | Keys.OemMinus);
        canvas.PressKey(Keys.Control | Keys.OemMinus);
        Assert.True(canvas.View.Transform.Scale < fitted);
        canvas.PressKey(Keys.Control | Keys.D0);
        Assert.Equal(fitted, canvas.View.Transform.Scale, 6);
    }
}
