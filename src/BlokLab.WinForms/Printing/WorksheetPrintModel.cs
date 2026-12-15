using System.Collections.Immutable;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams.Generator;

namespace BlokLab.WinForms.Printing;

/// <summary>
/// A worksheet to print (GEN-003): numbered tasks drawn by <see cref="ProblemGenerator"/>, each with its diagram and the question, and
/// after a page break the answer key with the transfer function of every task.
/// </summary>
public static class WorksheetPrintModel
{
    /// <summary>The largest number of tasks on one worksheet.</summary>
    public const int MaximumTasks = 20;

    /// <summary>Draws <paramref name="count"/> tasks of <paramref name="level"/> with the seeds <paramref name="firstSeed"/>, <paramref name="firstSeed"/> + 1, ….</summary>
    public static ImmutableArray<GeneratedProblem> Draw(ProblemLevel level, int count, int firstSeed)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, MaximumTasks);
        return [.. Enumerable.Range(0, count).Select(index => ProblemGenerator.Generate(level, firstSeed + index))];
    }

    /// <summary>The printout: the tasks, a page break, the key.</summary>
    public static ImmutableArray<PrintItem> Build(IReadOnlyList<GeneratedProblem> problems)
    {
        ArgumentNullException.ThrowIfNull(problems);
        ArgumentOutOfRangeException.ThrowIfZero(problems.Count);
        var items = new List<PrintItem> { new PrintItem.Heading(Ui.WorksheetTitle, 1), new PrintItem.Line(Ui.WorksheetLead, Muted: true) };
        for (int index = 0; index < problems.Count; index++)
        {
            GeneratedProblem problem = problems[index];
            items.Add(new PrintItem.Heading(TaskHeading(index), 2));
            items.Add(new PrintItem.Line(Question(problem)));
            items.Add(new PrintItem.Picture(problem.Diagram, [], []));
        }

        items.Add(new PrintItem.PageBreak());
        items.Add(new PrintItem.Heading(Ui.WorksheetKeyTitle, 1));
        for (int index = 0; index < problems.Count; index++)
        {
            GeneratedProblem problem = problems[index];
            items.Add(new PrintItem.Heading(TaskHeading(index), 3));
            items.Add(new PrintItem.Formula(MathNode.EquationOf(
                new MathNode.Text($"{problem.OutputName}/{problem.InputName}"),
                DisplayBuilder.FromRational(problem.Answer))));
        }

        return [.. items];
    }

    private static string TaskHeading(int index) => string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.WorksheetTask, index + 1);

    private static string Question(GeneratedProblem problem) =>
        string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.WorksheetQuestion, problem.OutputName, problem.InputName);
}
