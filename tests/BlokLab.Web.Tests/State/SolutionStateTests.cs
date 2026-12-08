using BlokLab.Editing;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Web.State;

namespace BlokLab.Web.Tests.State;

public sealed class SolutionStateTests
{
    private const string Loop = "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n";

    private static (EditorState Editor, SolutionState Solutions) Create(string script)
    {
        EditorState editor = new(Ui.EditorTexts);
        editor.Load(AutoLayout.Arrange(BlokScriptParser.Parse(script)), "test");
        return (editor, new SolutionState(editor, Ui.EditorTexts));
    }

    [Fact]
    public void Solve_KeepsVerifiedResultsForEveryPair()
    {
        (EditorState editor, SolutionState solutions) = Create(Loop);
        int changes = 0;
        solutions.Changed += (_, _) => changes++;

        Assert.True(solutions.Solve());

        TransferSolutions transfer = Assert.Single(solutions.Transfers);
        Assert.Equal(("U", "Y"), (transfer.InputName, transfer.OutputName));
        string result = TextFormatter.Format(transfer.Mason.Result);
        Assert.Contains("G1", result, StringComparison.Ordinal);
        Assert.Contains("H1", result, StringComparison.Ordinal);
        Assert.Equal(2, transfer.Mason.VerifiedBy.Length);
        Assert.Same(editor.Diagram, solutions.SolvedDiagram);
        Assert.False(solutions.IsOutdated);
        Assert.Null(solutions.Error);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void EditAfterSolve_MarksResultsOutdatedUntilSolvedAgain()
    {
        (EditorState editor, SolutionState solutions) = Create(Loop);
        solutions.Solve();
        Element block = editor.Diagram.Elements.Single(element => element.Name == "G1");

        editor.Apply(diagram => diagram.MoveElement(block.Id, block.Position with { Y = block.Position.Y + 1 }), "przesuń");

        Assert.True(solutions.IsOutdated);
        Assert.Single(solutions.Transfers);

        solutions.Solve();
        Assert.False(solutions.IsOutdated);
    }

    [Fact]
    public void Solve_BlockedDiagram_StoresReasonInsteadOfResults()
    {
        (EditorState editor, SolutionState solutions) = Create("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\n");
        Wire toOutput = editor.Diagram.Wires.Single(wire => editor.Diagram.Elements.Single(element => element.Id == wire.To.ElementId).Name == "Y");
        editor.Apply(diagram => diagram.Disconnect(toOutput.Id), "usuń przewód");

        Assert.False(solutions.Solve());

        Assert.Empty(solutions.Transfers);
        Assert.Equal(DiagramCheck.Of(editor.Diagram).SolveBlockedReason, solutions.Error);
    }

    [Fact]
    public void Show_ChangesTabAndRaisesChangedOnlyOnChange()
    {
        (_, SolutionState solutions) = Create(Loop);
        int changes = 0;
        solutions.Changed += (_, _) => changes++;

        solutions.Show(SolutionTab.Mason);
        solutions.Show(SolutionTab.Mason);

        Assert.Equal(SolutionTab.Mason, solutions.Tab);
        Assert.Equal(1, changes);
    }
}
