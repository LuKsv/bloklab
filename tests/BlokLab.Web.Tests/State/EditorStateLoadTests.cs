using BlokLab.Engine.Diagrams;
using BlokLab.Web.State;

namespace BlokLab.Web.Tests.State;

public sealed class EditorStateLoadTests
{
    [Fact]
    public void IsModified_FalseAtStartTrueAfterEditFalseAfterUndo()
    {
        EditorState editor = new();
        Assert.False(editor.IsModified);

        editor.Apply(diagram => diagram.AddElement(new InputElement("u", "U", default)), "Dodaj wejście");
        Assert.True(editor.IsModified);

        editor.Undo();
        Assert.False(editor.IsModified);
    }

    [Fact]
    public void Load_ReplacesDiagramClearsSelectionAndResetsModified()
    {
        EditorState editor = new();
        editor.Apply(diagram => diagram.AddElement(new InputElement("u", "U", default)), "Dodaj wejście");
        editor.SelectElement("u");
        Diagram example = Diagram.Empty.WithTitle("Przykład").AddElement(new OutputElement("y", "Y", default));
        int changes = 0;
        editor.Changed += (_, _) => changes++;

        editor.Load(example, "Otwórz przykład 01");

        Assert.Same(example, editor.Diagram);
        Assert.Empty(editor.Selection);
        Assert.False(editor.IsModified);
        Assert.Equal("Otwórz przykład 01", editor.UndoDescription);
        Assert.True(changes > 0);

        editor.Apply(diagram => diagram.WithTitle("Zmieniony"), "Zmień tytuł");
        Assert.True(editor.IsModified);
    }
}
