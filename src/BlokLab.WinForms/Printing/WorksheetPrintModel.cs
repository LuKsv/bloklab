// Biblioteka kolekcji niezmiennych; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams.Generator;

// Przestrzeń nazw wydruku.
namespace BlokLab.WinForms.Printing;

/// <summary>
/// A worksheet to print (GEN-003): numbered tasks drawn by <see cref="ProblemGenerator"/>, each with its diagram and the question, and
/// after a page break the answer key with the transfer function of every task.
/// </summary>
// Karta pracy z zadaniami i kluczem (klasa statyczna).
public static class WorksheetPrintModel
{
    /// <summary>The largest number of tasks on one worksheet.</summary>
    // Najwięcej zadań.
    public const int MaximumTasks = 20;

    /// <summary>Draws <paramref name="count"/> tasks of <paramref name="level"/> with the seeds <paramref name="firstSeed"/>, <paramref name="firstSeed"/> + 1, ….</summary>
    // Losuje zadania (ze stałym ziarnem).
    public static ImmutableArray<GeneratedProblem> Draw(ProblemLevel level, int count, int firstSeed)
    {
        // Co najmniej jedno.
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        // Nie więcej niż limit.
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, MaximumTasks);
        // Zadania.
        return [.. Enumerable.Range(0, count).Select(index => ProblemGenerator.Generate(level, firstSeed + index))];
    }

    /// <summary>The printout: the tasks, a page break, the key.</summary>
    // Buduje pozycje wydruku.
    public static ImmutableArray<PrintItem> Build(IReadOnlyList<GeneratedProblem> problems)
    {
        // Zadania nie mogą być null.
        ArgumentNullException.ThrowIfNull(problems);
        // Co najmniej jedno.
        ArgumentOutOfRangeException.ThrowIfZero(problems.Count);
        // Tytuł i wstęp.
        var items = new List<PrintItem> { new PrintItem.Heading(Ui.WorksheetTitle, 1), new PrintItem.Line(Ui.WorksheetLead, Muted: true) };
        // Dla każdego zadania…
        for (int index = 0; index < problems.Count; index++)
        {
            // …zadanie…
            GeneratedProblem problem = problems[index];
            // …nagłówek…
            items.Add(new PrintItem.Heading(TaskHeading(index), 2));
            // …pytanie…
            items.Add(new PrintItem.Line(Question(problem)));
            // …schemat.
            items.Add(new PrintItem.Picture(problem.Diagram, [], []));
        }

        // Nowa strona.
        items.Add(new PrintItem.PageBreak());
        // Nagłówek klucza.
        items.Add(new PrintItem.Heading(Ui.WorksheetKeyTitle, 1));
        // Dla każdego zadania…
        for (int index = 0; index < problems.Count; index++)
        {
            // …zadanie…
            GeneratedProblem problem = problems[index];
            // …nagłówek…
            items.Add(new PrintItem.Heading(TaskHeading(index), 3));
            // …odpowiedź.
            items.Add(new PrintItem.Formula(MathNode.EquationOf(
                new MathNode.Text($"{problem.OutputName}/{problem.InputName}"),
                DisplayBuilder.FromRational(problem.Answer))));
        }

        // Pozycje.
        return [.. items];
    }

    // Nagłówek zadania.
    private static string TaskHeading(int index) => string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.WorksheetTask, index + 1);

    // Pytanie.
    private static string Question(GeneratedProblem problem) =>
        string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.WorksheetQuestion, problem.OutputName, problem.InputName);
}
