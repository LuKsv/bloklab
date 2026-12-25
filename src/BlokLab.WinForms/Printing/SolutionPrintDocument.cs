// Biblioteki: kolekcje, drukowanie; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using System.Drawing.Printing;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw wydruku.
namespace BlokLab.WinForms.Printing;

/// <summary>
/// The printout of a solution for the printer and the print preview: it measures and paginates with <see cref="PrintLayout"/>
/// when printing begins (the page size is known then), draws a page in each <see cref="PrintDocument.PrintPage"/> and adds the
/// page number at the bottom.
/// </summary>
// Dokument do druku; dziedziczy po PrintDocument i nadpisuje jego metody.
public sealed class SolutionPrintDocument : PrintDocument
{
    // Przelicznik jednostek drukarki.
    private const float PixelsPerHundredthOfInch = 96F / 100F;

    // Pozycje.
    private readonly ImmutableArray<PrintItem> _items;
    // Układ.
    private PrintLayout? _layout;
    // Strona.
    private int _page;

    /// <summary>A document with the printout of <paramref name="transfers"/>, the solutions of <paramref name="diagram"/>.</summary>
    // Konstruktor z rozwiązaniem.
    public SolutionPrintDocument(Diagram diagram, IEnumerable<TransferSolutions> transfers)
    {
        // Pozycje.
        _items = SolutionPrintModel.Build(diagram, transfers);
        // Nazwa.
        DocumentName = Ui.PrintDocumentName;
    }

    /// <summary>A document that prints <paramref name="items"/> under the name <paramref name="name"/> (a worksheet, GEN-003).</summary>
    // Konstruktor z pozycjami.
    public SolutionPrintDocument(ImmutableArray<PrintItem> items, string name)
    {
        // Pozycje.
        _items = items;
        // Nazwa.
        DocumentName = name;
    }

    /// <summary>The items of the printout.</summary>
    // Pozycje.
    public ImmutableArray<PrintItem> Items => _items;

    // Początek druku.
    protected override void OnBeginPrint(PrintEventArgs e)
    {
        // Metoda bazowa.
        base.OnBeginPrint(e);
        // Stary układ.
        _layout?.Dispose();
        // Pierwsza strona.
        _page = 0;
    }

    // Drukuje stronę.
    protected override void OnPrintPage(PrintPageEventArgs e)
    {
        // Argument nie może być null.
        ArgumentNullException.ThrowIfNull(e);
        // Metoda bazowa.
        base.OnPrintPage(e);
        // Marginesy.
        Rectangle margins = e.MarginBounds;
        // Pierwsza strona…
        if (_layout is null || _page == 0)
        {
            // …stary układ…
            _layout?.Dispose();
            // Leave room for the page number under the text.
            // …nowy…
            _layout = new PrintLayout(margins.Width * PixelsPerHundredthOfInch, (margins.Height * PixelsPerHundredthOfInch) - 24F);
            // …strony.
            _layout.Layout(_items);
        }

        // Grafika.
        Graphics g = e.Graphics!;
        // Stan.
        System.Drawing.Drawing2D.GraphicsState state = g.Save();
        // Marginesy.
        g.TranslateTransform(margins.Left, margins.Top);
        // Skala.
        g.ScaleTransform(1F / PixelsPerHundredthOfInch, 1F / PixelsPerHundredthOfInch);
        // Strona.
        _layout.DrawPage(g, _page);
        // Czcionka.
        using var font = new Font(Theming.Theme.UiFontFamily, 9F, GraphicsUnit.Point);
        // Numer.
        string number = string.Format(Ui.PrintPageNumber, _page + 1, _layout.Pages.Length);
        // Numer na dole.
        g.DrawString(number, font, Brushes.DimGray, new RectangleF(0, (margins.Height * PixelsPerHundredthOfInch) - 18F, margins.Width * PixelsPerHundredthOfInch, 18F), new StringFormat { Alignment = StringAlignment.Far });
        // Przywracamy.
        g.Restore(state);
        // Następna.
        _page++;
        // Czy są dalsze.
        e.HasMorePages = _page < _layout.Pages.Length;
    }

    // Koniec druku.
    protected override void OnEndPrint(PrintEventArgs e)
    {
        // Metoda bazowa.
        base.OnEndPrint(e);
        // Zwalniamy.
        _layout?.Dispose();
        // Bez układu.
        _layout = null;
    }
}
