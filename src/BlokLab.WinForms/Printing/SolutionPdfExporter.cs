using System.Collections.Immutable;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Pdf;

namespace BlokLab.WinForms.Printing;

/// <summary>
/// Writes the solution as a PDF. The normal way is vector: real, selectable text in the Arial of the system, formulas and diagrams drawn as lines.
/// When the system has no Arial files the pages are drawn as pictures instead (the same layout as the print preview).
/// </summary>
public static class SolutionPdfExporter
{
    private const int PageWidth = 794;   // A4 at 96 dpi
    private const int PageHeight = 1123;
    private const int Margin = 60;
    private const int Scale = 2;          // pixels per layout pixel, for sharp text

    /// <summary>The bytes of the PDF with the whole solution.</summary>
    public static byte[] Render(Diagram diagram, IEnumerable<TransferSolutions> transfers, string title, string? fileName = null)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentNullException.ThrowIfNull(transfers);
        return TryRenderVector(diagram, transfers, title, fileName) ?? RenderAsPictures(diagram, transfers, title);
    }

    /// <summary>The PDF with real text and vector drawings, or null when the Arial font files are not on this computer.</summary>
    public static byte[]? TryRenderVector(Diagram diagram, IEnumerable<TransferSolutions> transfers, string title, string? fileName = null)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentNullException.ThrowIfNull(transfers);
        string fonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        string regularFile = Path.Combine(fonts, "arial.ttf");
        string boldFile = Path.Combine(fonts, "arialbd.ttf");
        if (!File.Exists(regularFile) || !File.Exists(boldFile))
        {
            return null;
        }

        var document = new PdfDocument(title);
        PdfFont regular = document.AddFont(new TrueTypeFont(File.ReadAllBytes(regularFile)), "Arial");
        PdfFont bold = document.AddFont(new TrueTypeFont(File.ReadAllBytes(boldFile)), "ArialBold");
        TransferSolutions[] list = [.. transfers];
        new PdfFlowComposer(regular, bold, Ui.PrintPageNumber).Compose(document, Blocks(SolutionPrintModel.Build(diagram, list)), CoverOf(diagram, list), fileName);
        return document.ToBytes();
    }

    // The title page: the task, its diagram, the transfer functions found, the date and the program version.
    private static PdfCover CoverOf(Diagram diagram, IReadOnlyList<TransferSolutions> transfers)
    {
        string date = DateTime.Now.ToString("d MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("pl-PL"));
        string version = typeof(SolutionPdfExporter).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";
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
    public static byte[] RenderAsPictures(Diagram diagram, IEnumerable<TransferSolutions> transfers, string title)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentNullException.ThrowIfNull(transfers);
        ImmutableArray<PrintItem> items = SolutionPrintModel.Build(diagram, transfers);
        using var layout = new PrintLayout(PageWidth - (2 * Margin), PageHeight - (2 * Margin) - 24F);
        layout.Layout(items);
        List<PdfImagePage> pages = [];
        for (int page = 0; page < layout.Pages.Length; page++)
        {
            using var bitmap = new Bitmap(PageWidth * Scale, PageHeight * Scale);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.Clear(Color.White);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                g.ScaleTransform(Scale, Scale);
                g.TranslateTransform(Margin, Margin);
                layout.DrawPage(g, page);
                using var font = new Font(Theming.Theme.UiFontFamily, 9F, GraphicsUnit.Point);
                string number = string.Format(Ui.PrintPageNumber, page + 1, layout.Pages.Length);
                g.DrawString(number, font, Brushes.DimGray, new RectangleF(0, PageHeight - (2 * Margin) - 18F, PageWidth - (2 * Margin), 18F), new StringFormat { Alignment = StringAlignment.Far });
            }

            using var stream = new MemoryStream();
            bitmap.Save(stream, ImageFormat.Jpeg);
            pages.Add(new PdfImagePage(stream.ToArray(), bitmap.Width, bitmap.Height));
        }

        return ImagePdfWriter.Write(pages, title);
    }
}
