// Biblioteka kolekcji niezmiennych; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Solving;

// Przestrzeń nazw wydruku.
namespace BlokLab.WinForms.Printing;

/// <summary>
/// What the printout of a solution contains, in order (the twin of the website's <c>SolutionPrint.razor</c>): the title, the
/// diagram, and for every pair of output and input the result, the steps of the transformation with a picture after each,
/// the Mason formula and the equations. Pure: no window and no printer, so the content is tested directly.
/// </summary>
// Treść wydruku rozwiązania (klasa statyczna).
public static class SolutionPrintModel
{
    /// <summary>The items of the printout of <paramref name="transfers"/>, the solutions of <paramref name="diagram"/>.</summary>
    // Buduje pozycje wydruku.
    public static ImmutableArray<PrintItem> Build(Diagram diagram, IEnumerable<TransferSolutions> transfers)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Rozwiązania nie mogą być null.
        ArgumentNullException.ThrowIfNull(transfers);
        // Pozycje.
        var items = ImmutableArray.CreateBuilder<PrintItem>();
        // Tytuł.
        items.Add(new PrintItem.Heading(Ui.PrintTitle, 1));
        // Jest tytuł zadania…
        if (!string.IsNullOrWhiteSpace(diagram.Title))
        {
            // …dodajemy.
            items.Add(new PrintItem.Line(diagram.Title, Muted: true));
        }

        // Nagłówek schematu.
        items.Add(new PrintItem.Heading(Ui.PrintDiagram, 2));
        // Schemat.
        items.Add(new PrintItem.Picture(diagram, [], []));
        // Dla każdej pary…
        foreach (TransferSolutions transfer in transfers)
        {
            // …nagłówek…
            items.Add(new PrintItem.Heading(string.Format(Ui.PrintTransfer, string.Format(Ui.SolutionPairName, transfer.OutputName, transfer.InputName)), 2));
            // …jest wzór…
            if (transfer.Equation is { } equation)
            {
                // …wzór…
                items.Add(new PrintItem.Formula(equation));
                // …z wartościami…
                if (transfer.EquationWithValues is { } withValues)
                {
                    // …dodajemy.
                    items.Add(new PrintItem.Formula(withValues));
                }
            }

            // Redukcja…
            if (transfer.Reduction is Solution reduction)
            {
                // …nagłówek…
                items.Add(new PrintItem.Heading(Ui.PrintMethodReduction, 3));
                // …dla każdego kroku…
                foreach (SolutionStep step in reduction.Steps)
                {
                    // …nagłówek kroku…
                    items.Add(new PrintItem.Heading(string.Format(Ui.SolutionStepCardTitle, step.Number, step.Title), 4));
                    // …opis…
                    items.Add(new PrintItem.Prose(step.Body));
                    // …wzory…
                    items.AddRange(step.Formulas.Select(formula => new PrintItem.Formula(formula)));
                    // …rysunek…
                    if (step.Snapshot is Diagram snapshot)
                    {
                        // …dodajemy.
                        items.Add(new PrintItem.Picture(snapshot, step.Highlights.Added, step.Highlights.Changed));
                    }
                }
            }

            // Nagłówek Masona.
            items.Add(new PrintItem.Heading(Ui.PrintMethodMason, 3));
            // Mason.
            AddSolution(items, transfer.Mason);
            // Nagłówek równań.
            items.Add(new PrintItem.Heading(Ui.PrintMethodEquations, 3));
            // Podstawianie…
            if (transfer.Substitution is Solution substitution)
            {
                // …dodajemy.
                AddSolution(items, substitution);
            }

            // Cramer.
            AddSolution(items, transfer.Equations);
            // Zgodne metody…
            if (!transfer.VerifiedMethods.IsEmpty)
            {
                // …wiersz.
                items.Add(new PrintItem.Line(VerifiedText.Line(transfer.VerifiedMethods), Muted: true));
            }
        }

        // Pozycje.
        return items.ToImmutable();
    }

    // SolutionView.razor: title, method, the agreeing methods, numbered steps, the result and warnings.
    private static void AddSolution(ImmutableArray<PrintItem>.Builder items, Solution solution)
    {
        // Tytuł.
        items.Add(new PrintItem.Heading(solution.Title, 4));
        // Metoda.
        items.Add(new PrintItem.Line(solution.Method, Muted: true));
        // Zgodne metody…
        if (!solution.VerifiedBy.IsEmpty)
        {
            // …wiersz.
            items.Add(new PrintItem.Line(VerifiedText.Line(solution.VerifiedBy), Muted: true));
        }

        // Dla każdego kroku…
        foreach (SolutionStep step in solution.Steps)
        {
            // …nagłówek…
            items.Add(new PrintItem.Line($"{step.Number}. {step.Title}"));
            // …opis…
            items.Add(new PrintItem.Prose(step.Body));
            // …wzory.
            items.AddRange(step.Formulas.Select(formula => new PrintItem.Formula(formula)));
        }

        // Nagłówek wyniku.
        items.Add(new PrintItem.Line(Ui.SolutionResultTitle));
        // Wynik.
        items.Add(new PrintItem.Formula(solution.Result));
        // Ostrzeżenia…
        if (!solution.Warnings.IsEmpty)
        {
            // …nagłówek…
            items.Add(new PrintItem.Line(Ui.SolutionWarningsTitle));
            // …teksty.
            items.AddRange(solution.Warnings.Select(warning => new PrintItem.Line(warning)));
        }
    }
}
