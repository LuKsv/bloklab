using BlokLab.Engine.Diagrams;
using BlokLab.Web.State;

namespace BlokLab.Web.Tests.State;

public sealed class EditorStateTests
{
    [Fact]
    public void Apply_UndoAndRedo_RestoresDiagramSnapshots()
    {
        EditorState state = new();
        state.Apply(diagram => diagram.WithTitle("Pierwsza zmiana"), "Zmień tytuł");

        Assert.True(state.CanUndo);
        Assert.True(state.Undo());
        Assert.Equal(string.Empty, state.Diagram.Title);
        Assert.True(state.CanRedo);
        Assert.True(state.Redo());
        Assert.Equal("Pierwsza zmiana", state.Diagram.Title);
        Assert.False(state.CanRedo);
    }

    [Fact]
    public void Apply_NewEditAfterUndo_ClearsRedoHistory()
    {
        EditorState state = new();
        state.Apply(diagram => diagram.WithTitle("Pierwsza zmiana"), "Zmień tytuł");
        state.Undo();

        state.Apply(diagram => diagram.WithTitle("Nowa zmiana"), "Zmień tytuł");

        Assert.False(state.CanRedo);
        Assert.Equal("Nowa zmiana", state.Diagram.Title);
    }

    [Fact]
    public void Apply_MergeKey_GroupsConsecutiveChangesIntoOneUndoEntry()
    {
        EditorState state = new();
        state.Apply(diagram => diagram.WithTitle("Początek przeciągania"), "Przesuń element", "drag-1");
        state.Apply(diagram => diagram.WithTitle("Koniec przeciągania"), "Przesuń element", "drag-1");

        Assert.True(state.Undo());
        Assert.Equal(string.Empty, state.Diagram.Title);
        Assert.False(state.CanUndo);
        Assert.True(state.Redo());
        Assert.Equal("Koniec przeciągania", state.Diagram.Title);
    }

    [Fact]
    public void Apply_LimitsUndoHistoryToTwoHundredEntries()
    {
        EditorState state = new();
        for (int index = 1; index <= 201; index++)
        {
            int current = index;
            state.Apply(diagram => diagram.WithTitle(current.ToString()), "Zmień tytuł");
        }

        for (int index = 0; index < 200; index++)
        {
            Assert.True(state.Undo());
        }

        Assert.Equal("1", state.Diagram.Title);
        Assert.False(state.CanUndo);
    }

    [Fact]
    public void SetSelectionAndTool_NotifySubscribersOnlyWhenStateChanges()
    {
        EditorState state = new();
        int changes = 0;
        state.Changed += (_, _) => changes++;
        Diagram diagram = state.Diagram.AddElement(new InputElement("e1", "U", default));
        state.Apply(_ => diagram, "Dodaj wejście");
        state.SetSelection(["e1", "nieistniejący"]);
        state.SetSelection(["e1"]);
        state.SetTool(EditorTool.AddBlock);
        state.SetTool(EditorTool.AddBlock);

        Assert.Equal(3, changes);
        Assert.Equal(["e1"], state.Selection);
        Assert.Equal(EditorTool.AddBlock, state.Tool);
    }
}
