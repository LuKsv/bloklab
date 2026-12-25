// Biblioteki: kolekcje, grafika, tekst; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw wydruku.
namespace BlokLab.WinForms.Printing;

/// <summary>An item placed on a page: its top edge and its height, in pixels at 96 DPI from the top of the printable area.</summary>
// Rekord pozycji na stronie: pozycja, góra, wysokość.
public sealed record PlacedPrintItem(PrintItem Item, float Y, float Height);

/// <summary>One page of the printout.</summary>
// Rekord strony: pozycje.
public sealed record PrintedPage(ImmutableArray<PlacedPrintItem> Items);

/// <summary>
/// Measures the items of a printout, puts them on pages and draws a page. All in pixels at 96 DPI (a page of 8.27 × 11.69
/// inches is 794 × 1123 pixels); the printing document scales to the printer. A heading never stays alone at the bottom
/// of a page, a formula wider than the page shrinks to fit and a picture taller than the page is scaled down.
/// </summary>
// Układ wydruku na strony; realizuje IDisposable.
public sealed class PrintLayout : IDisposable
{
    // Rozdzielczość ekranu.
    private const float Dpi = 96F;
    // Rozmiar tekstu.
    private const float ProseSize = 12F * Dpi / 72F;
    // Rozmiar wzoru w tekście.
    private const float InlineSize = 12F * Dpi / 72F;
    // Rozmiar wzoru osobno.
    private const float BlockSize = 14F * Dpi / 72F;
    // Odstęp.
    private const float Gap = 8F;
    // Największa szerokość rysunku.
    private const int MaximumPictureWidth = 640;

    // Czcionka tekstu.
    private readonly GdiMathFont _prose = new(Theme.UiFontFamily);
    // Czcionka pogrubiona.
    private readonly GdiMathFont _strong = new(Theme.UiFontFamily, FontStyle.Bold);
    // Czcionka wzorów.
    private readonly GdiMathFont _math = new();
    // Rysowanie wzorów.
    private readonly MathNodeRenderer _renderer = new();
    // Układ tekstu ze wzorami.
    private readonly RichTextLayout _rich;

    /// <summary>A layout for pages of <paramref name="pageWidth"/> × <paramref name="pageHeight"/> printable pixels at 96 DPI.</summary>
    // Konstruktor.
    public PrintLayout(float pageWidth, float pageHeight)
    {
        // Szerokość nie za mała.
        ArgumentOutOfRangeException.ThrowIfLessThan(pageWidth, 50F);
        // Wysokość nie za mała.
        ArgumentOutOfRangeException.ThrowIfLessThan(pageHeight, 50F);
        // Szerokość.
        PageWidth = pageWidth;
        // Wysokość.
        PageHeight = pageHeight;
        // Układ tekstu.
        _rich = new RichTextLayout(_prose, _strong, _math);
    }

    /// <summary>The width of the printable area.</summary>
    // Szerokość strony.
    public float PageWidth { get; }

    /// <summary>The height of the printable area.</summary>
    // Wysokość strony.
    public float PageHeight { get; }

    /// <summary>The pages, after <see cref="Layout"/>.</summary>
    // Strony.
    public ImmutableArray<PrintedPage> Pages { get; private set; } = [];

    /// <summary>The height of <paramref name="item"/> on a page of this width, including the space below it.</summary>
    // Wysokość pozycji.
    public float HeightOf(PrintItem item)
    {
        // Pozycja nie może być null.
        ArgumentNullException.ThrowIfNull(item);
        // Według rodzaju.
        return item switch
        {
            // Nagłówek.
            PrintItem.Heading heading => (HeadingSize(heading.Level) * 1.5F) + (heading.Level <= 2 ? Gap : 2F),
            // Wiersz.
            PrintItem.Line line => LineHeight(line) + 2F,
            // Tekst.
            PrintItem.Prose prose => _rich.Layout(prose.Content, PageWidth, ProseSize, InlineSize, BlockSize).Height + Gap,
            // Wzór.
            PrintItem.Formula formula => _renderer.MeasureToFit(formula.Node, new SizeF(PageWidth, float.MaxValue), BlockSize, MathLayout.MinimumSize).Height + (2 * Gap),
            // Rysunek.
            PrintItem.Picture picture => Math.Min(PageHeight, PictureSize(picture).Height) + Gap,
            // Nowa strona.
            PrintItem.PageBreak => 0F,
            // Nieznana: błąd programu.
            _ => throw new InvalidOperationException($"Unknown print item {item.GetType().Name}."),
        };
    }

