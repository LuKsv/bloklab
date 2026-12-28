// Biblioteki: rozwiązania, kontrolki, wzory i motywy.
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw panelu rozwiązania.
namespace BlokLab.WinForms.Solving;

/// <summary>
/// Fills a column with a solution „jak w zeszycie” (LDZ-037): the <see cref="NotebookBlock"/>s one under another, without
/// cards and step numbers; headings in bold, the announcements as plain text, the lines of the calculation indented, the
/// verdicts of the checks after an arrow.
/// </summary>
// Buduje widok zeszytu z kontrolek (klasa statyczna).
internal static class NotebookContent
{
    // Wcięcie linii rachunku w punktach logicznych.
    private const int FormulaIndent = 16;

    /// <summary>Adds the blocks of <paramref name="solution"/> to <paramref name="content"/>.</summary>
    // Dodaje rozwiązanie w układzie zeszytu.
    public static void Add(StackPanel content, Solution solution, int? taskNumber, Func<string, bool> copy)
    {
        // Panel nie może być null.
        ArgumentNullException.ThrowIfNull(content);
        // Funkcja kopiowania nie może być null.
        ArgumentNullException.ThrowIfNull(copy);
        // Każdy blok…
        foreach (NotebookBlock block in NotebookBlock.Of(solution, taskNumber))
        {
            // …jego kontrolka.
            content.Controls.Add(ControlOf(block, copy));
        }
    }

    // Kontrolka jednego bloku.
    private static Control ControlOf(NotebookBlock block, Func<string, bool> copy) => block switch
    {
        // Nagłówek zadania: największy.
        NotebookBlock.Heading { Level: 1 } heading => new WrapLabel(heading.Text) { Tag = "strong", Font = new Font(Theme.UiFontFamily, SolutionContent.TitlePoints, FontStyle.Bold), AccessibleName = heading.Text },
        // Nagłówek „Wynik”, „Uwagi”, „Sprawdzenie”.
        NotebookBlock.Heading heading => new WrapLabel(heading.Text) { Tag = "strong", Font = new Font(Theme.UiFontFamily, SolutionContent.HeadingPoints, FontStyle.Bold), Margin = new Padding(0, 10, 0, 2), AccessibleName = heading.Text },
        // Linia tekstu z wzorami.
        NotebookBlock.Line line => new RichTextView { Content = line.Content, AccessibleName = string.Concat(line.Content.Segments.Select(SolutionContent.SpokenText)) },
        // Zwykły tekst.
        NotebookBlock.Remark remark => new WrapLabel(remark.Text) { AccessibleName = remark.Text },
        // Werdykt sprawdzenia.
        NotebookBlock.Verdict verdict => new WrapLabel("→ " + verdict.Text) { Tag = "muted", Margin = new Padding(FormulaIndent, 0, 0, 4), AccessibleName = verdict.Text },
        // Linia rachunku z wcięciem.
        NotebookBlock.Formula formula => new MathView(copy) { Node = formula.Node, Block = true, FitWidth = true, AccessibleRole = AccessibleRole.Graphic, Margin = new Padding(FormulaIndent, 2, 0, 2) },
        // Inny blok: błąd programu.
        _ => throw new InvalidOperationException($"Unknown notebook block {block.GetType().Name}."),
    };
}
