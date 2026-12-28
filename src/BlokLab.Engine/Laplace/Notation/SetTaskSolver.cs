// Biblioteki: rozwiązania, równania różniczkowe i oryginały.
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw zapisu zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Notation;

/// <summary>
/// Solves the tasks of a set (LDZ-018) the way the window „Transformata Laplace’a” does: an F(s) gives its original, several
/// equations after semicolons a system, otherwise one differential equation in the blocks of the classes (Normal level).
/// </summary>
// Rozwiązuje zadania zestawu.
public static class SetTaskSolver
{
    /// <summary>Solves every task in its order.</summary>
    // Rozwiązuje wszystkie zadania.
    public static IReadOnlyList<SolvedSetTask> SolveAll(IEnumerable<SetTask> tasks)
    {
        // Zadania nie mogą być null.
        ArgumentNullException.ThrowIfNull(tasks);
        // Każde po kolei.
        return [.. tasks.Select(Solve)];
    }

    /// <summary>Solves one task; a failed one carries the Polish reason.</summary>
    // Rozwiązuje jedno zadanie.
    public static SolvedSetTask Solve(SetTask task)
    {
        // Zadanie nie może być null.
        ArgumentNullException.ThrowIfNull(task);
        // Tekst zadania.
        string text = task.Text;
        // Równanie…
        if (OdeParser.TryParse(text, out OdeTask? ode, out var odeError))
        {
            // …w blokach jak na zajęciach.
            return OdeExplainer.TryExplain(ode, DetailLevel.Normal, out OdeSolution? solution, out string? error)
                // Rozwiązane (z równaniem jak wpisano).
                ? new SolvedSetTask(task, solution.Solution, solution.WithTypedEquation(ode.Typed), null)
                // Nie da się.
                : new SolvedSetTask(task, null, null, error);
        }

        // Funkcja F(s)…
        if (TaskSFunctionParser.TryParse(text, out SFunctionTask? original, out _))
        {
            // …oryginał.
            return OriginalExplainer.TryExplain(original, out Solution? solution, out string? error)
                // Rozwiązane.
                ? new SolvedSetTask(task, solution, null, null)
                // Nie da się.
                : new SolvedSetTask(task, null, null, error);
        }

        // Układ równań…
        if (OdeParser.TryParseSystem(text, out OdeSystem? system, out _) && system.Equations.Length > 1)
        {
            // …wzorami Cramera.
            return OdeSystemSolver.TrySolve(system, out Solution? solution, out string? error)
                // Rozwiązane.
                ? new SolvedSetTask(task, solution, null, null)
                // Nie da się.
                : new SolvedSetTask(task, null, null, error);
        }

        // Błąd zapisu równania.
        return new SolvedSetTask(task, null, null, odeError.Message);
    }
}
