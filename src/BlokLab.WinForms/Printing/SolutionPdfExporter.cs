using System.Collections.Immutable;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Pdf;

namespace BlokLab.WinForms.Printing;

/// <summary>Draws the pages of a solution printout (the same layout as the print preview) and writes them as one PDF.</summary>
public static class SolutionPdfExporter
{
    private const int PageWidth = 794;   // A4 at 96 dpi
    private const int PageHeight = 1123;
    private const int Margin = 60;
    private const int Scale = 2;          // pixels per layout pixel, for sharp text

    /// <summary>The bytes of the PDF with the whole solution, one picture per page.</summary>
    public static byte[] Render(Diagram diagram, IEnumerable<TransferSolutions> transfers, string title)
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
