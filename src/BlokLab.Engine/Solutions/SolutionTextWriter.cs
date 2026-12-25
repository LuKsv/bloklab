// Biblioteki: budowanie tekstu i wzory.
using System.Text;
using BlokLab.Algebra.Display;

// Przestrzeń nazw rozwiązań.
namespace BlokLab.Engine.Solutions;

/// <summary>Writes a solution as numbered, readable Unicode text.</summary>
// Zapis rozwiązania jako zwykły tekst (wzory w Unicode).
public static class SolutionTextWriter
{
    /// <summary>Formats the solution title, method, numbered steps, formulas and notes.</summary>
    // Zapisuje rozwiązanie.
    public static string Write(Solution solution)
    {
        // Rozwiązanie musi być podane.
        ArgumentNullException.ThrowIfNull(solution);
        // Tekst wynikowy.
        StringBuilder text = new();
        // Tytuł.
        text.AppendLine(solution.Title);
        // Metoda.
        text.Append("Metoda: ").AppendLine(solution.Method);
        // Każdy krok.
        foreach (SolutionStep step in solution.Steps)
        {
            // Pusta linia.
            text.AppendLine();
            // Nagłówek kroku.
            text.AppendLine(SolutionBlocks.Heading(step));
            // Opis kroku.
            string body = step.Body.ToPlainText();
            // Gdy nie jest pusty.
            if (body.Length > 0)
            {
                // Dopisujemy opis.
                text.AppendLine(body);
            }

            // Każdy wzór.
            foreach (MathNode formula in SolutionBlocks.Shown(step))
            {
                // Wzór z wcięciem.
                text.Append("  ").AppendLine(UnicodeFormatter.Format(formula));
            }

            // Werdykt, gdy jest.
            if (step.Verdict is { } verdict)
            {
                // Werdykt ze strzałką.
                text.Append("→ ").AppendLine(verdict);
            }
        }

        // Bez kroku z wynikiem.
        if (!solution.Steps.Any(step => step.Kind == StepKind.Result))
        {
            // Wynik.
            text.AppendLine().Append("Wynik: ").AppendLine(UnicodeFormatter.Format(solution.Result));
        }

        // Ostrzeżenia, gdy są.
        if (!solution.Warnings.IsEmpty)
        {
            // Nagłówek.
            text.AppendLine().AppendLine("Uwagi:");
            // Każde ostrzeżenie.
            foreach (string warning in solution.Warnings)
            {
                // Punkt.
                text.Append("• ").AppendLine(warning);
            }
        }

        // Metody sprawdzenia, gdy są.
        if (!solution.VerifiedBy.IsEmpty)
        {
            // Linia z metodami.
            text.Append("Sprawdzone metodami: ").AppendLine(string.Join(", ", solution.VerifiedBy));
        }

        // Tekst.
        return text.ToString().TrimEnd();
    }
}
