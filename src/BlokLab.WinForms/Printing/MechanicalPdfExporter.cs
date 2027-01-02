// Biblioteki: rysunek układu, model układu, zapis PDF i rozwiązania.
using BlokLab.Editing.Mechanics;
using BlokLab.Engine.Mechanical;
using BlokLab.Engine.Pdf;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw drukowania i PDF.
namespace BlokLab.WinForms.Printing;

/// <summary>
/// The PDF of a solved mechanical system (MEC-012): the title, the drawing of the system, then every solution with its
/// steps, the formulas and the matrices, as real text.
/// </summary>
// Eksport rozwiązania układu mechanicznego do PDF.
public static class MechanicalPdfExporter
{
    /// <summary>The blocks of the PDF: the title, the drawing of the system, then the solutions.</summary>
    // Bloki PDF: tytuł, rysunek układu, rozwiązania.
    public static IReadOnlyList<PdfBlock> Blocks(MechanicalTask task, IEnumerable<Solution> solutions, string title)
    {
        // Zadanie musi być podane.
        ArgumentNullException.ThrowIfNull(task);
        // Rozwiązania muszą być podane.
        ArgumentNullException.ThrowIfNull(solutions);
        // Tytuł i rysunek układu.
        List<PdfBlock> blocks = [new PdfBlock.Heading(title, 1), MechanicalPdfPainter.Of(MechanicalLayout.Of(task.System))];
        // Każde rozwiązanie (kroki bez własnych rysunków).
        foreach (Solution solution in solutions)
        {
            // Bloki rozwiązania.
            blocks.AddRange(SolutionPdfBlocks.Of(solution));
        }

        // Bloki.
        return blocks;
    }

    /// <summary>The PDF file of the task and its solutions, or null when the fonts of the system are missing.</summary>
    // Plik PDF zadania i rozwiązań albo null bez czcionek.
    public static byte[]? Render(MechanicalTask task, IEnumerable<Solution> solutions, string title)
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
