// Biblioteki: tekst, XML, wzory i rozwiązania.
using System.Text;
using System.Xml.Linq;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw działu Laplace’a.
namespace BlokLab.WinForms.Laplace;

/// <summary>
/// A solution for the clipboard (LDZ-019): plain Unicode text (the steps, their formulas and the result), LaTeX (each
/// formula in <c>\[ … \]</c>, headings as comments) and one MathML table of all the formulas, which Word pastes as equations.
/// </summary>
// Rozwiązanie do schowka w trzech zapisach.
public static class SolutionCopy
{
    /// <summary>The clipboard format Word reads MathML from.</summary>
    // Format schowka z MathML.
    public const string MathMLFormat = "MathML";

    // Przestrzeń nazw MathML.
    private static readonly XNamespace MathML = "http://www.w3.org/1998/Math/MathML";

    /// <summary>The steps as text: the title, every step with its heading and formulas (indented), then the result.</summary>
    // Tekst Unicode rozwiązania.
    public static string Unicode(Solution solution)
    {
        // Rozwiązanie nie może być null.
        ArgumentNullException.ThrowIfNull(solution);
        // Tekst.
        var text = new StringBuilder().Append(solution.Title).Append("\r\n");
        // Każdy krok…
        foreach (SolutionStep step in solution.Steps)
        {
            // …nagłówek…
            text.Append("\r\n").Append(SolutionBlocks.Heading(step)).Append("\r\n");
            // …opis, gdy jest…
            if (step.Body.ToPlainText() is { Length: > 0 } body)
            {
                // …linia.
                text.Append(body).Append("\r\n");
            }

            // …wzory z wcięciem…
            foreach (MathNode formula in SolutionBlocks.Shown(step))
            {
                // …linia.
                text.Append("    ").Append(UnicodeFormatter.Format(formula)).Append("\r\n");
            }

            // …werdykt sprawdzenia.
            if (step.Verdict is { } verdict)
            {
                // …linia.
                text.Append("    → ").Append(verdict).Append("\r\n");
            }
        }

        // Wynik na końcu.
        return text.Append("\r\n").Append(Ui.PdfCoverResult).Append(": ").Append(UnicodeFormatter.Format(solution.Result)).Append("\r\n").ToString();
    }

    /// <summary>The steps in LaTeX: a comment line per heading and every formula in display math; the result framed.</summary>
    // Zapis LaTeX rozwiązania.
    public static string Latex(Solution solution)
    {
        // Rozwiązanie nie może być null.
        ArgumentNullException.ThrowIfNull(solution);
        // Tekst.
        var text = new StringBuilder().Append("% ").Append(solution.Title).Append("\r\n");
        // Każdy krok…
        foreach (SolutionStep step in solution.Steps)
        {
            // …nagłówek jako komentarz…
            text.Append("% ").Append(SolutionBlocks.Heading(step)).Append("\r\n");
            // …wzory.
            foreach (MathNode formula in SolutionBlocks.Shown(step))
            {
                // …linia.
                text.Append(@"\[ ").Append(LatexFormatter.Format(formula)).Append(@" \]").Append("\r\n");
            }
        }

        // Wynik w ramce.
        return text.Append(@"\[ \boxed{").Append(LatexFormatter.Format(solution.Result)).Append(@"} \]").Append("\r\n").ToString();
    }

    /// <summary>All the formulas of the steps and the result, one per row of a MathML table (<c>mtable</c>).</summary>
    // MathML wszystkich wzorów.
    public static string MathMLOf(Solution solution)
    {
        // Rozwiązanie nie może być null.
        ArgumentNullException.ThrowIfNull(solution);
        // Wzory kroków i wynik.
        IEnumerable<MathNode> formulas = solution.Steps.SelectMany(SolutionBlocks.Shown).Append(solution.Result);
        // Wiersze: treść każdego wzoru bez zewnętrznego <math>.
        IEnumerable<XElement> rows = formulas.Select(formula => new XElement(MathML + "mtr", new XElement(MathML + "mtd", XElement.Parse(MathMLFormatter.Format(formula)).Elements())));
        // Jeden wzór blokowy z tabelą.
        return new XElement(MathML + "math", new XAttribute("display", "block"), new XElement(MathML + "mtable", new XAttribute("columnalign", "left"), rows)).ToString(SaveOptions.DisableFormatting);
    }

    /// <summary>The data for the clipboard: Unicode text and MathML (for Word) at once.</summary>
    // Dane do schowka.
    public static DataObject Data(Solution solution)
    {
        // Rozwiązanie nie może być null.
        ArgumentNullException.ThrowIfNull(solution);
        // Dane.
        var data = new DataObject();
        // Tekst.
        data.SetData(DataFormats.UnicodeText, Unicode(solution));
        // MathML.
        data.SetData(MathMLFormat, MathMLOf(solution));
        // Dane.
        return data;
    }
}
