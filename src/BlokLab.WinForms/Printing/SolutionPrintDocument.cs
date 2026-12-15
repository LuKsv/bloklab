using System.Collections.Immutable;
using System.Drawing.Printing;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;

namespace BlokLab.WinForms.Printing;

/// <summary>
/// The printout of a solution for the printer and the print preview: it measures and paginates with <see cref="PrintLayout"/>
/// when printing begins (the page size is known then), draws a page in each <see cref="PrintDocument.PrintPage"/> and adds the
/// page number at the bottom.
/// </summary>
public sealed class SolutionPrintDocument : PrintDocument
{
    private const float PixelsPerHundredthOfInch = 96F / 100F;

    private readonly ImmutableArray<PrintItem> _items;
    private PrintLayout? _layout;
    private int _page;

    /// <summary>A document with the printout of <paramref name="transfers"/>, the solutions of <paramref name="diagram"/>.</summary>
    public SolutionPrintDocument(Diagram diagram, IEnumerable<TransferSolutions> transfers)
    {
        _items = SolutionPrintModel.Build(diagram, transfers);
        DocumentName = Ui.PrintDocumentName;
    }

    /// <summary>A document that prints <paramref name="items"/> under the name <paramref name="name"/> (a worksheet, GEN-003).</summary>
    public SolutionPrintDocument(ImmutableArray<PrintItem> items, string name)
    {
        _items = items;
        DocumentName = name;
    }

    /// <summary>The items of the printout.</summary>
    public ImmutableArray<PrintItem> Items => _items;

    protected override void OnBeginPrint(PrintEventArgs e)
    {
        base.OnBeginPrint(e);
        _layout?.Dispose();
        _page = 0;
    }

    protected override void OnPrintPage(PrintPageEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPrintPage(e);
        Rectangle margins = e.MarginBounds;
        if (_layout is null || _page == 0)
        {
            _layout?.Dispose();
            // Leave room for the page number under the text.
            _layout = new PrintLayout(margins.Width * PixelsPerHundredthOfInch, (margins.Height * PixelsPerHundredthOfInch) - 24F);
            _layout.Layout(_items);
        }

        Graphics g = e.Graphics!;
        System.Drawing.Drawing2D.GraphicsState state = g.Save();
        g.TranslateTransform(margins.Left, margins.Top);
        g.ScaleTransform(1F / PixelsPerHundredthOfInch, 1F / PixelsPerHundredthOfInch);
        _layout.DrawPage(g, _page);
        using var font = new Font(Theming.Theme.UiFontFamily, 9F, GraphicsUnit.Point);
        string number = string.Format(Ui.PrintPageNumber, _page + 1, _layout.Pages.Length);
        g.DrawString(number, font, Brushes.DimGray, new RectangleF(0, (margins.Height * PixelsPerHundredthOfInch) - 18F, margins.Width * PixelsPerHundredthOfInch, 18F), new StringFormat { Alignment = StringAlignment.Far });
        g.Restore(state);
        _page++;
        e.HasMorePages = _page < _layout.Pages.Length;
    }

    protected override void OnEndPrint(PrintEventArgs e)
    {
        base.OnEndPrint(e);
        _layout?.Dispose();
        _layout = null;
    }
}
