// Biblioteki: kolekcje, zadania zestawu i bloki PDF.
using System.Collections.Immutable;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Pdf;

// Przestrzeń nazw drukowania i PDF.
namespace BlokLab.WinForms.Printing;

/// <summary>
/// The printout of a set of tasks (LDZ-019) with the same layout as its PDF (<see cref="TaskSetPdfExporter.Blocks"/>): the
/// same headings, texts and formulas in the same order, each task from a new page; the vector plot stays in the PDF only.
/// </summary>
// Wydruk zestawu zadań.
public static class TaskSetPrintModel
{
    /// <summary>The items of the printout for <paramref name="tasks"/> (all the steps, or only the results).</summary>
    // Pozycje wydruku zestawu.
    public static ImmutableArray<PrintItem> Build(IReadOnlyList<SolvedSetTask> tasks, bool resultsOnly)
    {
        // Zadania nie mogą być null.
        ArgumentNullException.ThrowIfNull(tasks);
        // Pozycje.
        var items = ImmutableArray.CreateBuilder<PrintItem>();
        // Każdy blok PDF…
        foreach (PdfBlock block in TaskSetPdfExporter.Blocks(tasks, resultsOnly))
        {
            // …nowe zadanie (nie pierwsze) od nowej strony…
            if (block is PdfBlock.Heading { Level: 1 } && items.Count > 0 && !resultsOnly)
            {
                // …podział strony.
                items.Add(new PrintItem.PageBreak());
            }

            // …pozycja wydruku, gdy jest odpowiednik.
            if (ItemOf(block) is { } item)
            {
                // …dodajemy.
                items.Add(item);
            }
        }

        // Pozycje.
        return items.ToImmutable();
    }

    // Odpowiednik bloku PDF na wydruku (rysunek wektorowy nie ma odpowiednika).
    private static PrintItem? ItemOf(PdfBlock block) => block switch
    {
        // Nagłówek.
        PdfBlock.Heading heading => new PrintItem.Heading(heading.Text, heading.Level),
        // Linia.
        PdfBlock.Line line => new PrintItem.Line(line.Text, line.Muted),
        // Akapit.
        PdfBlock.Prose prose => new PrintItem.Prose(prose.Content),
        // Wzór.
        PdfBlock.Formula formula => new PrintItem.Formula(formula.Node),
        // Reszta: bez odpowiednika.
        _ => null,
    };
}
