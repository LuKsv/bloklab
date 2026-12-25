// Biblioteki: budowanie tekstu i wzory.
using System.Text;
using BlokLab.Algebra.Display;

// Przestrzeń nazw rozwiązań.
namespace BlokLab.Engine.Solutions;

/// <summary>Writes a solution as Markdown: a heading per step, formulas as <c>$…$</c> and <c>$$…$$</c> (LaTeX inside).</summary>
// Zapis rozwiązania w Markdownie (wzory w LaTeX-u).
public static class SolutionMarkdownWriter
{
    /// <summary>Formats the title, method, numbered steps with formulas, the result and the notes.</summary>
    // Zapisuje rozwiązanie.
    public static string Write(Solution solution)
    {
        // Rozwiązanie musi być podane.
        ArgumentNullException.ThrowIfNull(solution);
        // Tekst wynikowy.
        StringBuilder text = new();
        // Tytuł.
        text.Append("# ").AppendLine(solution.Title).AppendLine();
        // Metoda.
        text.Append("**Metoda:** ").AppendLine(solution.Method);
        // Każdy krok.
        foreach (SolutionStep step in solution.Steps)
        {
            // Nagłówek kroku.
            text.AppendLine().Append("## ").AppendLine(SolutionBlocks.Heading(step)).AppendLine();
            // Opis kroku.
            string body = Body(step.Body);
            // Gdy nie jest pusty.
            if (body.Length > 0)
            {
                // Dopisujemy opis.
                text.AppendLine(body).AppendLine();
            }

            // Każdy wzór.
            foreach (MathNode formula in SolutionBlocks.Shown(step))
            {
                // Wzór w $$.
                AppendBlock(text, formula);
            }

            // Werdykt, gdy jest.
            if (step.Verdict is { } verdict)
            {
                // Werdykt kursywą.
                text.Append('*').Append(verdict).AppendLine("*").AppendLine();
            }
        }

        // Bez kroku z wynikiem.
        if (!solution.Steps.Any(step => step.Kind == StepKind.Result))
        {
            // Nagłówek wyniku.
            text.AppendLine().AppendLine("## Wynik").AppendLine();
            // Wynik.
            AppendBlock(text, solution.Result);
        }

        // Ostrzeżenia, gdy są.
        if (!solution.Warnings.IsEmpty)
        {
            // Nagłówek.
            text.AppendLine().AppendLine("## Uwagi").AppendLine();
            // Każde ostrzeżenie.
            foreach (string warning in solution.Warnings)
            {
                // Punkt listy.
                text.Append("- ").AppendLine(warning);
            }
        }

        // Metody sprawdzenia, gdy są.
        if (!solution.VerifiedBy.IsEmpty)
        {
            // Linia z metodami.
            text.AppendLine().Append("**Sprawdzone metodami:** ").AppendLine(string.Join(", ", solution.VerifiedBy));
        }

        // Tekst bez podwójnych pustych linii.
        return CollapseBlankLines(text.ToString()).TrimEnd();
    }

    // Two blank lines in a row (after a formula, before a heading) become one.
    private static string CollapseBlankLines(string text) =>
        string.Join(Environment.NewLine, text.Split(Environment.NewLine).Aggregate(new List<string>(), (lines, line) =>
        {
            if (line.Length > 0 || lines.Count == 0 || lines[^1].Length > 0)
            {
                lines.Add(line);
            }

            return lines;
        }));

    // Wzór blokowy w $$.
    private static void AppendBlock(StringBuilder text, MathNode formula) =>
        text.AppendLine("$$").AppendLine(LatexFormatter.Format(formula)).AppendLine("$$").AppendLine();

    // Text with inline formulas in $…$ and block formulas in $$…$$ on their own lines.
    private static string Body(RichText body)
    {
        // Wynik.
        StringBuilder text = new();
        // Każdy fragment.
        foreach (RichText.Segment segment in body.Segments)
        {
            // Zapis zależny od rodzaju.
            switch (segment)
            {
                // Tekst.
                case RichText.TextSegment plain:
                    // Bez zmian.
                    text.Append(plain.Text);
                    // Koniec przypadku.
                    break;
                // Wzór blokowy.
                case RichText.MathSegment { Mode: MathDisplayMode.Block } block:
                    // W $$ w osobnych liniach.
                    text.AppendLine().AppendLine().AppendLine("$$").AppendLine(LatexFormatter.Format(block.Node)).Append("$$");
                    // Pusta linia.
                    text.AppendLine();
                    // Koniec przypadku.
                    break;
                // Wzór w linii.
                case RichText.MathSegment inline:
                    // W $ … $.
                    text.Append('$').Append(LatexFormatter.Format(inline.Node)).Append('$');
                    // Koniec przypadku.
                    break;
                // Odwołanie.
                case RichText.ReferenceSegment reference:
                    // Podpis.
                    text.Append(reference.Label);
                    // Koniec przypadku.
                    break;
                // Pogrubienie.
                case RichText.StrongSegment strong:
                    // W ** … **.
                    text.Append("**").Append(strong.Text).Append("**");
                    // Koniec przypadku.
                    break;
                // Nieznany fragment.
                default:
                    // Błąd programu.
                    throw new InvalidOperationException($"Unknown rich text segment {segment.GetType().Name}.");
            }
        }

        // Tekst bez spacji z brzegów.
        return text.ToString().Trim();
    }
}
