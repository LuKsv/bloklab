using System.Text;
using BlokLab.Algebra.Display;

namespace BlokLab.Engine.Solutions;

/// <summary>Writes a solution as numbered, readable Unicode text.</summary>
public static class SolutionTextWriter
{
    /// <summary>Formats the solution title, method, numbered steps, formulas and notes.</summary>
    public static string Write(Solution solution)
    {
        ArgumentNullException.ThrowIfNull(solution);
        StringBuilder text = new();
        text.AppendLine(solution.Title);
        text.Append("Metoda: ").AppendLine(solution.Method);
        foreach (SolutionStep step in solution.Steps)
        {
            text.AppendLine();
            text.AppendLine(SolutionBlocks.Heading(step));
            string body = step.Body.ToPlainText();
            if (body.Length > 0)
            {
                text.AppendLine(body);
            }

            foreach (MathNode formula in SolutionBlocks.Shown(step))
            {
                text.Append("  ").AppendLine(UnicodeFormatter.Format(formula));
            }

            if (step.Verdict is { } verdict)
            {
                text.Append("→ ").AppendLine(verdict);
            }
        }

        if (!solution.Steps.Any(step => step.Kind == StepKind.Result))
        {
            text.AppendLine().Append("Wynik: ").AppendLine(UnicodeFormatter.Format(solution.Result));
        }

        if (!solution.Warnings.IsEmpty)
        {
            text.AppendLine().AppendLine("Uwagi:");
            foreach (string warning in solution.Warnings)
            {
                text.Append("• ").AppendLine(warning);
            }
        }

        if (!solution.VerifiedBy.IsEmpty)
        {
            text.Append("Sprawdzone metodami: ").AppendLine(string.Join(", ", solution.VerifiedBy));
        }

        return text.ToString().TrimEnd();
    }
}
