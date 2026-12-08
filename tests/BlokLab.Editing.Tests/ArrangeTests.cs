using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Editing;

namespace BlokLab.Editing.Tests;

public sealed class ArrangeTests
{
    private const string Script = "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n";

    private static Diagram Scattered()
    {
        Diagram diagram = AutoLayout.Arrange(BlokScriptParser.Parse(Script));
        int index = 0;
        foreach (Element element in diagram.Elements.OrderBy(element => element.Name, StringComparer.Ordinal))
        {
            // Deterministic mess: elements thrown around the grid.
            diagram = diagram.MoveElement(element.Id, new GridPoint(index * 7 % 23, index * 11 % 17));
            index++;
        }

        return diagram;
    }

    [Fact]
    public void Arrange_ScatteredDiagram_MatchesAutoLayoutAsOneUndoStep()
    {
        EditorState state = new(TestTexts.Instance);
        Diagram scattered = Scattered();
        state.Load(scattered, "test");
        int fitRequests = state.FitViewRequests;

        Assert.True(state.Arrange());

        Diagram expected = AutoLayout.Arrange(scattered);
        Assert.Equal(
            expected.Elements.Select(element => (element.Name, element.Position)),
            state.Diagram.Elements.Select(element => (element.Name, element.Position)));
        Assert.Equal(scattered.Wires, state.Diagram.Wires);
        Assert.Equal(TestTexts.Instance.EditorHistoryArrange, state.UndoDescription);
        Assert.Equal(fitRequests + 1, state.FitViewRequests);

        Assert.True(state.Undo());
        Assert.Same(scattered, state.Diagram);
    }

    [Fact]
    public void Arrange_ResultHasNoOverlappingElements()
    {
        EditorState state = new(TestTexts.Instance);
        state.Load(Scattered(), "test");

        state.Arrange();

        GridRectangle[] bounds = [.. state.Diagram.Elements.Select(element => new ElementGeometry(element).Bounds)];
        for (int first = 0; first < bounds.Length; first++)
        {
            for (int second = first + 1; second < bounds.Length; second++)
            {
                GridRectangle a = bounds[first];
                GridRectangle b = bounds[second];
                bool overlap = a.X < b.Right && b.X < a.Right && a.Y < b.Bottom && b.Y < a.Bottom;
                Assert.False(overlap, $"{state.Diagram.Elements[first].Name} / {state.Diagram.Elements[second].Name}");
            }
        }
    }

    [Fact]
    public void Arrange_EmptyDiagram_ChangesNothing()
    {
        EditorState state = new(TestTexts.Instance);

        Assert.False(state.Arrange());
        Assert.Null(state.UndoDescription);
    }
}
