using System.Collections.Immutable;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;

namespace BlokLab.WinForms.Printing;

/// <summary>
/// What the printout of a solution contains, in order (the twin of the website's <c>SolutionPrint.razor</c>): the title, the
/// diagram, and for every pair of output and input the result, the steps of the transformation with a picture after each,
/// the Mason formula and the equations. Pure: no window and no printer, so the content is tested directly.
/// </summary>
public static class SolutionPrintModel
{
    /// <summary>The items of the printout of <paramref name="transfers"/>, the solutions of <paramref name="diagram"/>.</summary>
    public static ImmutableArray<PrintItem> Build(Diagram diagram, IEnumerable<TransferSolutions> transfers)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentNullException.ThrowIfNull(transfers);
        var items = ImmutableArray.CreateBuilder<PrintItem>();
        items.Add(new PrintItem.Heading(Ui.PrintTitle, 1));
        if (!string.IsNullOrWhiteSpace(diagram.Title))
        {
            items.Add(new PrintItem.Line(diagram.Title, Muted: true));
        }

        items.Add(new PrintItem.Heading(Ui.PrintDiagram, 2));
        items.Add(new PrintItem.Picture(diagram, [], []));
        foreach (TransferSolutions transfer in transfers)
        {
            items.Add(new PrintItem.Heading(string.Format(Ui.PrintTransfer, string.Format(Ui.SolutionPairName, transfer.OutputName, transfer.InputName)), 2));
            if (transfer.Equation is { } equation)
            {
                items.Add(new PrintItem.Formula(equation));
                if (transfer.EquationWithValues is { } withValues)
                {
                    items.Add(new PrintItem.Formula(withValues));
                }
            }

            if (transfer.Reduction is Solution reduction)
            {
                items.Add(new PrintItem.Heading(Ui.PrintMethodReduction, 3));
                foreach (SolutionStep step in reduction.Steps)
                {
                    items.Add(new PrintItem.Heading(string.Format(Ui.SolutionStepCardTitle, step.Number, step.Title), 4));
                    items.Add(new PrintItem.Prose(step.Body));
                    items.AddRange(step.Formulas.Select(formula => new PrintItem.Formula(formula)));
                    if (step.Snapshot is Diagram snapshot)
                    {
                        items.Add(new PrintItem.Picture(snapshot, step.Highlights.Added, step.Highlights.Changed));
                    }
                }
            }

            items.Add(new PrintItem.Heading(Ui.PrintMethodMason, 3));
            AddSolution(items, transfer.Mason);
            items.Add(new PrintItem.Heading(Ui.PrintMethodEquations, 3));
            if (transfer.Substitution is Solution substitution)
            {
                AddSolution(items, substitution);
            }

            AddSolution(items, transfer.Equations);
            if (!transfer.VerifiedMethods.IsEmpty)
            {
                items.Add(new PrintItem.Line(string.Format(Ui.StatusLine, Ui.SolutionVerifiedByTitle, string.Join(", ", transfer.VerifiedMethods)), Muted: true));
            }
        }

        return items.ToImmutable();
    }

    // SolutionView.razor: title, method, the agreeing methods, numbered steps, the result and warnings.
    private static void AddSolution(ImmutableArray<PrintItem>.Builder items, Solution solution)
    {
        items.Add(new PrintItem.Heading(solution.Title, 4));
        items.Add(new PrintItem.Line(solution.Method, Muted: true));
        if (!solution.VerifiedBy.IsEmpty)
        {
            items.Add(new PrintItem.Line(string.Format(Ui.StatusLine, Ui.SolutionVerifiedByTitle, string.Join(", ", solution.VerifiedBy)), Muted: true));
        }

        foreach (SolutionStep step in solution.Steps)
        {
            items.Add(new PrintItem.Line($"{step.Number}. {step.Title}"));
            items.Add(new PrintItem.Prose(step.Body));
            items.AddRange(step.Formulas.Select(formula => new PrintItem.Formula(formula)));
        }

        items.Add(new PrintItem.Line(Ui.SolutionResultTitle));
        items.Add(new PrintItem.Formula(solution.Result));
        if (!solution.Warnings.IsEmpty)
        {
            items.Add(new PrintItem.Line(Ui.SolutionWarningsTitle));
            items.AddRange(solution.Warnings.Select(warning => new PrintItem.Line(warning)));
        }
    }
}
