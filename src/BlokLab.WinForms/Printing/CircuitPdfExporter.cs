// Biblioteki: rysunek obwodu, model obwodu, zapis PDF i rozwiązania.
using BlokLab.Editing.Circuits;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Pdf;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw drukowania i PDF.
namespace BlokLab.WinForms.Printing;

/// <summary>
/// The PDF of a solved circuit (ELE-020): the title, the drawing of the circuit with its output arrow, then every solution
/// with its steps, the drawings of the steps (plain or operator, marked parts), the formulas and the matrices, as real text.
/// </summary>
// Eksport rozwiązania obwodu do PDF.
public static class CircuitPdfExporter
{
    /// <summary>The blocks of the PDF: the title, the drawing of the circuit, then the solutions with the drawings of their steps.</summary>
    // Bloki PDF: tytuł, rysunek obwodu, rozwiązania z rysunkami kroków.
    public static IReadOnlyList<PdfBlock> Blocks(CircuitTask task, IEnumerable<Solution> solutions, string title)
    {
        // Zadanie musi być podane.
        ArgumentNullException.ThrowIfNull(task);
        // Rozwiązania muszą być podane.
        ArgumentNullException.ThrowIfNull(solutions);
        // Tytuł i rysunek obwodu.
        List<PdfBlock> blocks = [new PdfBlock.Heading(title, 1), CircuitPdfPainter.Of(CircuitLayout.Of(task.Circuit), new HashSet<string>(StringComparer.Ordinal))];
        // Każde rozwiązanie z rysunkami kroków.
        foreach (Solution solution in solutions)
        {
            // Bloki rozwiązania.
            blocks.AddRange(SolutionPdfBlocks.Of(solution, CircuitPdfPainter.PictureOf));
        }

        // Bloki.
        return blocks;
    }

    /// <summary>The PDF file of the task and its solutions, or null when the fonts of the system are missing.</summary>
    // Plik PDF zadania i rozwiązań albo null bez czcionek.
    public static byte[]? Render(CircuitTask task, IEnumerable<Solution> solutions, string title)
    {
        // Zadanie musi być podane.
        ArgumentNullException.ThrowIfNull(task);
        // Rozwiązania muszą być podane.
        ArgumentNullException.ThrowIfNull(solutions);
        // Folder czcionek systemu.
        string fonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        // Arial zwykły.
        string regularFile = Path.Combine(fonts, "arial.ttf");
        // Arial pogrubiony.
        string boldFile = Path.Combine(fonts, "arialbd.ttf");
        // Bez czcionek nie ma PDF z tekstem.
        if (!File.Exists(regularFile) || !File.Exists(boldFile))
        {
            // Brak.
            return null;
        }

        // Dokument.
        PdfDocument document = new(title);
        // Czcionka zwykła.
        PdfFont regular = document.AddFont(new TrueTypeFont(File.ReadAllBytes(regularFile)), "Arial");
        // Czcionka pogrubiona.
        PdfFont bold = document.AddFont(new TrueTypeFont(File.ReadAllBytes(boldFile)), "ArialBold");
        // Strony.
        new PdfFlowComposer(regular, bold, Ui.PrintPageNumber).Compose(document, Blocks(task, solutions, title));
        // Bajty pliku.
        return document.ToBytes();
    }
}
