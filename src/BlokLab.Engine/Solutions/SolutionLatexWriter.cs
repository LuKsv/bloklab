// Biblioteki: budowanie tekstu i wzory.
using System.Text;
using BlokLab.Algebra.Display;

// Przestrzeń nazw rozwiązań.
namespace BlokLab.Engine.Solutions;

/// <summary>
/// Writes a solution as a LaTeX fragment to paste into a document (needs <c>amsmath</c>): a subsection per step,
/// formulas in <c>align*</c>, inline formulas in <c>$…$</c>. Plain text is escaped.
/// </summary>
// Zapis rozwiązania w LaTeX-u.
public static class SolutionLatexWriter
{
    /// <summary>Formats the title, method, numbered steps with formulas, the result and the notes.</summary>
    // Zapisuje rozwiązanie.
    public static string Write(Solution solution)
    {
        // Rozwiązanie musi być podane.
        ArgumentNullException.ThrowIfNull(solution);
        // Tekst wynikowy.
        StringBuilder text = new();
        // Uwaga o pakiecie.
        text.AppendLine("% Wymaga pakietu amsmath.");
        // Tytuł.
        text.Append(@"\section*{").Append(Escape(solution.Title)).AppendLine("}");
        // Metoda.
        text.Append(@"\textbf{Metoda:} ").AppendLine(Escape(solution.Method));
        // Każdy krok.
        foreach (SolutionStep step in solution.Steps)
        {
            // Nagłówek kroku.
            text.AppendLine().Append(@"\subsection*{").Append(Escape(SolutionBlocks.Heading(step))).AppendLine("}");
            // Opis kroku.
            string body = Body(step.Body);
            // Gdy nie jest pusty.
            if (body.Length > 0)
            {
                // Dopisujemy opis.
                text.AppendLine(body);
            }

            // Wzory.
            AppendAlign(text, SolutionBlocks.Shown(step));
            // Werdykt, gdy jest.
            if (step.Verdict is { } verdict)
            {
                // Werdykt kursywą.
                text.Append(@"\textit{").Append(Escape(verdict)).AppendLine("}");
            }
        }

        // Bez kroku z wynikiem.
        if (!solution.Steps.Any(step => step.Kind == StepKind.Result))
        {
            // Nagłówek wyniku.
            text.AppendLine().AppendLine(@"\subsection*{Wynik}");
            // Wynik.
            AppendAlign(text, [solution.Result]);
        }

        // Ostrzeżenia, gdy są.
        if (!solution.Warnings.IsEmpty)
        {
            // Nagłówek i lista.
            text.AppendLine().AppendLine(@"\subsection*{Uwagi}").AppendLine(@"\begin{itemize}");
            // Każde ostrzeżenie.
            foreach (string warning in solution.Warnings)
            {
                // Punkt listy.
                text.Append(@"  \item ").AppendLine(Escape(warning));
            }

            // Koniec listy.
            text.AppendLine(@"\end{itemize}");
        }

        // Metody sprawdzenia, gdy są.
        if (!solution.VerifiedBy.IsEmpty)
        {
            // Linia z metodami.
            text.AppendLine().Append(@"\textbf{Sprawdzone metodami:} ").AppendLine(Escape(string.Join(", ", solution.VerifiedBy)));
        }

        // Tekst.
        return text.ToString().TrimEnd();
    }

    /// <summary>Escapes the characters that are special in LaTeX text.</summary>
    // Zamienia znaki specjalne LaTeX-a.
    public static string Escape(string text)
    {
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(text);
        // Wynik.
        StringBuilder escaped = new(text.Length);
        // Każdy znak.
        foreach (char c in text)
        {
            // Znak specjalny albo bez zmian.
            escaped.Append(c switch
            {
                '\\' => @"\textbackslash{}",
                '&' => @"\&",
                '%' => @"\%",
                '$' => @"\$",
                '#' => @"\#",
                '_' => @"\_",
                '{' => @"\{",
                '}' => @"\}",
                '~' => @"\textasciitilde{}",
                '^' => @"\textasciicircum{}",
                _ => c.ToString(),
            });
        }

        // Wynik.
        return escaped.ToString();
    }

    // Dopisuje wzory w środowisku align*.
    private static void AppendAlign(StringBuilder text, IEnumerable<MathNode> formulas)
    {
        // Wzory w LaTeX-u.
        string[] lines = [.. formulas.Select(LatexFormatter.Format)];
        // Bez wzorów nic.
        if (lines.Length == 0)
        {
            // Koniec.
            return;
        }

        // Początek środowiska.
        text.AppendLine(@"\begin{align*}");
        // Każdy wzór.
        for (int i = 0; i < lines.Length; i++)
        {
            // Wzór i nowa linia między wzorami.
            text.Append("  ").Append(lines[i]).AppendLine(i < lines.Length - 1 ? @" \\" : string.Empty);
        }

        // Koniec środowiska.
        text.AppendLine(@"\end{align*}");
    }

    // Opis kroku w LaTeX-u.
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
                    // Z zamianą znaków.
                    text.Append(Escape(plain.Text));
                    // Koniec przypadku.
                    break;
                // Wzór blokowy.
                case RichText.MathSegment { Mode: MathDisplayMode.Block } block:
                    // W \[ … \].
                    text.AppendLine().AppendLine(@"\[").Append("  ").AppendLine(LatexFormatter.Format(block.Node)).AppendLine(@"\]");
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
                    text.Append(Escape(reference.Label));
                    // Koniec przypadku.
                    break;
                // Pogrubienie.
                case RichText.StrongSegment strong:
                    // \textbf.
                    text.Append(@"\textbf{").Append(Escape(strong.Text)).Append('}');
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
