using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Editing;

namespace BlokLab.Editing.Tests;

public sealed class EditorStateTests
{
    [Fact]
    public void CreateQuickFeedbackLoop_FromExample01Wire_CreatesEquivalentDiagramAndUndoesAsOneEdit()
    {
        Diagram original = Diagram.Empty
            .AddElement(new InputElement("u", "U", new GridPoint(0, 0)))
            .AddElement(new SumElement("sum", "S1", new GridPoint(2, 0), [new(Sign.Plus, Side.Left)], Orientation.Right))
            .AddElement(new BlockElement("g", "G1", new GridPoint(5, 0), "G1", Orientation.Right))
            .AddElement(new BranchElement("p", "P1", new GridPoint(8, 0)))
            .AddElement(new OutputElement("y", "Y", new GridPoint(11, 0)))
            .Connect(PortRef.Out("u"), PortRef.In("sum", 0))
            .Connect(PortRef.Out("sum"), PortRef.In("g"))
            .Connect(PortRef.Out("g"), PortRef.In("p"))
            .Connect(PortRef.Out("p"), PortRef.In("y"));
        EditorState state = new(TestTexts.Instance);
        state.Apply(_ => original, "Otwórz przykład 01");
        Wire feedbackSource = original.Wires.Single(wire => wire.From.ElementId == "p");
        GridPoint branchPosition = new(9, 0);
        state.SelectWire(feedbackSource.Id, branchPosition);
        state.SelectElement("sum", additive: true);

        Assert.True(state.CreateQuickFeedbackLoop(state.SelectedWireId, state.SelectedWirePosition, null, "sum", out string? error), error);

        BlockElement feedback = Assert.Single(state.Diagram.Elements.OfType<BlockElement>(), block => block.Orientation == Orientation.Left);
        SumElement sum = Assert.Single(state.Diagram.Elements.OfType<SumElement>());
        Assert.Equal(Sign.Minus, sum.Inputs[^1].Sign);
        Assert.Equal(Side.Bottom, sum.Inputs[^1].Side);
        Assert.Contains(state.Diagram.Wires, wire => wire.From.ElementId == feedback.Id && wire.To == PortRef.In(sum.Id, sum.Inputs.Length - 1));
        Assert.Equal(
            BlokLab.Algebra.Parsing.ExprParser.Parse("G1/(1+G1*H1)").Value!.ToRationalFunction(),
            MasonSolver.Solve(state.Diagram, "U", "Y").Result);

        Assert.True(state.Undo());
        Assert.Equal(original, state.Diagram);
    }

