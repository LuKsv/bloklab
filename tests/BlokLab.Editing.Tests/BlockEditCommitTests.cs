using BlokLab.Engine.Diagrams;

namespace BlokLab.Editing.Tests;

public sealed class BlockEditCommitTests
{
    private static EditorState Editor(out Diagram diagram)
    {
        diagram = Diagram.Empty
            .AddElement(new BlockElement("e1", "G1", default, null, Orientation.Right))
            .AddElement(new BlockElement("e2", "G2", new GridPoint(4, 0), "2", Orientation.Right));
        EditorState state = new(TestTexts.Instance);
        Diagram opened = diagram;
        state.Apply(_ => opened, "Otwórz schemat");
        return state;
    }

    private static BlockEditDraft Draft(EditorState state, string id, string text) =>
        BlockEditDraft.Parse(state.Diagram, id, text, TestTexts.Instance.ExpressionDivideByZero);

    [Fact]
    public void CommitBlockEdit_ValidDraft_ChangesNameAndValueAsOneUndoableEdit()
    {
        EditorState state = Editor(out Diagram original);

        Assert.True(state.CommitBlockEdit("e1", Draft(state, "e1", "K = 10/(s+1)"), out string? error), error);

        BlockElement block = Assert.IsType<BlockElement>(state.Diagram.Elements.Single(element => element.Id == "e1"));
        Assert.Equal("K", block.Name);
        Assert.Equal("10/(s+1)", block.Value);
        Assert.Equal(string.Format(TestTexts.Instance.EditorHistoryEditBlockDescription, "G1"), state.UndoDescription);
        Assert.True(state.Undo());
        Assert.Equal(original, state.Diagram);
    }

    [Fact]
    public void CommitBlockEdit_InvalidExpression_KeepsDiagramAndReturnsMessage()
    {
        EditorState state = Editor(out Diagram original);

        Assert.False(state.CommitBlockEdit("e1", Draft(state, "e1", "G1 = 1/("), out string? error));

        Assert.False(string.IsNullOrWhiteSpace(error));
        Assert.Equal(original, state.Diagram);
        Assert.Equal("Otwórz schemat", state.UndoDescription);
    }

    [Fact]
    public void CommitBlockEdit_NameOfAnotherBlock_IsRejected()
    {
        EditorState state = Editor(out Diagram original);

        Assert.False(state.CommitBlockEdit("e1", Draft(state, "e1", "G2 = 3"), out string? error));

        Assert.NotNull(error);
        Assert.Equal(original, state.Diagram);
    }

    [Fact]
    public void CommitBlockEdit_MissingBlock_ReturnsMissingMessage()
    {
        EditorState state = Editor(out _);
        BlockEditDraft draft = Draft(state, "e1", "G1 = 3");

        Assert.False(state.CommitBlockEdit("nope", draft, out string? error));

        Assert.Equal(TestTexts.Instance.EditorElementMissing, error);
    }

    [Fact]
    public void CommitBlockEdit_UnchangedText_SucceedsWithoutHistoryEntry()
    {
        EditorState state = Editor(out Diagram original);

        Assert.True(state.CommitBlockEdit("e2", Draft(state, "e2", "G2 = 2"), out string? error), error);

        Assert.Equal(original, state.Diagram);
        Assert.Equal("Otwórz schemat", state.UndoDescription);
    }
}
