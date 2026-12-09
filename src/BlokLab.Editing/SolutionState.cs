using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;

namespace BlokLab.Editing;

/// <summary>
/// Runs the solvers for the editor's diagram and keeps the results. A later edit does not erase them;
/// it marks them outdated until the user solves again.
/// <paramref name="solver"/> replaces the real solvers in tests; null uses <see cref="TransferSolutions.SolveAll"/>.
/// </summary>
public sealed class SolutionState(EditorState editor, EditorTexts texts, Func<Diagram, ImmutableArray<TransferSolutions>>? solver = null)
{
    /// <summary>Raised when results, error or the chosen tab change.</summary>
    public event EventHandler? Changed;

    /// <summary>The diagram the current results belong to, or null before the first solve.</summary>
    public Diagram? SolvedDiagram { get; private set; }

    /// <summary>Solutions of every input → output pair of <see cref="SolvedDiagram"/>.</summary>
    public ImmutableArray<TransferSolutions> Transfers { get; private set; } = [];

    /// <summary>Index of the input → output pair shown in the Result tab.</summary>
    public int PairIndex { get; private set; }

    /// <summary>The pair shown in the Result tab, or null without results.</summary>
    public TransferSolutions? SelectedPair => Transfers.IsEmpty ? null : Transfers[PairIndex];

    /// <summary>Why the last solve produced no results (Polish), or null.</summary>
    public string? Error { get; private set; }

    /// <summary>Whether the last solve failed because the methods disagreed (a program error, not the user's).</summary>
    public bool IsInconsistent { get; private set; }

    /// <summary>The tab shown in the solution panel.</summary>
    public SolutionTab Tab { get; private set; } = SolutionTab.Result;

    /// <summary>Whether results exist but the diagram has changed since they were computed.</summary>
    public bool IsOutdated => SolvedDiagram is not null && !ReferenceEquals(SolvedDiagram, editor.Diagram);

    /// <summary>Solves the current diagram with both methods; on a blocked diagram stores the reason instead.</summary>
    /// <returns>True when results were produced.</returns>
    public bool Solve()
    {
        Diagram diagram = editor.Diagram;
        (string Input, string Output)? previousPair = SelectedPair is TransferSolutions selected ? (selected.InputName, selected.OutputName) : null;
        SolvedDiagram = diagram;
        Transfers = [];
        Error = null;
        IsInconsistent = false;
        if (BlockedReason(diagram) is string reason)
        {
            Error = reason;
        }
        else
        {
            try
            {
                Transfers = (solver ?? TransferSolutions.SolveAll)(diagram);
            }
            catch (InternalConsistencyException)
            {
                // Correctness first: when the two methods disagree no result is shown.
                Error = texts.SolutionInconsistent;
                IsInconsistent = true;
            }
        }

        // After solving again the same pair stays chosen when it still exists.
        int kept = previousPair is (string input, string output)
            ? Transfers.IndexOf(Transfers.FirstOrDefault(transfer => transfer.InputName == input && transfer.OutputName == output)!)
            : -1;
        PairIndex = Math.Max(kept, 0);
        Changed?.Invoke(this, EventArgs.Empty);
        return Error is null;
    }

    /// <summary>Chooses the input → output pair shown in the Result tab.</summary>
    public void SelectPair(int index)
    {
        if (index < 0 || index >= Transfers.Length || index == PairIndex)
        {
            return;
        }

        PairIndex = index;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Shows another tab of the solution panel.</summary>
    public void Show(SolutionTab tab)
    {
        if (Tab == tab)
        {
            return;
        }

        Tab = tab;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Why <paramref name="diagram"/> cannot be solved (Polish: empty, or the number of errors and the first one), or null.</summary>
    public string? BlockedReason(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        if (diagram.Elements.IsEmpty)
        {
            return texts.EditorSolveNeedsDiagram;
        }

        Issue[] errors = [.. DiagramValidator.Validate(diagram).Where(issue => issue.Severity == IssueSeverity.Error)];
        return errors.Length == 0 ? null : string.Format(texts.EditorSolveBlocked, errors.Length, errors[0].Message);
    }
}
