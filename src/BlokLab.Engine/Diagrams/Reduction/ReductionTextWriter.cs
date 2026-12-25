// Budowanie napisów; potem przestrzeń nazw wzorów.
using System.Text;
using BlokLab.Algebra.Display;

// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>Writes a reduction as numbered, readable Unicode text (also used for the approved texts of the examples).</summary>
// Zapis przekształceń jako tekst; klasa statyczna.
public static class ReductionTextWriter
{
    /// <summary>Formats the steps with their descriptions and formulas, and the result.</summary>
    /// <param name="result">The reduction.</param>
    /// <param name="input">Input name.</param>
    /// <param name="output">Output name.</param>
    // Tekst wszystkich kroków i wyniku.
    public static string Write(ReductionResult result, string input, string output)
    {
        // Wynik nie może być null.
        ArgumentNullException.ThrowIfNull(result);
        // Tekst.
        StringBuilder text = new();
        // Nagłówek.
        text.Append("Przekształcenia: ").Append(output).Append('/').AppendLine(input);
        // Numer kroku.
        int number = 0;
        // Dla każdego kroku…
        foreach (ReductionStep step in result.Steps)
        {
            // …numer i tytuł…
            text.AppendLine().Append(++number).Append(". ").AppendLine(step.Title);
            // …opis…
            string body = step.Description.ToPlainText();
            // …niepusty…
            if (body.Length > 0)
            {
                // …dopisujemy.
                text.AppendLine(body);
            }

            // …dla każdego wzoru…
            foreach (MathNode formula in step.Formulas)
            {
                // …wzór.
                text.Append("  ").AppendLine(UnicodeFormatter.Format(formula));
            }
        }

        // Wynik…
        text.AppendLine().Append("Wynik: ");
        // …transmitancja albo „brak”.
        text.AppendLine(result.Transfer is null ? "brak" : UnicodeFormatter.Format(MathNode.EquationOf(
            new MathNode.Fraction(MathNode.FromSymbol(new BlokLab.Algebra.Symbol(output)), MathNode.FromSymbol(new BlokLab.Algebra.Symbol(input))),
            DisplayBuilder.FromRational(result.Transfer))));
        // Tekst.
        return text.ToString();
    }
}
