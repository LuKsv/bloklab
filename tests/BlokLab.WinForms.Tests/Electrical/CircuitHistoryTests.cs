using BlokLab.Editing.Circuits;
using BlokLab.Engine.Electrical;
using BlokLab.WinForms.Electrical;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Electrical;

/// <summary>Undo and redo of the drawing in the window (ELE-011): the keys on the canvas and the menu „Edycja”.</summary>
public class CircuitHistoryTests
{
    private static ElectricalForm Drawn()
    {
        ElectricalForm form = new(Theme.Light);
        form.ScriptText = "e 1 0\r\nR 1 2\r\nC 2 0\r\nwyjście: uC\r\n";
        return form;
    }

    [Fact]
    public void CtrlZ_UndoesTheDeletion_AndCtrlY_RedoesIt()
    {
        using ElectricalForm form = Drawn();
        form.Editor.Select(["R"], []);
        form.Canvas.PressKey(Keys.Delete);
        string deleted = form.ScriptText;

        Assert.True(form.HandleDrawingKey(Keys.Control | Keys.Z));
        Assert.NotNull(form.Editor.Sketch.Find("R"));
        Assert.Contains("R 1 2", form.ScriptText, StringComparison.Ordinal);

        Assert.True(form.HandleDrawingKey(Keys.Control | Keys.Y));
        Assert.Equal(deleted, form.ScriptText);

        form.HandleDrawingKey(Keys.Control | Keys.Z);
        Assert.True(form.HandleDrawingKey(Keys.Control | Keys.Shift | Keys.Z));
        Assert.Null(form.Editor.Sketch.Find("R"));
        Assert.False(form.HandleDrawingKey(Keys.Control | Keys.Q));
    }

    [Fact]
    public void TheMenu_UndoesRedoesTurnsAndDeletes()
    {
        using ElectricalForm form = Drawn();
        ToolStripMenuItem undo = form.EditItems[0];
        ToolStripMenuItem redo = form.EditItems[1];
        ToolStripMenuItem rotate = form.EditItems[2];
        ToolStripMenuItem delete = form.EditItems[3];
        form.Editor.Select(["C"], []);
        int rotation = ((SketchPart)form.Editor.Sketch.Find("C")!).Rotation;

        rotate.PerformClick();
        Assert.Equal((rotation + 1) % 4, ((SketchPart)form.Editor.Sketch.Find("C")!).Rotation);
        undo.PerformClick();
        Assert.Equal(rotation, ((SketchPart)form.Editor.Sketch.Find("C")!).Rotation);
        redo.PerformClick();
        Assert.Equal((rotation + 1) % 4, ((SketchPart)form.Editor.Sketch.Find("C")!).Rotation);
        delete.PerformClick();
        Assert.Null(form.Editor.Sketch.Find("C"));
        Assert.All(form.EditItems, item => Assert.False(string.IsNullOrEmpty(item.ShortcutKeyDisplayString)));
    }

    [Fact]
    public void UndoingADrawnPart_GoesBackToTheTypedText()
    {
        using ElectricalForm form = Drawn();
        string typed = CircuitScript.Print(form.Editor.Sketch.ToTask());
        form.Canvas.PressKey(Keys.L);
        form.Canvas.PressAt(new Point(500, 60));
        form.Canvas.ReleaseAt(new Point(500, 60));
        Assert.Contains("L1", form.ScriptText, StringComparison.Ordinal);

        form.HandleDrawingKey(Keys.Control | Keys.Z);

        Assert.Equal(ElectricalForm.WithoutAsk(typed.Replace("\n", "\r\n", StringComparison.Ordinal)), form.ScriptText);
    }
}