    /// <summary>Puts <paramref name="items"/> on pages: in order, a new page when the next item does not fit, headings kept with what follows.</summary>
    // Dzieli pozycje na strony.
    public ImmutableArray<PrintedPage> Layout(IEnumerable<PrintItem> items)
    {
        // Pozycje nie mogą być null.
        ArgumentNullException.ThrowIfNull(items);
        // Strony.
        var pages = new List<List<PlacedPrintItem>>();
        // Bieżąca strona.
        var page = new List<PlacedPrintItem>();
        // Wysokość.
        float y = 0;
        // Dla każdej pozycji…
        foreach (PrintItem item in items)
        {
            // …nowa strona…
            if (item is PrintItem.PageBreak)
            {
                // …niepusta…
                if (page.Count > 0)
                {
                    // …kończymy…
                    pages.Add(page);
                    // …nowa…
                    page = [];
                    // …od góry…
                    y = 0;
                }

                // …dalej.
                continue;
            }

            // Wysokość.
            float height = HeightOf(item);
            // Nie mieści się…
            if (y + height > PageHeight && page.Count > 0)
            {
                // The headings at the bottom of the page move with the item that did not fit.
                var carried = new List<PrintItem>();
                // …nagłówki z dołu…
                while (page.Count > 0 && page[^1].Item is PrintItem.Heading)
                {
                    // …przenosimy…
                    carried.Insert(0, page[^1].Item);
                    // …usuwamy…
                    page.RemoveAt(page.Count - 1);
                }

                // …zostało coś…
                if (page.Count > 0)
                {
                    // …kończymy stronę…
                    pages.Add(page);
                }

                // …nowa…
                page = [];
                // …od góry…
                y = 0;
                // …dla każdego nagłówka…
                foreach (PrintItem heading in carried)
                {
                    // …wysokość…
                    float headingHeight = HeightOf(heading);
                    // …dodajemy…
                    page.Add(new PlacedPrintItem(heading, y, headingHeight));
                    // …niżej.
                    y += headingHeight;
                }
            }

            // Dodajemy.
            page.Add(new PlacedPrintItem(item, y, height));
            // Niżej.
            y += height;
        }

        // Ostatnia strona…
        if (page.Count > 0)
        {
            // …dodajemy.
            pages.Add(page);
        }

        // Strony.
        Pages = [.. pages.Select(onPage => new PrintedPage([.. onPage]))];
        // Wynik.
        return Pages;
    }

