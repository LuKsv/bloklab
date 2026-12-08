using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Editing;

namespace BlokLab.Editing.Tests;

public sealed class HighlightTests
{
    private static readonly Diagram Loop = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n");

    private static string[] Ids(params string[] names) =>
        [.. names.Select(name => Loop.Elements.Single(element => element.Name == name).Id)];

    private static string[] WireNames(DiagramHighlight highlight) =>
        [.. Loop.Wires.Where(wire => highlight.WireIds.Contains(wire.Id))
            .Select(wire => $"{Name(wire.From.ElementId)}>{Name(wire.To.ElementId)}")
            .Order(StringComparer.Ordinal)];

    private static string Name(string id) => Loop.Elements.Single(element => element.Id == id).Name;

    [Fact]
    public void ForReference_ForwardPath_HighlightsWiresAlongThePathOnly()
    {
        DiagramHighlight highlight = DiagramHighlight.ForReference(Loop, Ids("U", "S1", "G1", "P1", "Y"));

        Assert.Equal(["G1>P1", "P1>Y", "S1>G1", "U>S1"], WireNames(highlight));
        Assert.Equal(5, highlight.ElementIds.Count);
        Assert.Equal(HighlightStyle.Path, highlight.Style);
    }

    [Fact]
    public void ForReference_Loop_IncludesTheClosingWire()
    {
        DiagramHighlight highlight = DiagramHighlight.ForReference(Loop, Ids("S1", "G1", "P1", "H1"));

        Assert.Equal(["G1>P1", "H1>S1", "P1>H1", "S1>G1"], WireNames(highlight));
    }

    [Fact]
    public void HighlightReference_SetsAndClears_WithoutTouchingHistory()
    {
        EditorState state = new(TestTexts.Instance);
        state.Load(Loop, "test");
        int changes = 0;
        state.Changed += (_, _) => changes++;
        string? undo = state.UndoDescription;

        state.HighlightReference(Ids("S1", "G1", "P1", "H1"));

        Assert.Equal(HighlightStyle.Path, state.HighlightOfElement(Ids("G1")[0]));
        Assert.Null(state.HighlightOfElement(Ids("Y")[0]));
        string feedback = Loop.Wires.Single(wire => Name(wire.From.ElementId) == "H1").Id;
        Assert.Equal(HighlightStyle.Path, state.HighlightOfWire(feedback));
        Assert.Same(Loop, state.Diagram);
        Assert.Equal(undo, state.UndoDescription);

        state.HighlightReference([]);
        state.HighlightReference([]);

        Assert.Empty(state.Highlights);
        Assert.Equal(2, changes);
    }

    [Theory]
    [InlineData(HighlightStyle.New, "hl-new")]
    [InlineData(HighlightStyle.Replaced, "hl-replaced")]
    [InlineData(HighlightStyle.Affected, "hl-affected")]
    [InlineData(HighlightStyle.Path, "hl-path")]
    public void CssClass_MatchesStyle(HighlightStyle style, string expected) =>
        Assert.Equal(expected, DiagramHighlight.CssClass(style));
}
