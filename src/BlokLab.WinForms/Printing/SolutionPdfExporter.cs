// Biblioteki: kolekcje, grafika, formaty obrazów; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Pdf;

// Przestrzeń nazw wydruku.
namespace BlokLab.WinForms.Printing;

/// <summary>
/// Writes the solution as a PDF. The normal way is vector: real, selectable text in the Arial of the system, formulas and diagrams drawn as lines.
/// When the system has no Arial files the pages are drawn as pictures instead (the same layout as the print preview).
/// </summary>
// Eksport rozwiązania do PDF (klasa statyczna).
public static class SolutionPdfExporter
{
    private const int PageWidth = 794;   // A4 at 96 dpi
    private const int PageHeight = 1123;
    private const int Margin = 60;
    private const int Scale = 2;          // pixels per layout pixel, for sharp text

    /// <summary>The bytes of the PDF with the whole solution.</summary>
    // PDF: wektorowy, a gdy się nie da, z obrazów.
    public static byte[] Render(Diagram diagram, IEnumerable<TransferSolutions> transfers, string title, string? fileName = null)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Rozwiązania nie mogą być null.
        ArgumentNullException.ThrowIfNull(transfers);
        // Wektorowy albo obrazy.
        return TryRenderVector(diagram, transfers, title, fileName) ?? RenderAsPictures(diagram, transfers, title);
    }

    /// <summary>The PDF with real text and vector drawings, or null when the Arial font files are not on this computer.</summary>
    // PDF wektorowy (albo null bez czcionek Arial).
    public static byte[]? TryRenderVector(Diagram diagram, IEnumerable<TransferSolutions> transfers, string title, string? fileName = null)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Rozwiązania nie mogą być null.
        ArgumentNullException.ThrowIfNull(transfers);
        // Folder czcionek.
        string fonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        // Arial.
        string regularFile = Path.Combine(fonts, "arial.ttf");
        // Arial pogrubiony.
        string boldFile = Path.Combine(fonts, "arialbd.ttf");
        // Brak czcionek…
        if (!File.Exists(regularFile) || !File.Exists(boldFile))
        {
            // …null.
            return null;
        }

        // Dokument.
        var document = new PdfDocument(title);
        // Czcionka.
        PdfFont regular = document.AddFont(new TrueTypeFont(File.ReadAllBytes(regularFile)), "Arial");
        // Czcionka pogrubiona.
        PdfFont bold = document.AddFont(new TrueTypeFont(File.ReadAllBytes(boldFile)), "ArialBold");
        // Rozwiązania.
        TransferSolutions[] list = [.. transfers];
        // Składamy strony.
        new PdfFlowComposer(regular, bold, Ui.PrintPageNumber).Compose(document, Blocks(SolutionPrintModel.Build(diagram, list)), CoverOf(diagram, list), fileName);
        // Bajty.
        return document.ToBytes();
    }

    // The title page: the task, its diagram, the transfer functions found, the date and the program version.
    private static PdfCover CoverOf(Diagram diagram, IReadOnlyList<TransferSolutions> transfers)
    {
        // Data.
        string date = DateTime.Now.ToString("d MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("pl-PL"));
        // Wersja.
        string version = typeof(SolutionPdfExporter).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";
        // Strona tytułowa.
        return new PdfCover(
            Ui.PdfCoverTitle,
            diagram.Title.Trim(),
            diagram,
            Ui.PdfCoverResult,
            [.. transfers.Select(transfer => transfer.Equation).OfType<BlokLab.Algebra.Display.MathNode>()],
            string.Format(System.Globalization.CultureInfo.InvariantCulture, Ui.PdfCoverFooter, date, version));
    }

    // The items of the printout as blocks of the PDF composer.
    internal static IEnumerable<PdfBlock> Blocks(ImmutableArray<PrintItem> items) =>
        items.Where(item => item is not PrintItem.PageBreak).Select(item => item switch
        {
            PrintItem.Heading heading => (PdfBlock)new PdfBlock.Heading(heading.Text, heading.Level),
            PrintItem.Line line => new PdfBlock.Line(line.Text, line.Muted),
            PrintItem.Prose prose => new PdfBlock.Prose(prose.Content),
            PrintItem.Formula formula => new PdfBlock.Formula(formula.Node),
            PrintItem.Picture picture => new PdfBlock.Picture(picture.Diagram, new HashSet<string>([.. picture.Added, .. picture.Changed])),
            _ => throw new InvalidOperationException($"Unknown print item {item.GetType().Name}."),
        });

    /// <summary>The PDF with a picture for every page (the layout of the print preview).</summary>
    // PDF ze stron jako obrazów.
    public static byte[] RenderAsPictures(Diagram diagram, IEnumerable<TransferSolutions> transfers, string title)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Rozwiązania nie mogą być null.
        ArgumentNullException.ThrowIfNull(transfers);
        // Pozycje.
        ImmutableArray<PrintItem> items = SolutionPrintModel.Build(diagram, transfers);
        // Układ.
        using var layout = new PrintLayout(PageWidth - (2 * Margin), PageHeight - (2 * Margin) - 24F);
        // Dzielimy na strony.
        layout.Layout(items);
        // Strony.
        List<PdfImagePage> pages = [];
        // Dla każdej strony…
        for (int page = 0; page < layout.Pages.Length; page++)
        {
            // …obraz…
            using var bitmap = new Bitmap(PageWidth * Scale, PageHeight * Scale);
            // …rysujemy…
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                // …białe tło…
                g.Clear(Color.White);
                // …wygładzanie…
                g.SmoothingMode = SmoothingMode.AntiAlias;
                // …tekst…
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                // …skala…
                g.ScaleTransform(Scale, Scale);
                // …marginesy…
                g.TranslateTransform(Margin, Margin);
                // …strona…
                layout.DrawPage(g, page);
                // …czcionka…
                using var font = new Font(Theming.Theme.UiFontFamily, 9F, GraphicsUnit.Point);
                // …numer…
                string number = string.Format(Ui.PrintPageNumber, page + 1, layout.Pages.Length);
                // …numer na dole…
                g.DrawString(number, font, Brushes.DimGray, new RectangleF(0, PageHeight - (2 * Margin) - 18F, PageWidth - (2 * Margin), 18F), new StringFormat { Alignment = StringAlignment.Far });
            }

            // …strumień…
            using var stream = new MemoryStream();
            // …JPEG…
            bitmap.Save(stream, ImageFormat.Jpeg);
            // …strona.
            pages.Add(new PdfImagePage(stream.ToArray(), bitmap.Width, bitmap.Height));
        }

        // PDF.
        return ImagePdfWriter.Write(pages, title);
    }
}
