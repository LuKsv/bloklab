using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tasks;

/// <summary>The first task type: a block diagram written in BlokScript, solved by Mason's formula and by the signal equations for every input and output.</summary>
public sealed class BlockDiagramTaskType : ITaskType
{
    /// <inheritdoc/>
    public string Id => "schemat";

    /// <inheritdoc/>
    public string Name => "Schemat blokowy";

    /// <inheritdoc/>
    public string Description => "Transmitancja układu ze schematu blokowego: wzór Masona i równania sygnałów.";

    /// <inheritdoc/>
    public string IconName => "block";

    /// <inheritdoc/>
    public string Route => "/";

    /// <inheritdoc/>
    public string Example => "wejścia: U\nwyjścia: Y\n\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n";

    /// <inheritdoc/>
    public TaskResult Solve(string input)
    {
        ArgumentNullException.ThrowIfNull(input);
        BlokScriptParseResult parsed = BlokScriptParser.ParseWithDiagnostics(input);
        if (parsed.Diagram is not Diagram diagram)
        {
            return TaskResult.Failure(parsed.Errors.Select(error => $"Wiersz {error.Line}: {error.Message}"));
        }

        CrossCheck.Verify(diagram);
        List<Solution> solutions = [];
        foreach (MasonResult result in MasonSolver.SolveAll(diagram))
        {
            solutions.Add(MasonExplainer.Explain(diagram, result));
            solutions.Add(CramerExplainer.Explain(diagram, result.InputName, result.OutputName));
        }

        return new TaskResult(solutions);
    }
}
