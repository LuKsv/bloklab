using System.Text;
using BlokLab.Algebra.Display;

namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>Writes a reduction as numbered, readable Unicode text (also used for the approved texts of the examples).</summary>
public static class ReductionTextWriter
{
    /// <summary>Formats the steps with their descriptions and formulas, and the result.</summary>
    /// <param name="result">The reduction.</param>
    /// <param name="input">Input name.</param>
    /// <param name="output">Output name.</param>
    public static string Write(ReductionResult result, string input, string output)
    {
        ArgumentNullException.ThrowIfNull(result);
        StringBuilder text = new();
        text.Append("Przekształcenia: ").Append(output).Append('/').AppendLine(input);
        int number = 0;
        foreach (ReductionStep step in result.Steps)
        {
            text.AppendLine().Append(++number).Append(". ").AppendLine(step.Title);
            string body = step.Description.ToPlainText();
            if (body.Length > 0)
            {
                text.AppendLine(body);
            }

            foreach (MathNode formula in step.Formulas)
            {
                text.Append("  ").AppendLine(UnicodeFormatter.Format(formula));
            }
        }

        text.AppendLine().Append("Wynik: ");
        text.AppendLine(result.Transfer is null ? "brak" : UnicodeFormatter.Format(MathNode.EquationOf(
            new MathNode.Fraction(MathNode.FromSymbol(new BlokLab.Algebra.Symbol(output)), MathNode.FromSymbol(new BlokLab.Algebra.Symbol(input))),
            DisplayBuilder.FromRational(result.Transfer))));
        return text.ToString();
    }
}
