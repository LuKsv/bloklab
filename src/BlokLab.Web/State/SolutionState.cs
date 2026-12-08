using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;

namespace BlokLab.Web.State;

/// <summary>
/// Runs the solvers for the editor's diagram and keeps the results. A later edit does not erase them;
/// it marks them outdated until the user solves again.
/// </summary>
public sealed class SolutionState(EditorState editor)
{
    /// <summary>Raised when results, error or the chosen tab change.</summary>
    public event EventHandler? Changed;

    /// <summary>The diagram the current results belong to, or null before the first solve.</summary>
    public Diagram? SolvedDiagram { get; private set; }

    /// <summary>Solutions of every input → output pair of <see cref="SolvedDiagram"/>.</summary>
    public ImmutableArray<TransferSolutions> Transfers { get; private set; } = [];

    /// <summary>Why the last solve produced no results (Polish), or null.</summary>
    public string? Error { get; private set; }

    /// <summary>The tab shown in the solution panel.</summary>
    public SolutionTab Tab { get; private set; } = SolutionTab.Result;

    /// <summary>Whether results exist but the diagram has changed since they were computed.</summary>
    public bool IsOutdated => SolvedDiagram is not null && !ReferenceEquals(SolvedDiagram, editor.Diagram);

    /// <summary>Solves the current diagram with both methods; on a blocked diagram stores the reason instead.</summary>
    /// <returns>True when results were produced.</returns>
    public bool Solve()
    {
        Diagram diagram = editor.Diagram;
        DiagramCheck check = DiagramCheck.Of(diagram);
        SolvedDiagram = diagram;
        Transfers = [];
        Error = null;
        if (!check.CanSolve)
        {
            Error = check.SolveBlockedReason;
        }
        else
        {
            try
            {
                Transfers = TransferSolutions.SolveAll(diagram);
            }
            catch (InternalConsistencyException)
            {
                // Correctness first: when the two methods disagree no result is shown.
                Error = Ui.SolutionInconsistent;
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return Error is null;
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
}