    /// <summary>Draws page <paramref name="index"/> (0-based) on <paramref name="g"/>, whose unit is one pixel at 96 DPI and whose origin is the corner of the printable area.</summary>
    // Rysuje stronę.
    public void DrawPage(Graphics g, int index)
    {
        // Grafika nie może być null.
        ArgumentNullException.ThrowIfNull(g);
        // Indeks nieujemny.
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        // Indeks w zakresie.
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Pages.Length);
        // Wygładzanie.
        g.SmoothingMode = SmoothingMode.AntiAlias;
        // Wygładzanie tekstu.
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        // Dla każdej pozycji…
        foreach (PlacedPrintItem placed in Pages[index].Items)
        {
            // …rysujemy.
            Draw(g, placed);
        }
    }

    /// <summary>The size a picture takes on the page (its width up to the page width and 640 pixels, the height following its shape).</summary>
    // Rozmiar rysunku.
    public SizeF PictureSize(PrintItem.Picture picture)
    {
        // Rysunek nie może być null.
        ArgumentNullException.ThrowIfNull(picture);
        // Płótno.
        using var canvas = Canvas(picture.Diagram, picture, (int)MathF.Min(PageWidth, MaximumPictureWidth), 1);
        // Szerokość.
        float width = MathF.Min(PageWidth, MaximumPictureWidth);
        // Wysokość.
        float height = canvas.ThumbnailHeight((int)width);
        // Za wysoki…
        if (height > PageHeight)
        {
            // …mniejszy…
            width *= PageHeight / height;
            // …wysokość strony.
            height = PageHeight;
        }

        // Rozmiar.
        return new SizeF(width, height);
    }

    // Zwalnianie zasobów.
    public void Dispose()
    {
        // Rysowanie wzorów.
        _renderer.Dispose();
        // Czcionka tekstu.
        _prose.Dispose();
        // Pogrubiona.
        _strong.Dispose();
        // Wzory.
        _math.Dispose();
    }

    // Rozmiar nagłówka.
    private static float HeadingSize(int level) => level switch { 1 => 22F, 2 => 17F, 3 => 14F, _ => 12.5F } * Dpi / 72F;

    // Wysokość wiersza (z zawijaniem).
    private float LineHeight(PrintItem.Line line) => ProseSize * 1.5F * (1 + ((line.Text.Length * ProseSize * 0.5F) / PageWidth > 1 ? (int)((line.Text.Length * ProseSize * 0.5F) / PageWidth) : 0));

    // Rysuje pozycję.
    private void Draw(Graphics g, PlacedPrintItem placed)
    {
        // Według rodzaju…
        switch (placed.Item)
        {
            // …nagłówek…
            case PrintItem.Heading heading:
                // …tekst…
                _strong.Draw(g, heading.Text, HeadingSize(heading.Level), 0, placed.Y + (HeadingSize(heading.Level) * 1.1F), Brushes.Black);
                // …wyższy poziom…
                if (heading.Level <= 2)
                {
                    // …pióro…
                    using var rule = new Pen(Color.Silver);
                    // …linia pod nim…
                    g.DrawLine(rule, 0, placed.Y + (placed.Height - 3), PageWidth, placed.Y + (placed.Height - 3));
                }

                // …koniec…
                break;
            // …wiersz…
            case PrintItem.Line line:
                // …pędzel…
                using (var brush = new SolidBrush(line.Muted ? Color.DimGray : Color.Black))
                {
                    // …tekst z zawijaniem…
                    DrawWrapped(g, line.Text, placed.Y, brush);
                }

                // …koniec…
                break;
            // …tekst ze wzorami…
            case PrintItem.Prose prose:
                // …rysujemy…
                DrawProse(g, _rich.Layout(prose.Content, PageWidth, ProseSize, InlineSize, BlockSize), placed.Y);
                // …koniec…
                break;
            // …wzór…
            case PrintItem.Formula formula:
                // …rozmiar…
                MathBox box = _renderer.MeasureToFit(formula.Node, new SizeF(PageWidth, float.MaxValue), BlockSize, MathLayout.MinimumSize);
                // …na środku…
                _renderer.Draw(g, box, new PointF(MathF.Max(0, (PageWidth - box.Width) / 2), placed.Y + Gap + box.Ascent), Color.Black);
                // …koniec…
                break;
            // …rysunek…
            case PrintItem.Picture picture:
                // …rysujemy…
                DrawPicture(g, picture, placed);
                // …koniec.
                break;
        }
    }

    // Rysuje tekst z zawijaniem.
    private void DrawWrapped(Graphics g, string text, float y, Brush brush)
    {
        // Czcionka.
        using var font = new Font(Theme.UiFontFamily, 12F, GraphicsUnit.Point);
        // Tekst.
        g.DrawString(text, font, brush, new RectangleF(0, y, PageWidth, float.MaxValue), StringFormat.GenericTypographic);
    }

    // Rysuje tekst ze wzorami.
    private void DrawProse(Graphics g, LaidOutRichText box, float top)
    {
        // Dla każdego kawałka…
        foreach (RichTextItem item in box.Items)
        {
            // …według rodzaju…
            switch (item)
            {
                // …słowa…
                case RichTextItem.Words words:
                    // …zwykłe albo pogrubione…
                    (words.Style == RichTextStyle.Strong ? _strong : _prose).Draw(g, words.Text, words.Size, words.X, top + words.Baseline, Brushes.Black);
                    // …koniec…
                    break;
                // …wzór…
                case RichTextItem.Formula formula:
                    // …rysujemy…
                    _renderer.Draw(g, formula.Box, new PointF(formula.X, top + formula.Baseline), Color.Black);
                    // …koniec.
                    break;
            }
        }
    }

    // Rysuje schemat.
    private void DrawPicture(Graphics g, PrintItem.Picture picture, PlacedPrintItem placed)
    {
        // Rozmiar.
        SizeF size = PictureSize(picture);
        // Podwójna rozdzielczość.
        const int Scale = 2;
        // Płótno.
        using DiagramCanvas canvas = Canvas(picture.Diagram, picture, (int)size.Width, Scale);
        // Rozmiar płótna.
        canvas.Size = new Size((int)size.Width * Scale, (int)size.Height * Scale);
        // Dopasowanie.
        canvas.FitToView();
        // Obraz.
        using var bitmap = new Bitmap(canvas.Width, canvas.Height);
        // Rysujemy…
        using (Graphics bitmapGraphics = Graphics.FromImage(bitmap))
        {
            // …płótno.
            canvas.Render(bitmapGraphics);
        }

        // Jakość.
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        // Obraz na środku.
        g.DrawImage(bitmap, new RectangleF(MathF.Max(0, (PageWidth - size.Width) / 2), placed.Y, size.Width, size.Height));
    }

    // A read-only canvas of the light theme, fitted to the picture; the new and changed elements of a step are marked.
    private static DiagramCanvas Canvas(Diagram diagram, PrintItem.Picture picture, int width, int scale)
    {
        // Stan edytora.
        var state = new EditorState(Ui.EditorTexts);
        // Wczytujemy schemat.
        state.Load(diagram, Ui.PrintDiagram);
        // Płótno tylko do odczytu z wyróżnieniami.
        var canvas = new DiagramCanvas(state)
        {
            ReadOnly = true,
            // Rozmiar.
            Size = new Size(Math.Max(31, width * scale), Math.Max(31, (int)(width * scale * 0.6))),
            // Wyróżnienia: nowe i zmienione.
            FixedHighlights =
            [
                new DiagramHighlight([.. picture.Added], [], HighlightStyle.New),
                new DiagramHighlight([.. picture.Changed], [], HighlightStyle.Affected),
            ],
        };
        // Jasny motyw.
        canvas.ApplyTheme(Theme.Light);
        // Płótno.
        return canvas;
    }
}
