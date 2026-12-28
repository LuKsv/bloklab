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
    /// <summary>Solves every task in its order, with the steps of the classes.</summary>
    // Rozwiązuje wszystkie zadania.
    public static IReadOnlyList<SolvedSetTask> SolveAll(IEnumerable<SetTask> tasks) => SolveAll(tasks, DetailLevel.Normal);

    /// <summary>Solves every task in its order with the steps of <paramref name="level"/> (LDZ-020).</summary>
    // Rozwiązuje wszystkie zadania na wybranym poziomie.
    public static IReadOnlyList<SolvedSetTask> SolveAll(IEnumerable<SetTask> tasks, DetailLevel level)
    {
        // Zadania nie mogą być null.
        ArgumentNullException.ThrowIfNull(tasks);
        // Każde po kolei.
        return [.. tasks.Select(task => Solve(task, level))];
    }

    /// <summary>Solves one task with the steps of the classes; a failed one carries the Polish reason.</summary>
    // Rozwiązuje jedno zadanie.
    public static SolvedSetTask Solve(SetTask task) => Solve(task, DetailLevel.Normal);

    /// <summary>
    /// Solves one task with the steps of <paramref name="level"/>: an original shows every step unless the level is
    /// <see cref="DetailLevel.Brief"/>, as in the window; a failed task carries the Polish reason.
    /// </summary>
    // Rozwiązuje jedno zadanie na wybranym poziomie.
    public static SolvedSetTask Solve(SetTask task, DetailLevel level)
    {
        // Zadanie nie może być null.
        ArgumentNullException.ThrowIfNull(task);
        // Tekst zadania.
        string text = task.Text;
        // Równanie…
        if (OdeParser.TryParse(text, out OdeTask? ode, out var odeError))
        {
            // …w blokach jak na zajęciach.
            return OdeExplainer.TryExplain(ode, level, out OdeSolution? solution, out string? error)
                // Rozwiązane (z równaniem jak wpisano).
                ? new SolvedSetTask(task, solution.Solution, solution.WithTypedEquation(ode.Typed), null)
                // Nie da się.
                : new SolvedSetTask(task, null, null, error);
        }

        // Funkcja F(s)…
        if (TaskSFunctionParser.TryParse(text, out SFunctionTask? original, out _))
        {
            // …oryginał.
            return OriginalOf(original, level, out Solution? solution, out string? error)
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

    /// <summary>The steps of an original as the window shows them at <paramref name="level"/>: all of them, or the brief ones.</summary>
    // Oryginał na poziomie: krótko albo wszystkie kroki.
    public static bool OriginalOf(SFunctionTask task, DetailLevel level, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Solution? solution, [System.Diagnostics.CodeAnalysis.NotNullWhen(false)] out string? error) =>
        level == DetailLevel.Brief ? OriginalExplainer.TryExplain(task, level, out solution, out error) : OriginalExplainer.TryExplain(task, out solution, out error);
}
