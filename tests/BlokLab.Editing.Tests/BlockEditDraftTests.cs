using BlokLab.Engine.Diagrams;
using BlokLab.Editing;

namespace BlokLab.Editing.Tests;

public sealed class BlockEditDraftTests
{
    [Fact]
    public void Parse_NameAndValue_CreatesLiveFormulaPreview()
    {
        Diagram diagram = Diagram.Empty.AddElement(new BlockElement("e1", "G1", default, null, Orientation.Right));

        BlockEditDraft draft = BlockEditDraft.Parse(diagram, "e1", "G1 = 10/(s+1)", TestTexts.Instance.ExpressionDivideByZero);

        Assert.True(draft.IsValid);
        Assert.Equal("G1", draft.Name);
        Assert.Equal("10/(s+1)", draft.Value);
        Assert.NotNull(draft.Preview.Typed);
        Assert.NotNull(draft.Preview.Simplified);
    }

    [Fact]
    public void Parse_NameOnly_CreatesSymbolicBlock()
    {
        Diagram diagram = Diagram.Empty.AddElement(new BlockElement("e1", "G1", default, "2", Orientation.Right));

        BlockEditDraft draft = BlockEditDraft.Parse(diagram, "e1", "H1", TestTexts.Instance.ExpressionDivideByZero);

        Assert.True(draft.IsValid);
        Assert.Equal("H1", draft.Name);
        Assert.Null(draft.Value);
        Assert.NotNull(draft.Preview.Typed);
    }

    [Fact]
    public void Parse_UnfinishedValue_ReportsPositionInFullEditorText()
    {
        Diagram diagram = Diagram.Empty.AddElement(new BlockElement("e1", "G1", default, null, Orientation.Right));
        const string Text = "G2 = 1/(s+";

        BlockEditDraft draft = BlockEditDraft.Parse(diagram, "e1", Text, TestTexts.Instance.ExpressionDivideByZero);

        Assert.False(draft.IsValid);
        Assert.NotNull(draft.Preview.Error);
        Assert.Equal(Text.Length, draft.Preview.ErrorPosition);
    }

    [Fact]
    public void Parse_DuplicateName_RejectsDraft()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new BlockElement("e1", "G1", default, null, Orientation.Right))
            .AddElement(new BlockElement("e2", "G2", default, null, Orientation.Right));

        BlockEditDraft draft = BlockEditDraft.Parse(diagram, "e1", "G2 = 3", TestTexts.Instance.ExpressionDivideByZero);

        Assert.False(draft.IsValid);
        Assert.NotNull(draft.Preview.Error);
    }
}
