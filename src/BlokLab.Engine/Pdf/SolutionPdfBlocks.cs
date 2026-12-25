// Biblioteki: wzory i rozwiązania.
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw PDF bez bibliotek zewnętrznych.
namespace BlokLab.Engine.Pdf;

/// <summary>
/// A solution as blocks for <see cref="PdfFlowComposer"/> (LTR-025): the title, the method, every step with its heading
/// („3. Title”, „Dane”, „Wynik”, „Uwagi”, „Sprawdzenie: …”), the result formulas in a frame and the verdict of each check.
/// </summary>
// Zamienia rozwiązanie na elementy PDF.
public static class SolutionPdfBlocks
{
    /// <summary>The blocks of the whole solution, in order.</summary>
    // Elementy PDF jednego rozwiązania.
    public static IReadOnlyList<PdfBlock> Of(Solution solution) => Of(solution, null);

    /// <summary>The blocks of a solution with the pictures of the steps made by <paramref name="picture"/> (null: none).</summary>
    // Bloki rozwiązania z rysunkami kroków.
    public static IReadOnlyList<PdfBlock> Of(Solution solution, Func<object, PdfBlock?>? picture)
    {
        // Rozwiązanie musi być podane.
        ArgumentNullException.ThrowIfNull(solution);
        // Tytuł i metoda.
        var blocks = new List<PdfBlock>
        {
            // Tytuł.
            new PdfBlock.Heading(solution.Title, 2),
            // Metoda wyszarzona.
            new PdfBlock.Line("Metoda: " + solution.Method, Muted: true),
        };
        // Czy jest krok z wynikiem.
        bool hasResult = false;
        // Każdy krok.
        foreach (SolutionStep step in solution.Steps)
        {
            // Nagłówek kroku.
            blocks.Add(new PdfBlock.Heading(SolutionBlocks.Heading(step), 4));
            // Opis, gdy nie jest pusty.
            if (!step.Body.Segments.IsEmpty && step.Body.ToPlainText().Length > 0)
            {
                // Akapit.
                blocks.Add(new PdfBlock.Prose(step.Body));
            }

            // Rysunek kroku, gdy umiemy go narysować.
            if (step.Snapshot is { } snapshot && picture?.Invoke(snapshot) is { } drawing)
            {
                // Rysunek.
                blocks.Add(drawing);
            }

            // Wzory kroku.
            blocks.AddRange(SolutionBlocks.Shown(step).Select(formula => new PdfBlock.Formula(formula)));
            // Werdykt sprawdzenia, gdy jest.
            if (step.Verdict is { } verdict)
            {
                // Linia z werdyktem.
                blocks.Add(new PdfBlock.Line("→ " + verdict));
            }

            // Zapamiętujemy krok z wynikiem.
            hasResult |= step.Kind == StepKind.Result;
        }

        // Bez kroku z wynikiem: dopisujemy wynik.
        if (!hasResult)
        {
            // Nagłówek.
            blocks.Add(new PdfBlock.Heading("Wynik", 4));
            // Wynik w ramce.
            blocks.Add(new PdfBlock.Formula(new MathNode.Boxed(solution.Result)));
        }

        // Ostrzeżenia, gdy są.
        if (!solution.Warnings.IsEmpty)
        {
            // Nagłówek.
            blocks.Add(new PdfBlock.Heading("Uwagi", 4));
            // Każde ostrzeżenie jako punkt.
            blocks.AddRange(solution.Warnings.Select(warning => new PdfBlock.Line("• " + warning)));
        }

        // Metody sprawdzenia, gdy są.
        if (!solution.VerifiedBy.IsEmpty)
        {
            // Linia z metodami.
            blocks.Add(new PdfBlock.Line("Sprawdzone metodami: " + string.Join(", ", solution.VerifiedBy), Muted: true));
        }

        // Elementy.
        return blocks;
    }
}
