using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Web.State;

namespace BlokLab.Web.Tests.State;

public sealed class ScriptSyncTests
{
    private const string Loop = "tytuł: Pętla\nwejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n";

    [Fact]
    public void ToText_HasNoPositionLinesAndParsesBack()
    {
        Diagram drawing = AutoLayout.Arrange(BlokScriptParser.Parse(Loop));

        string text = ScriptSync.ToText(drawing);

        Assert.DoesNotContain("@", text, StringComparison.Ordinal);
        Assert.Contains("P1 -> H1 -> -S1", text, StringComparison.Ordinal);
        Assert.True(BlokScriptParser.ParseWithDiagnostics(text).IsSuccess);
    }

    [Fact]
    public void ToText_EmptyDiagram_IsEmpty()
    {
        Assert.Equal("", ScriptSync.ToText(Diagram.Empty));
    }

    [Fact]
    public void FromText_NewFeedback_KeepsExistingPlacesAndAddsNewElements()
    {
        Diagram drawing = AutoLayout.Arrange(BlokScriptParser.Parse(Loop));
        // The user moved G1 by hand.
        BlockElement g1 = (BlockElement)drawing.FindByName("G1")!;
        drawing = drawing.ReplaceElement(g1 with { Position = new GridPoint(g1.Position.X + 4, g1.Position.Y - 3) });
        string text = ScriptSync.ToText(drawing).Replace("-S1", "-S1\nP1 -> H2 -> -S1", StringComparison.Ordinal);

        ScriptSyncResult result = ScriptSync.FromText(drawing, text);

        Diagram updated = Assert.IsType<Diagram>(result.Diagram);
        foreach (Element element in drawing.Elements)
        {
            Assert.Equal(element.Position, updated.FindByName(element.Name)!.Position);
        }

        Assert.IsType<BlockElement>(updated.FindByName("H2"));
        Assert.Equal(3, ((SumElement)updated.FindByName("S1")!).Inputs.Length);
    }

    [Fact]
    public void FromText_KeepsOrientationOfExistingBlocks()
    {
        Diagram drawing = AutoLayout.Arrange(BlokScriptParser.Parse(Loop));

        ScriptSyncResult result = ScriptSync.FromText(drawing, ScriptSync.ToText(drawing).Replace("Pętla", "Pętla 2", StringComparison.Ordinal));

        Assert.Equal("Pętla 2", result.Diagram!.Title);
        Assert.Equal(Orientation.Left, ((BlockElement)result.Diagram.FindByName("H1")!).Orientation);
    }

    [Fact]
    public void FromText_IntoEmptyDrawing_UsesAutoLayout()
    {
        ScriptSyncResult result = ScriptSync.FromText(Diagram.Empty, Loop);

        Diagram expected = AutoLayout.Arrange(BlokScriptParser.Parse(Loop));
        Assert.All(expected.Elements, element => Assert.Equal(element.Position, result.Diagram!.FindByName(element.Name)!.Position));
    }

    [Fact]
    public void FromText_Error_ReturnsLineNumbersAndNoDiagram()
    {
        ScriptSyncResult result = ScriptSync.FromText(Diagram.Empty, "wejścia: U\nwyjścia: Y\nU -> -G1 -> Y\n");

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error.Line == 3 && error.Message.StartsWith("Linia 3", StringComparison.Ordinal));
    }
}