    [Fact]
    public void CopyAndPasteSelection_DuplicatesSelectedSubgraphWithFreshNamesAndOffset()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("u", "U", default))
            .AddElement(new BlockElement("g1", "G1", new GridPoint(2, 0), "1/(s+1)", Orientation.Right))
            .AddElement(new BlockElement("g2", "G2", new GridPoint(6, 0), null, Orientation.Right))
            .AddElement(new OutputElement("y", "Y", new GridPoint(10, 0)))
            .Connect(PortRef.Out("u"), PortRef.In("g1"))
            .Connect(PortRef.Out("g1"), PortRef.In("g2"))
            .Connect(PortRef.Out("g2"), PortRef.In("y"));
        EditorState state = new(TestTexts.Instance);
        state.Apply(_ => diagram, "Otwórz schemat");
        state.SetSelection(["g1", "g2"]);

        string script = Assert.IsType<string>(state.CopySelection());
        Assert.Contains("G1 -> G2", script, StringComparison.Ordinal);
        Diagram clipboardFragment = BlokLab.Engine.Diagrams.Script.BlokScriptParser.Parse(script);
        Assert.Equal(4, clipboardFragment.Elements.Length);
        Assert.Equal(3, clipboardFragment.Wires.Length);
        Assert.True(state.PasteSelection(script, out string? error), error);

        BlockElement[] pasted = state.Diagram.Elements.OfType<BlockElement>().Where(block => state.Selection.Contains(block.Id)).OrderBy(block => block.Name, StringComparer.Ordinal).ToArray();
        Assert.Equal(["G3", "G4"], pasted.Select(block => block.Name));
        Assert.Equal("1/(s+1)", pasted[0].Value);
        Assert.Equal(new GridPoint(4, 2), pasted[0].Position);
        Assert.Contains(state.Diagram.Wires, wire => wire.From.ElementId == pasted[0].Id && wire.To.ElementId == pasted[1].Id);
        Assert.Equal(4, state.Diagram.Wires.Length);
        Assert.True(state.PasteSelection(script, out error), error);
        BlockElement[] secondPaste = state.Diagram.Elements.OfType<BlockElement>().Where(block => state.Selection.Contains(block.Id)).OrderBy(block => block.Name, StringComparer.Ordinal).ToArray();
        Assert.Equal(["G5", "G6"], secondPaste.Select(block => block.Name));
        Assert.Equal(new GridPoint(6, 4), secondPaste[0].Position);
        Assert.True(state.Undo());
        Assert.True(state.Undo());
        Assert.Equal(diagram, state.Diagram);
    }

    [Fact]
    public void DuplicateSelection_FeedbackLoopPreservesItsInternalConnections()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("u", "U", new GridPoint(0, 0)))
            .AddElement(new SumElement("sum", "S1", new GridPoint(2, 0), [new(Sign.Plus, Side.Left), new(Sign.Minus, Side.Bottom)], Orientation.Right))
            .AddElement(new BlockElement("g", "G1", new GridPoint(5, 0), "G1", Orientation.Right))
            .AddElement(new BranchElement("p", "P1", new GridPoint(8, 0)))
            .AddElement(new BlockElement("h", "H1", new GridPoint(8, 5), "H1", Orientation.Left))
            .AddElement(new OutputElement("y", "Y", new GridPoint(11, 0)))
            .Connect(PortRef.Out("u"), PortRef.In("sum", 0))
            .Connect(PortRef.Out("sum"), PortRef.In("g"))
            .Connect(PortRef.Out("g"), PortRef.In("p"))
            .Connect(PortRef.Out("p"), PortRef.In("y"))
            .Connect(PortRef.Out("p"), PortRef.In("h"))
            .Connect(PortRef.Out("h"), PortRef.In("sum", 1));
        EditorState state = new(TestTexts.Instance);
        state.Apply(_ => diagram, "Otwórz przykład");
        state.SetSelection(["sum", "g", "p", "h"]);
        string script = Assert.IsType<string>(state.CopySelection());
        Diagram clipboardFragment = BlokLab.Engine.Diagrams.Script.BlokScriptParser.Parse(script);
        Assert.Equal(6, clipboardFragment.Wires.Length);
        Assert.Single(clipboardFragment.Elements.OfType<InputElement>());
        Assert.Single(clipboardFragment.Elements.OfType<OutputElement>());

        Assert.True(state.DuplicateSelection(out string? error), error);

        Element[] copy = state.Selection.Select(id => state.Diagram.Elements.Single(element => element.Id == id)).ToArray();
        Assert.Equal(4, copy.Length);
        Assert.Single(copy.OfType<SumElement>());
        Assert.Single(copy.OfType<BranchElement>());
        Assert.Equal(2, copy.OfType<BlockElement>().Count());
        HashSet<string> copiedIds = copy.Select(element => element.Id).ToHashSet(StringComparer.Ordinal);
        Assert.Equal(4, state.Diagram.Wires.Count(wire => copiedIds.Contains(wire.From.ElementId) && copiedIds.Contains(wire.To.ElementId)));
        Assert.True(state.Undo());
        Assert.Equal(diagram, state.Diagram);
    }

    [Fact]
    public void Apply_UndoAndRedo_RestoresDiagramSnapshots()
    {
        EditorState state = new(TestTexts.Instance);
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
        EditorState state = new(TestTexts.Instance);
        state.Apply(diagram => diagram.WithTitle("Pierwsza zmiana"), "Zmień tytuł");
        state.Undo();

        state.Apply(diagram => diagram.WithTitle("Nowa zmiana"), "Zmień tytuł");

        Assert.False(state.CanRedo);
        Assert.Equal("Nowa zmiana", state.Diagram.Title);
    }

    [Fact]
    public void Apply_MergeKey_GroupsConsecutiveChangesIntoOneUndoEntry()
    {
        EditorState state = new(TestTexts.Instance);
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
        EditorState state = new(TestTexts.Instance);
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
        EditorState state = new(TestTexts.Instance);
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

    [Fact]
    public void PlaceElement_UsesConventionalNamesAndSelectedGridPosition()
    {
        EditorState state = new(TestTexts.Instance);
        (EditorTool Tool, Type Type, string Name)[] placements =
        [
            (EditorTool.AddInput, typeof(InputElement), "U"),
            (EditorTool.AddSum, typeof(SumElement), "S1"),
            (EditorTool.AddBlock, typeof(BlockElement), "G1"),
            (EditorTool.AddOutput, typeof(OutputElement), "Y"),
            (EditorTool.AddBranch, typeof(BranchElement), "P1"),
        ];

        for (int index = 0; index < placements.Length; index++)
        {
            (EditorTool tool, Type type, string name) = placements[index];
            GridPoint position = new(index, -index);
            state.SetTool(tool);
            Element added = state.PlaceElement(position);

            Assert.IsType(type, added);
            Assert.Equal(name, added.Name);
            Assert.Equal(position, added.Position);
            Assert.Equal($"e{index + 1}", added.Id);
        }

        Assert.Equal(5, state.Diagram.Elements.Length);
        Assert.Equal(5, state.Diagram.Elements.Select(element => element.Name).Distinct().Count());
    }

    [Fact]
    public void CreatePreviewElement_DoesNotChangeDiagramAndUsesNextName()
    {
        EditorState state = new(TestTexts.Instance);
        state.SetTool(EditorTool.AddBlock);

        Element preview = Assert.IsType<BlockElement>(state.CreatePreviewElement(new GridPoint(4, 7)));

        Assert.Equal("preview", preview.Id);
        Assert.Equal("G1", preview.Name);
        Assert.Equal(new GridPoint(4, 7), preview.Position);
        Assert.Empty(state.Diagram.Elements);
        state.SetTool(EditorTool.Select);
        Assert.Null(state.CreatePreviewElement(default));
    }

    [Fact]
    public void SelectElement_ShiftTogglesMembershipAndPlainClickReplacesSelection()
    {
        EditorState state = new(TestTexts.Instance);
        state.Apply(diagram => diagram
            .AddElement(new InputElement("e1", "U", default))
            .AddElement(new OutputElement("e2", "Y", default)), "Dodaj elementy");

        state.SelectElement("e1");
        state.SelectElement("e2", additive: true);
        Assert.Equal(2, state.Selection.Count);
        state.SelectElement("e1", additive: true);
        Assert.Equal(["e2"], state.Selection);
        state.SelectElement("e1");
        Assert.Equal(["e1"], state.Selection);
    }

    [Fact]
    public void SelectInRectangle_ReplacesSelectionWithIntersectingElementBounds()
    {
        EditorState state = new(TestTexts.Instance);
        state.Apply(diagram => diagram
            .AddElement(new InputElement("e1", "U", new GridPoint(0, 0)))
            .AddElement(new BlockElement("e2", "G1", new GridPoint(10, 10), null, Orientation.Right)), "Dodaj elementy");

        state.SelectInRectangle(new GridRectangle(-1, -1, 5, 5));
        Assert.Equal(["e1"], state.Selection);
        state.SelectInRectangle(new GridRectangle(9, 9, 8, 8));
        Assert.Equal(["e2"], state.Selection);
        state.SelectInRectangle(new GridRectangle(30, 30, 2, 2));
        Assert.Empty(state.Selection);
    }

    [Fact]
    public void MoveSelectionBy_MergesGestureUpdatesAndMovesOnlySelectedElements()
    {
        EditorState state = new(TestTexts.Instance);
        Diagram initial = Diagram.Empty
            .AddElement(new InputElement("e1", "U", new GridPoint(0, 0)))
            .AddElement(new BlockElement("e2", "G1", new GridPoint(6, 0), null, Orientation.Right))
            .AddElement(new OutputElement("e3", "Y", new GridPoint(16, 0)))
            .Connect(PortRef.Out("e1"), PortRef.In("e2"))
            .Connect(PortRef.Out("e2"), PortRef.In("e3"));
        state.Apply(_ => initial, "Wczytaj schemat");
        state.SetSelection(["e1", "e2"]);

        state.MoveSelectionBy(new GridPoint(1, 0), "drag-1");
        state.MoveSelectionBy(new GridPoint(0, 2), "drag-1");

        Assert.Equal(string.Format(TestTexts.Instance.EditorHistoryMoveDescription, "U, G1"), state.UndoDescription);
        Assert.Equal(new GridPoint(1, 2), state.Diagram.Elements[0].Position);
        Assert.Equal(new GridPoint(7, 2), state.Diagram.Elements[1].Position);
        Assert.Equal(initial.Elements[2].Position, state.Diagram.Elements[2].Position);
        Assert.True(state.Undo());
        Assert.Equal(initial.Elements.Select(element => element.Position), state.Diagram.Elements.Select(element => element.Position));
        Assert.True(state.Redo());
        Assert.Equal(new GridPoint(1, 2), state.Diagram.Elements[0].Position);
    }

    [Fact]
    public void DeleteSelection_RemovesConnectedWiresAndCanUndoAllChanges()
    {
        EditorState state = new(TestTexts.Instance);
        Diagram initial = Diagram.Empty
            .AddElement(new InputElement("e1", "U", default))
            .AddElement(new BlockElement("e2", "G1", default, null, Orientation.Right))
            .AddElement(new OutputElement("e3", "Y", default))
            .Connect(PortRef.Out("e1"), PortRef.In("e2"))
            .Connect(PortRef.Out("e2"), PortRef.In("e3"));
        state.Apply(_ => initial, "Wczytaj schemat");
        state.SelectElement("e2");

        state.DeleteSelection();

        Assert.Equal(["e1", "e3"], state.Diagram.Elements.Select(element => element.Id));
        Assert.Empty(state.Diagram.Wires);
        Assert.Empty(state.Selection);
        Assert.True(state.Undo());
        Assert.Equal(initial, state.Diagram);
    }

    [Fact]
    public void DeleteSelection_CollapsesBranchWithOneRemainingOutput()
    {
        EditorState state = new(TestTexts.Instance);
        Diagram initial = Diagram.Empty
            .AddElement(new InputElement("e1", "U", default))
            .AddElement(new BranchElement("e2", "P1", default))
            .AddElement(new OutputElement("e3", "Y", default))
            .AddElement(new OutputElement("e4", "Z", default))
            .Connect(PortRef.Out("e1"), PortRef.In("e2"))
            .Connect(PortRef.Out("e2"), PortRef.In("e3"))
            .Connect(PortRef.Out("e2"), PortRef.In("e4"));
        state.Apply(_ => initial, "Wczytaj schemat");
        state.SelectElement("e4");

        state.DeleteSelection();

        Assert.DoesNotContain(state.Diagram.Elements, element => element is BranchElement);
        Assert.Equal(["e1", "e3"], state.Diagram.Elements.Select(element => element.Id));
        Wire wire = Assert.Single(state.Diagram.Wires);
        Assert.Equal(PortRef.Out("e1"), wire.From);
        Assert.Equal(PortRef.In("e3"), wire.To);
        Assert.True(state.Undo());
        Assert.Equal(initial, state.Diagram);
    }

    [Fact]
    public void DeleteSelection_RemovesBranchWithoutAnIncomingSignalAndItsOutputs()
    {
        EditorState state = new(TestTexts.Instance);
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", default))
            .AddElement(new BranchElement("e2", "P1", default))
            .AddElement(new OutputElement("e3", "Y", default))
            .Connect(PortRef.Out("e1"), PortRef.In("e2"))
            .Connect(PortRef.Out("e2"), PortRef.In("e3"));
        state.Apply(_ => diagram, "Wczytaj schemat");
        state.SelectElement("e1");

        state.DeleteSelection();

        Assert.Equal(["e3"], state.Diagram.Elements.Select(element => element.Id));
        Assert.Empty(state.Diagram.Wires);
    }

    [Fact]
    public void UndoAndRedo_TenOperationsRestoreTheFullHistoryInOrder()
    {
        EditorState state = new(TestTexts.Instance);
        for (int index = 1; index <= 10; index++)
        {
            int current = index;
            state.Apply(diagram => diagram.WithTitle(current.ToString()), $"Operacja {current}");
        }

        Assert.Equal("Operacja 10", state.UndoDescription);
        for (int index = 0; index < 10; index++)
        {
            Assert.True(state.Undo());
        }

        Assert.Equal(string.Empty, state.Diagram.Title);
        Assert.Equal("Operacja 1", state.RedoDescription);
        for (int index = 0; index < 10; index++)
        {
            Assert.True(state.Redo());
        }

        Assert.Equal("10", state.Diagram.Title);
        Assert.Equal("Operacja 10", state.UndoDescription);
        Assert.Null(state.RedoDescription);
    }

    [Fact]
    public void ConnectPorts_OutputAndFreeInputDragBuildsUtoSumBlockOutputChain()
    {
        EditorState state = new(TestTexts.Instance);
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", default))
            .AddElement(new SumElement("e2", "S1", default, [new(Sign.Plus, Side.Left)], Orientation.Right))
            .AddElement(new BlockElement("e3", "G1", default, null, Orientation.Right))
            .AddElement(new OutputElement("e4", "Y", default));
        state.Apply(_ => diagram, "Wczytaj schemat");

        Assert.True(state.BeginConnection(PortRef.Out("e1"), out string? error));
        Assert.Null(error);
        Assert.True(state.CanCompleteConnection(PortRef.In("e2", 0), out error));
        Assert.True(state.CompleteConnection(PortRef.In("e2", 0), out error));
        Assert.Null(error);

        Assert.True(state.BeginConnection(PortRef.In("e3"), out error));
        Assert.True(state.CanCompleteConnection(PortRef.Out("e2"), out error));
        Assert.True(state.CompleteConnection(PortRef.Out("e2"), out error));

        Assert.True(state.BeginConnection(PortRef.Out("e3"), out error));
        Assert.True(state.CompleteConnection(PortRef.In("e4"), out error));
        Assert.Equal(3, state.Diagram.Wires.Length);
        Assert.Equal(PortRef.Out("e1"), state.Diagram.Wires[0].From);
        Assert.Equal(PortRef.In("e2"), state.Diagram.Wires[0].To);
        Assert.Equal(PortRef.Out("e2"), state.Diagram.Wires[1].From);
        Assert.Equal(PortRef.In("e3"), state.Diagram.Wires[1].To);
        Assert.Equal(PortRef.Out("e3"), state.Diagram.Wires[2].From);
        Assert.Equal(PortRef.In("e4"), state.Diagram.Wires[2].To);
    }

    [Fact]
    public void ConnectPorts_RejectsOccupiedInputAndReportsWhy()
    {
        EditorState state = new(TestTexts.Instance);
        state.Apply(diagram => diagram
            .AddElement(new InputElement("e1", "U", default))
            .AddElement(new InputElement("e2", "Z", default))
            .AddElement(new OutputElement("e3", "Y", default))
            .Connect(PortRef.Out("e1"), PortRef.In("e3")), "Wczytaj schemat");

        Assert.False(state.BeginConnection(PortRef.In("e3"), out string? error));
        Assert.Equal(TestTexts.Instance.EditorConnectInputOccupied, error);
        Assert.True(state.BeginConnection(PortRef.Out("e2"), out error));
        Assert.False(state.CanCompleteConnection(PortRef.In("e3"), out error));
        Assert.Contains("jest już podłączone", error, StringComparison.OrdinalIgnoreCase);
        state.CancelConnection();
        Assert.Null(state.ConnectionStart);
    }

    [Theory]
    [InlineData(EditorTool.AddBlock, PortDirection.Output, "G1")]
    [InlineData(EditorTool.AddSum, PortDirection.Output, "S1")]
    [InlineData(EditorTool.AddOutput, PortDirection.Output, "Y")]
    [InlineData(EditorTool.AddBlock, PortDirection.Input, "G1")]
    [InlineData(EditorTool.AddSum, PortDirection.Input, "S1")]
    public void InsertConnectedElement_AddsSelectedElementAndWireAsOneUndoableChange(
        EditorTool tool,
        PortDirection startDirection,
        string expectedName)
    {
        EditorState state = new(TestTexts.Instance);
        Diagram diagram = startDirection == PortDirection.Output
            ? Diagram.Empty.AddElement(new InputElement("e1", "U", default))
            : Diagram.Empty.AddElement(new OutputElement("e2", "Y", default));
        state.Apply(_ => diagram, "Wczytaj schemat");
        PortRef start = startDirection == PortDirection.Output ? PortRef.Out("e1") : PortRef.In("e2");
        Assert.True(state.BeginConnection(start, out _));

        Assert.True(state.InsertConnectedElement(tool, new GridPoint(8, 3), out string? error));

        Assert.Null(error);
        Element added = state.Diagram.Elements[^1];
        Assert.Equal(expectedName, added.Name);
        Assert.Equal(new GridPoint(8, 3), added.Position);
        Wire wire = Assert.Single(state.Diagram.Wires);
        Assert.Equal(startDirection == PortDirection.Output ? start : PortRef.Out(added.Id), wire.From);
        Assert.Equal(startDirection == PortDirection.Output ? PortRef.In(added.Id) : start, wire.To);
        Assert.True(state.Undo());
        Assert.Equal(diagram.Elements.Select(element => element.Id), state.Diagram.Elements.Select(element => element.Id));
        Assert.Empty(state.Diagram.Wires);
    }

    [Fact]
    public void InsertConnectedElement_FromInput_RejectsOutputElement()
    {
        EditorState state = new(TestTexts.Instance);
        state.Apply(diagram => diagram.AddElement(new OutputElement("e1", "Y", default)), "Wczytaj schemat");
        Assert.True(state.BeginConnection(PortRef.In("e1"), out _));

        Assert.False(state.InsertConnectedElement(EditorTool.AddOutput, default, out string? error));

        Assert.Equal(TestTexts.Instance.EditorQuickMenuOutputUnavailable, error);
        Assert.Single(state.Diagram.Elements);
        Assert.Empty(state.Diagram.Wires);
    }

    [Fact]
    public void ConnectFromWireBranch_SplitsExistingWireAndAddsThirdOutputWithOneUndo()
    {
        EditorState state = new(TestTexts.Instance);
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", default))
            .AddElement(new BlockElement("e2", "G1", new GridPoint(6, 0), null, Orientation.Right))
            .AddElement(new OutputElement("e3", "Y", new GridPoint(12, 0)))
            .AddElement(new SumElement("e4", "S1", new GridPoint(6, 8), [new(Sign.Plus, Side.Left)], Orientation.Right))
            .Connect(PortRef.Out("e1"), PortRef.In("e2"))
            .Connect(PortRef.Out("e2"), PortRef.In("e3"));
        state.Apply(_ => diagram, "Wczytaj schemat");

        Assert.True(state.CanConnectFromWireBranch("w1", new GridPoint(4, 0), PortRef.In("e4")));
        Assert.True(state.ConnectFromWireBranch("w1", new GridPoint(4, 0), PortRef.In("e4"), out string? error));

        Assert.Null(error);
        BranchElement branch = Assert.Single(state.Diagram.Elements.OfType<BranchElement>());
        Assert.Equal(new GridPoint(4, 0), branch.Position);
        Assert.Equal(4, state.Diagram.Wires.Length);
        Assert.Contains(state.Diagram.Wires, wire => wire.From == PortRef.Out("e1") && wire.To == PortRef.In(branch.Id));
        Assert.Contains(state.Diagram.Wires, wire => wire.From == PortRef.Out(branch.Id) && wire.To == PortRef.In("e2"));
        Assert.Contains(state.Diagram.Wires, wire => wire.From == PortRef.Out(branch.Id) && wire.To == PortRef.In("e4"));
        Assert.True(state.Undo());
        Assert.Equal(diagram.Elements.Select(element => element.Id), state.Diagram.Elements.Select(element => element.Id));
        Assert.Equal(diagram.Wires, state.Diagram.Wires);
    }

    [Fact]
    public void InsertElementOnWireBranch_AddsQuickMenuElementAndAllThreeWireSegments()
    {
        EditorState state = new(TestTexts.Instance);
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", default))
            .AddElement(new OutputElement("e2", "Y", new GridPoint(8, 0)))
            .Connect(PortRef.Out("e1"), PortRef.In("e2"));
        state.Apply(_ => diagram, "Wczytaj schemat");

        Assert.True(state.InsertElementOnWireBranch("w1", new GridPoint(4, 0), EditorTool.AddSum, new GridPoint(10, 5), out string? error));

        Assert.Null(error);
        BranchElement branch = Assert.Single(state.Diagram.Elements.OfType<BranchElement>());
        SumElement sum = Assert.Single(state.Diagram.Elements.OfType<SumElement>());
        Assert.Equal(new GridPoint(10, 5), sum.Position);
        Assert.Equal(3, state.Diagram.Wires.Length);
        Assert.Contains(state.Diagram.Wires, wire => wire.From == PortRef.Out(branch.Id) && wire.To == PortRef.In(sum.Id));
    }

    [Fact]
    public void SumInputChanges_ToggleSignAndSide_AreUndoable()
    {
        EditorState state = new(TestTexts.Instance);
        SumElement sum = new("e1", "S1", default, [new(Sign.Plus, Side.Left), new(Sign.Minus, Side.Bottom)], Orientation.Right);
        state.Apply(diagram => diagram.AddElement(sum), "Dodaj sumator");

        Assert.True(state.ToggleSumInputSign("e1", 0));
        Assert.True(state.SetSumInputSide("e1", 1, Side.Top));

        SumElement changed = Assert.IsType<SumElement>(Assert.Single(state.Diagram.Elements));
        Assert.Equal(Sign.Minus, changed.Inputs[0].Sign);
        Assert.Equal(Side.Top, changed.Inputs[1].Side);
        Assert.True(state.Undo());
        Assert.Equal(Side.Bottom, Assert.IsType<SumElement>(state.Diagram.Elements[0]).Inputs[1].Side);
        Assert.True(state.Undo());
        Assert.Equal(Sign.Plus, Assert.IsType<SumElement>(state.Diagram.Elements[0]).Inputs[0].Sign);
    }

    [Fact]
    public void SumInputCount_RemovingConnectedInputRequiresConfirmationAndDisconnectsOnApproval()
    {
        EditorState state = new(TestTexts.Instance);
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", default))
            .AddElement(new SumElement("e2", "S1", default,
                [new(Sign.Plus, Side.Left), new(Sign.Plus, Side.Bottom), new(Sign.Minus, Side.Top)], Orientation.Right))
            .Connect(PortRef.Out("e1"), PortRef.In("e2", 2));
        state.Apply(_ => diagram, "Wczytaj schemat");

        Assert.False(state.SetSumInputCount("e2", 2, confirmDisconnect: false, out bool requiresConfirmation));
        Assert.True(requiresConfirmation);
        Assert.Equal(3, Assert.IsType<SumElement>(state.Diagram.Elements[1]).Inputs.Length);
        Assert.Single(state.Diagram.Wires);

        Assert.True(state.SetSumInputCount("e2", 2, confirmDisconnect: true, out requiresConfirmation));

        Assert.False(requiresConfirmation);
        Assert.Equal(2, Assert.IsType<SumElement>(state.Diagram.Elements[1]).Inputs.Length);
        Assert.Empty(state.Diagram.Wires);
        Assert.True(state.Undo());
        Assert.Equal(diagram.Wires, state.Diagram.Wires);
        Assert.Equal(3, Assert.IsType<SumElement>(state.Diagram.Elements[1]).Inputs.Length);
    }

    [Fact]
    public void SumInputCount_OnlyAllowsTwoToFourInputs()
    {
        EditorState state = new(TestTexts.Instance);
        state.Apply(diagram => diagram.AddElement(new SumElement("e1", "S1", default,
            [new(Sign.Plus, Side.Left), new(Sign.Plus, Side.Bottom)], Orientation.Right)), "Dodaj sumator");

        Assert.False(state.SetSumInputCount("e1", 1, confirmDisconnect: true, out _));
        Assert.False(state.SetSumInputCount("e1", 5, confirmDisconnect: true, out _));
        Assert.Equal(2, Assert.IsType<SumElement>(Assert.Single(state.Diagram.Elements)).Inputs.Length);
    }

    [Fact]
    public void FlipSelectedBlock_ChangesPortGeometryAndWireRoutes_AndCanUndo()
    {
        EditorState state = new(TestTexts.Instance);
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("e1", "U", default))
            .AddElement(new BlockElement("e2", "G1", new GridPoint(6, 0), "2", Orientation.Right))
            .AddElement(new OutputElement("e3", "Y", new GridPoint(16, 0)))
            .Connect(PortRef.Out("e1"), PortRef.In("e2"))
            .Connect(PortRef.Out("e2"), PortRef.In("e3"));
        state.Apply(_ => diagram, "Wczytaj schemat");
        state.SelectElement("e2");
        GridPoint originalInput = new ElementGeometry(diagram.Elements[1]).PortPosition(PortRef.In("e2"));
        GridPoint originalOutput = new ElementGeometry(diagram.Elements[1]).PortPosition(PortRef.Out("e2"));
        int[][] originalRoutes = diagram.Wires.Select(wire => WireRouter.Route(diagram, wire).SelectMany(point => new[] { point.X, point.Y }).ToArray()).ToArray();
        string originalRouteText = string.Join("|", originalRoutes.Select(route => string.Join(",", route)));

        Assert.True(state.FlipSelectedElements());

        BlockElement flipped = Assert.IsType<BlockElement>(state.Diagram.Elements[1]);
        Assert.Equal(Orientation.Left, flipped.Orientation);
        Assert.Equal(originalOutput, new ElementGeometry(flipped).PortPosition(PortRef.In("e2")));
        Assert.Equal(originalInput, new ElementGeometry(flipped).PortPosition(PortRef.Out("e2")));
        string flippedRouteText = string.Join("|", state.Diagram.Wires.Select(wire => string.Join(",", WireRouter.Route(state.Diagram, wire)
            .SelectMany(point => new[] { point.X, point.Y }))));
        Assert.NotEqual(originalRouteText, flippedRouteText);

        Assert.True(state.Undo());
        Assert.Equal(Orientation.Right, Assert.IsType<BlockElement>(state.Diagram.Elements[1]).Orientation);
        string restoredRouteText = string.Join("|", state.Diagram.Wires.Select(wire => string.Join(",", WireRouter.Route(state.Diagram, wire)
            .SelectMany(point => new[] { point.X, point.Y }))));
        Assert.Equal(originalRouteText, restoredRouteText);
    }

    [Fact]
    public void FlipSelectedElements_TogglesFourDirectionsAndSkipsOtherTypes()
    {
        EditorState state = new(TestTexts.Instance);
        state.Apply(diagram => diagram
            .AddElement(new BlockElement("e1", "G1", default, null, Orientation.Up))
            .AddElement(new SumElement("e2", "S1", default, [new(Sign.Plus, Side.Left)], Orientation.Down)), "Dodaj elementy");
        state.SetSelection(["e1", "e2"]);

        Assert.True(state.FlipSelectedElements());

        Assert.Equal(Orientation.Down, Assert.IsType<BlockElement>(state.Diagram.Elements[0]).Orientation);
        Assert.Equal(Orientation.Up, Assert.IsType<SumElement>(state.Diagram.Elements[1]).Orientation);
    }

    [Fact]
    public void ElementProperties_RenameAndOrientationChangesAreUndoable()
    {
        EditorState state = new(TestTexts.Instance);
        state.Apply(diagram => diagram.AddElement(new BlockElement("e1", "G1", default, null, Orientation.Right)), "Dodaj blok");

        Assert.True(state.RenameElement("e1", "H1", out string? error));
        Assert.Null(error);
        Assert.True(state.SetElementOrientation("e1", Orientation.Up, out error));
        Assert.Null(error);
        Assert.Equal("H1", state.Diagram.Elements[0].Name);
        Assert.Equal(Orientation.Up, Assert.IsType<BlockElement>(state.Diagram.Elements[0]).Orientation);
        Assert.True(state.Undo());
        Assert.Equal(Orientation.Right, Assert.IsType<BlockElement>(state.Diagram.Elements[0]).Orientation);
        Assert.True(state.Undo());
        Assert.Equal("G1", state.Diagram.Elements[0].Name);
    }

    [Fact]
    public void ElementProperties_BlockValueRejectsInvalidExpressionAndAcceptsSymbolicValue()
    {
        EditorState state = new(TestTexts.Instance);
        state.Apply(diagram => diagram.AddElement(new BlockElement("e1", "G1", default, null, Orientation.Right)), "Dodaj blok");

        Assert.False(state.SetBlockValue("e1", "1/(s+", out string? error));
        Assert.NotNull(error);
        Assert.Null(Assert.IsType<BlockElement>(state.Diagram.Elements[0]).Value);
        Assert.True(state.SetBlockValue("e1", "10/(s+1)", out error));
        Assert.Null(error);
        Assert.Equal("10/(s+1)", Assert.IsType<BlockElement>(state.Diagram.Elements[0]).Value);
        Assert.True(state.SetBlockValue("e1", " ", out error));
        Assert.Null(error);
        Assert.Null(Assert.IsType<BlockElement>(state.Diagram.Elements[0]).Value);
    }

    [Fact]
    public void AddQuickChainElement_U_S_G_G_Y_BuildsConnectedChainWithExpectedPositions()
    {
        EditorState state = new(TestTexts.Instance);
        (EditorTool Tool, string Name, Type Type)[] actions =
        [
            (EditorTool.AddInput, "U", typeof(InputElement)),
            (EditorTool.AddSum, "S1", typeof(SumElement)),
            (EditorTool.AddBlock, "G1", typeof(BlockElement)),
            (EditorTool.AddBlock, "G2", typeof(BlockElement)),
            (EditorTool.AddOutput, "Y", typeof(OutputElement)),
        ];
        GridPoint cursorPosition = new(3, 5);

        foreach ((EditorTool tool, string name, Type type) in actions)
        {
            Assert.True(state.AddQuickChainElement(tool, cursorPosition, out string? error));
            Assert.Null(error);
            Assert.Equal(type, state.Diagram.Elements[^1].GetType());
            Assert.Equal(name, state.Diagram.Elements[^1].Name);
            cursorPosition = new GridPoint(cursorPosition.X + 8, cursorPosition.Y);
        }

        Assert.Equal(5, state.Diagram.Elements.Length);
        Assert.Equal(4, state.Diagram.Wires.Length);
        for (int index = 0; index < state.Diagram.Elements.Length; index++)
        {
            Assert.Equal(new GridPoint(3 + (index * 8), 5), state.Diagram.Elements[index].Position);
        }

        Assert.Equal(state.Diagram.Elements.Take(4).Select(element => PortRef.Out(element.Id)), state.Diagram.Wires.Select(wire => wire.From));
        Assert.Equal(state.Diagram.Elements.Skip(1).Select(element => PortRef.In(element.Id)), state.Diagram.Wires.Select(wire => wire.To));
        Assert.Equal(state.Diagram.Elements[^1].Id, Assert.Single(state.Selection));
        Assert.True(state.Undo());
        Assert.Equal(4, state.Diagram.Elements.Length);
        Assert.Equal(3, state.Diagram.Wires.Length);
    }

    [Fact]
    public void AddQuickChainElement_WithoutSelectionUsesCursorAndWithSelectedBlockKeepsOrientation()
    {
        EditorState state = new(TestTexts.Instance);
        Assert.True(state.AddQuickChainElement(EditorTool.AddBlock, new GridPoint(2, 4), out _));
        Assert.Equal(new GridPoint(2, 4), state.Diagram.Elements[0].Position);

        state.SetElementOrientation(state.Diagram.Elements[0].Id, Orientation.Left, out _);
        Assert.True(state.AddQuickChainElement(EditorTool.AddBlock, default, out _));

        BlockElement next = Assert.IsType<BlockElement>(state.Diagram.Elements[^1]);
        Assert.Equal(Orientation.Left, next.Orientation);
        Assert.Equal(new GridPoint(10, 4), next.Position);
        Assert.Equal("H1", next.Name);
        Assert.Equal(PortRef.Out(state.Diagram.Elements[0].Id), Assert.Single(state.Diagram.Wires).From);
        Assert.Equal(PortRef.In(next.Id), state.Diagram.Wires[0].To);
    }
}
