using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Pdf;

/// <summary>
/// A solution as blocks for <see cref="PdfFlowComposer"/> (LTR-025): the title, the method, every step with its heading
/// („3. Title”, „Dane”, „Wynik”, „Uwagi”, „Sprawdzenie: …”), the result formulas in a frame and the verdict of each check.
/// </summary>
public static class SolutionPdfBlocks
{
    /// <summary>The blocks of the whole solution, in order.</summary>
    public static IReadOnlyList<PdfBlock> Of(Solution solution)
    {
        ArgumentNullException.ThrowIfNull(solution);
        var blocks = new List<PdfBlock>
        {
            new PdfBlock.Heading(solution.Title, 2),
            new PdfBlock.Line("Metoda: " + solution.Method, Muted: true),
        };
        bool hasResult = false;
        foreach (SolutionStep step in solution.Steps)
        {
            blocks.Add(new PdfBlock.Heading(SolutionBlocks.Heading(step), 4));
            if (!step.Body.Segments.IsEmpty && step.Body.ToPlainText().Length > 0)
            {
                blocks.Add(new PdfBlock.Prose(step.Body));
            }

            blocks.AddRange(SolutionBlocks.Shown(step).Select(formula => new PdfBlock.Formula(formula)));
            if (step.Verdict is { } verdict)
            {
                blocks.Add(new PdfBlock.Line("→ " + verdict));
            }

            hasResult |= step.Kind == StepKind.Result;
        }

        if (!hasResult)
        {
            blocks.Add(new PdfBlock.Heading("Wynik", 4));
            blocks.Add(new PdfBlock.Formula(new MathNode.Boxed(solution.Result)));
        }

        if (!solution.Warnings.IsEmpty)
        {
            blocks.Add(new PdfBlock.Heading("Uwagi", 4));
            blocks.AddRange(solution.Warnings.Select(warning => new PdfBlock.Line("• " + warning)));
        }

        if (!solution.VerifiedBy.IsEmpty)
        {
            blocks.Add(new PdfBlock.Line("Sprawdzone metodami: " + string.Join(", ", solution.VerifiedBy), Muted: true));
        }

        return blocks;
    }
}
