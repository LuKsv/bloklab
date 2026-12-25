// Biblioteki potrzebne temu typowi zadania.
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw typów zadań.
namespace BlokLab.Engine.Tasks;

/// <summary>The first task type: a block diagram written in BlokScript, solved by Mason's formula and by the signal equations for every input and output.</summary>
// Typ zadania: schemat blokowy (Mason i równania). Implementuje interfejs ITaskType.
public sealed class BlockDiagramTaskType : ITaskType
{
    /// <inheritdoc/>
    // Identyfikator typu.
    public string Id => "schemat";

    /// <inheritdoc/>
    // Nazwa typu.
    public string Name => "Schemat blokowy";

    /// <inheritdoc/>
    // Opis typu.
    public string Description => "Transmitancja układu ze schematu blokowego: wzór Masona i równania sygnałów.";

    /// <inheritdoc/>
    // Nazwa ikony.
    public string IconName => "block";

    /// <inheritdoc/>
    // Adres strony.
    public string Route => "/";

    /// <inheritdoc/>
    // Przykładowe dane.
    public string Example => "wejścia: U\nwyjścia: Y\n\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n";

    /// <inheritdoc/>
    // Rozwiązuje zadanie z tekstu.
    public TaskResult Solve(string input)
    {
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(input);
        // Parsujemy BlokScript.
        BlokScriptParseResult parsed = BlokScriptParser.ParseWithDiagnostics(input);
        // Błędny zapis.
        if (parsed.Diagram is not Diagram diagram)
        {
            // Błędy z numerami wierszy.
            return TaskResult.Failure(parsed.Errors.Select(error => $"Wiersz {error.Line}: {error.Message}"));
        }

        // Sprawdzenie krzyżowe Mason kontra równania.
        CrossCheck.Verify(diagram);
        // Rozwiązania.
        List<Solution> solutions = [];
        // Każda para wejście–wyjście.
        foreach (MasonResult result in MasonSolver.SolveAll(diagram))
        {
            // Wzór Masona.
            solutions.Add(MasonExplainer.Explain(diagram, result));
            // Metoda Cramera (równania).
            solutions.Add(CramerExplainer.Explain(diagram, result.InputName, result.OutputName));
        }

        // Wynik.
        return new TaskResult(solutions);
    }
}
