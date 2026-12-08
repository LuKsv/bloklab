using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Editing;

namespace BlokLab.Editing.Tests;

public sealed class WireDeletionTests
{
    private static EditorState Load(string script)
    {
        EditorState state = new(TestTexts.Instance);
        state.Load(BlokScriptParser.Parse(script), "test");
        return state;
    }

    private static Wire WireBetween(EditorState state, string from, string to)
    {
        Diagram diagram = state.Diagram;
        string fromId = diagram.Elements.Single(element => element.Name == from).Id;
        string toId = diagram.Elements.Single(element => element.Name == to).Id;
        return diagram.Wires.Single(wire => wire.From.ElementId == fromId && wire.To.ElementId == toId);
    }

    [Fact]
    public void DeleteSelection_RemovesSelectedWireOnly_AndUndoRestoresIt()
    {
        EditorState state = Load("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n");
        Wire wire = WireBetween(state, "G1", "Y");
        state.SelectWire(wire.Id, new(0, 0));

        state.DeleteSelection();

        Assert.DoesNotContain(state.Diagram.Wires, candidate => candidate.Id == wire.Id);
        Assert.Single(state.Diagram.Wires);
        Assert.Equal(3, state.Diagram.Elements.Length);
        Assert.Null(state.SelectedWireId);
        Assert.Equal(TestTexts.Instance.EditorHistoryDeleteWireDescription, state.UndoDescription);

        Assert.True(state.Undo());
        Assert.Equal(2, state.Diagram.Wires.Length);
    }

    [Fact]
    public void DeleteSelection_WireFromBranchWithTwoOutputs_MergesTheBranchAway()
    {
        EditorState state = Load("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> -S1\n");
        Wire feedback = WireBetween(state, "P1", "S1");
        state.SelectWire(feedback.Id, new(0, 0));

        state.DeleteSelection();

        Assert.DoesNotContain(state.Diagram.Elements, element => element is BranchElement);
        Assert.Single(state.Diagram.Wires, wire => state.Diagram.Elements.Single(element => element.Id == wire.To.ElementId).Name == "Y");
        Assert.Equal(3, state.Diagram.Wires.Length);
    }

    [Fact]
    public void DeleteSelection_WithNothingSelected_DoesNothing()
    {
        EditorState state = Load("wejścia: U\nwyjścia: Y\nU -> Y\n");
        Diagram before = state.Diagram;

        state.DeleteSelection();

        Assert.Same(before, state.Diagram);
        Assert.Single(state.Diagram.Wires);
    }
}
