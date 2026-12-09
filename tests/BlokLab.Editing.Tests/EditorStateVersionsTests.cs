using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Editing.Tests;

public class EditorStateVersionsTests
{
    private static EditorState Start()
    {
        EditorState state = new(TestTexts.Instance);
        state.Load(BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n"), "Otwórz");
        return state;
    }

    private static int Blocks(EditorState state) => state.Diagram.Elements.OfType<BlockElement>().Count();

    [Fact]
    public void Starts_WithTheTaskVersionOnly()
    {
        EditorState state = new(TestTexts.Instance);

        Assert.Equal([Document.TaskName], state.VersionNames);
        Assert.Equal(0, state.ActiveVersion);
    }

    [Fact]
    public void AddVersion_CopiesTheCurrentDiagram_AndNamesItStep1()
    {
        EditorState state = Start();
        Diagram task = state.Diagram;

        state.AddVersion();

        Assert.Equal(["Zadanie", "Krok 1"], state.VersionNames);
        Assert.Equal(1, state.ActiveVersion);
        Assert.Same(task, state.Diagram);
        Assert.False(state.CanUndo);
        Assert.True(state.IsModified);
    }

    [Fact]
    public void EachVersion_HasItsOwnDiagramAndUndoHistory()
    {
        EditorState state = Start();
        state.AddVersion();
        state.Apply(d => d.RemoveElement(d.Elements.OfType<BlockElement>().Single().Id), "Usuń blok");
        Assert.Equal(0, Blocks(state));

        Assert.True(state.SelectVersion(0));
        Assert.Equal(1, Blocks(state));
        Assert.Equal("Otwórz", state.UndoDescription);

        state.SelectVersion(1);
        Assert.Equal(0, Blocks(state));
        Assert.Equal("Usuń blok", state.UndoDescription);
        state.Undo();
        Assert.Equal(1, Blocks(state));
        Assert.True(state.CanRedo);
        state.SelectVersion(0);
        state.SelectVersion(1);
        Assert.True(state.CanRedo);
    }

    [Fact]
    public void SelectVersion_RejectsBadOrActiveIndex()
    {
        EditorState state = Start();

        Assert.False(state.SelectVersion(0));
        Assert.False(state.SelectVersion(3));
        Assert.False(state.SelectVersion(-1));
    }

    [Fact]
    public void ToDocument_ThenLoadDocument_RestoresVersionsAndActive()
    {
        EditorState state = Start();
        state.AddVersion();
        state.Apply(d => d.RemoveElement(d.Elements.OfType<BlockElement>().Single().Id), "Usuń blok");
        Document saved = state.ToDocument();

        EditorState other = new(TestTexts.Instance);
        other.LoadDocument(saved);

        Assert.Equal(["Zadanie", "Krok 1"], other.VersionNames);
        Assert.Equal(1, other.ActiveVersion);
        Assert.Equal(0, Blocks(other));
        Assert.False(other.IsModified);
        other.SelectVersion(0);
        Assert.Equal(1, Blocks(other));
    }
}
