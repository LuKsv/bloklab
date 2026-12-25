// Biblioteka rozwiązań.
using BlokLab.Engine.Solutions;

// Przestrzeń nazw PDF bez bibliotek zewnętrznych.
namespace BlokLab.Engine.Pdf;

/// <summary>
/// Puts a list of <see cref="PdfBlock"/> on A4 pages: headings, wrapped text, formulas and diagrams as vector drawing with real text. A heading
/// never stays alone at the bottom of a page. Every page gets a number in the footer.
/// </summary>
// Składa treść w strony A4: dzieli na strony, rysuje elementy i numery stron.
public sealed class PdfFlowComposer
{
    // Wymiary strony i tekstu: marginesy, czcionki, odstępy i rysunki.
    private const double Margin = 56;
    private const double FooterReserve = 26;
    private const double BodySize = 11;
    private const double LeadingFactor = 1.45;
    private const double Gap = 7;
    private const double MaxPictureHeight = 300;
    private const double MaxPointsPerUnit = 14;

    // Kolor tekstu wyszarzonego.
    private static readonly PdfColor Muted = PdfColor.Grey(100);

    // Czcionka zwykła.
    private readonly PdfFont _regular;
    // Czcionka pogrubiona.
    private readonly PdfFont _bold;
    // Składanie wzorów.
    private readonly MathPdfLayout _math;
    // Rysowanie schematów.
    private readonly DiagramPdfPainter _painter;
    // Wzór numeru strony.
    private readonly string _pageNumberFormat;

    /// <summary>A composer using two fonts of a document; <paramref name="pageNumberFormat"/> has {0} for the page and {1} for the page count.</summary>
    // Tworzy składacz z czcionkami i wzorem numeru strony.
    public PdfFlowComposer(PdfFont regular, PdfFont bold, string pageNumberFormat)
    {
        // Czcionka zwykła musi być podana.
        ArgumentNullException.ThrowIfNull(regular);
        // Czcionka pogrubiona musi być podana.
        ArgumentNullException.ThrowIfNull(bold);
        // Wzór numeru musi być podany.
        ArgumentNullException.ThrowIfNull(pageNumberFormat);
        // Zapamiętujemy czcionkę zwykłą.
        _regular = regular;
        // Zapamiętujemy czcionkę pogrubioną.
        _bold = bold;
        // Zapamiętujemy wzór numeru.
        _pageNumberFormat = pageNumberFormat;
        // Składanie wzorów zwykłą czcionką.
        _math = new MathPdfLayout(regular);
        // Rysowanie schematów zwykłą czcionką.
        _painter = new DiagramPdfPainter(regular);
    }

    /// <summary>The width of the text column in points.</summary>
    // Szerokość kolumny tekstu.
    public static double ContentWidth => PdfDocument.A4Width - (2 * Margin);

    /// <summary>The height of the text column on a page in points.</summary>
    // Wysokość kolumny tekstu.
    public static double ContentHeight => PdfDocument.A4Height - (2 * Margin) - FooterReserve;

    /// <summary>
    /// Adds the pages for <paramref name="blocks"/> to <paramref name="document"/>; returns the number of pages added. With a <paramref name="cover"/>
    /// the first page is the title page (counted in „Strona X z Y” but without a number); with a <paramref name="header"/> (the file name) every other
    /// page has it at the top.
    /// </summary>
    // Dodaje strony z treścią (i stroną tytułową); zwraca liczbę dodanych stron.
    public int Compose(PdfDocument document, IEnumerable<PdfBlock> blocks, PdfCover? cover = null, string? header = null)
    {
        // Dokument musi być podany.
        ArgumentNullException.ThrowIfNull(document);
        // Treść musi być podana.
        ArgumentNullException.ThrowIfNull(blocks);
        // Podział na strony.
        List<List<(PdfBlock Block, double Y, double Height)>> pages = Paginate(blocks);
        // Strona tytułowa przesuwa numerację.
        int offset = cover is null ? 0 : 1;
        // Liczba wszystkich stron.
        int total = pages.Count + offset;
        // Liczba stron przed dodaniem.
        int first = document.Pages.Count;
        // Strona tytułowa, gdy jest.
        if (cover is not null)
        {
            // Rysujemy ją.
            DrawCover(document.AddPage(), cover);
        }

        // Każda strona treści.
        for (int index = 0; index < pages.Count; index++)
        {
            // Nowa strona.
            PdfPage page = document.AddPage();
            // Każdy element strony.
            foreach ((PdfBlock block, double y, double height) in pages[index])
            {
                // Rysujemy element.
                Draw(page, block, Margin + y, height);
            }

            // Numer strony „x / y”.
            string number = string.Format(System.Globalization.CultureInfo.InvariantCulture, _pageNumberFormat, index + 1 + offset, total);
            // Numer w prawym dolnym rogu.
            page.Save().FillColor(Muted).Text(_regular, 9, PdfDocument.A4Width - Margin - _regular.Measure(number, 9), PdfDocument.A4Height - Margin + 6, number);
            // Nagłówek strony, gdy jest.
            if (!string.IsNullOrEmpty(header))
            {
                // Tekst nagłówka.
                page.Text(_regular, 9, Margin, Margin - 20, header);
                // Kreska pod nagłówkiem.
                page.StrokeColor(PdfColor.Grey(200)).LineWidth(0.5).Line(Margin, Margin - 14, Margin + ContentWidth, Margin - 14);
            }

            // Przywracamy stan grafiki.
            page.Restore();
        }

        // Liczba dodanych stron.
        return document.Pages.Count - first;
    }

    // The title page: title, task, the diagram, the results, and the date and version at the bottom.
    private void DrawCover(PdfPage page, PdfCover cover)
    {
        // Pozycja pionowa.
        double y = Margin + 70;
        // Czarny tekst.
        page.Save().FillColor(PdfColor.Black);
        // Rozmiar tytułu.
        double titleSize = 30;
        // Zmniejszamy, dopóki się nie mieści.
        while (_bold.Measure(cover.Title, titleSize) > ContentWidth && titleSize > 14)
        {
            // Mniejszy.
            titleSize -= 2;
        }

        // Tytuł.
        page.Text(_bold, titleSize, Margin, y, cover.Title);
        // Kreska pod tytułem.
        page.StrokeColor(PdfColor.Grey(160)).LineWidth(1).Line(Margin, y + 14, Margin + ContentWidth, y + 14);
        // Odstęp.
        y += 14 + 30;
        // Treść zadania, gdy jest.
        if (cover.Task.Length > 0)
        {
            // Rozmiar.
            double size = 16;
            // Każda linia.
            foreach (string line in Wrap(cover.Task, _regular, size))
            {
                // Linia wyszarzona.
                page.FillColor(Muted).Text(_regular, size, Margin, y, line);
                // Następna linia.
                y += size * 1.4;
            }

            // Odstęp.
            y += 10;
        }

        // Schemat, gdy jest.
        if (cover.Diagram is { Elements.IsEmpty: false } diagram)
        {
            // Rysujemy schemat (do 250 pt wysokości).
            double used = _painter.Draw(page, diagram, Margin, y, ContentWidth, 250);
            // Odstęp pod schematem.
            y += used + 24;
        }

        // Wyniki, gdy są.
        if (cover.Results.Count > 0)
        {
            // Nagłówek wyników.
            page.FillColor(PdfColor.Black).Text(_bold, 14, Margin, y + 12, cover.ResultHeading);
            // Odstęp.
            y += 30;
            // Każdy wynik jako wzór.
            foreach (MathBox box in cover.Results.Select(result => FormulaBox(new PdfBlock.Formula(result))))
            {
                // Brak miejsca: przerywamy.
                if (y + box.Height + 16 > PdfDocument.A4Height - Margin - 40)
                {
                    // Koniec.
                    break;
                }

                // Wzór na środku.
                box.Draw(page, Margin + Math.Max(0, (ContentWidth - box.Width) / 2), y + box.Ascent);
                // Następny wiersz.
                y += box.Height + 16;
            }
        }

        // Stopka z datą i wersją.
        page.FillColor(Muted).Text(_regular, 10, Margin, PdfDocument.A4Height - Margin, cover.Footer);
        // Przywracamy stan grafiki.
        page.Restore();
    }

    // Dzieli elementy na strony: lista (element, pozycja, wysokość) na stronę.
    private List<List<(PdfBlock, double, double)>> Paginate(IEnumerable<PdfBlock> blocks)
    {
        // Strony.
        List<List<(PdfBlock, double, double)>> pages = [];
        // Bieżąca strona.
        List<(PdfBlock, double, double)> page = [];
        // Pozycja na stronie.
        double y = 0;
        // Każdy element.
        foreach (PdfBlock block in blocks)
        {
            // Wysokość elementu.
            double height = HeightOf(block);
            // Nie mieści się: nowa strona.
            if (y + height > ContentHeight && page.Count > 0)
            {
                // Headings at the bottom of the page move with the block that did not fit.
                List<PdfBlock> carried = [];
                // Nagłówki z końca strony.
                while (page.Count > 0 && page[^1].Item1 is PdfBlock.Heading)
                {
                    // Przenosimy nagłówek.
                    carried.Insert(0, page[^1].Item1);
                    // Usuwamy go z tej strony.
                    page.RemoveAt(page.Count - 1);
                }

                // Zamykamy stronę.
                pages.Add(page);
                // Nowa strona.
                page = [];
                // Od góry.
                y = 0;
                // Przeniesione nagłówki na początek.
                foreach (PdfBlock heading in carried)
                {
                    // Wysokość nagłówka.
                    double headingHeight = HeightOf(heading);
                    // Dodajemy nagłówek.
                    page.Add((heading, y, headingHeight));
                    // Przesuwamy pozycję.
                    y += headingHeight;
                }
            }

            // Dodajemy element (najwyżej na całą stronę).
            page.Add((block, y, Math.Min(height, ContentHeight)));
            // Przesuwamy pozycję.
            y += height;
        }

        // Ostatnia strona (albo jedna pusta).
        if (page.Count > 0 || pages.Count == 0)
        {
            // Dodajemy ją.
            pages.Add(page);
        }

        // Strony.
        return pages;
    }

    // Wysokość elementu zależna od rodzaju.
    private double HeightOf(PdfBlock block) => block switch
    {
        // Nagłówek.
        PdfBlock.Heading heading => (HeadingSize(heading.Level) * 1.5) + (heading.Level <= 2 ? Gap : 2),
        // Linia tekstu (zawinięta).
        PdfBlock.Line line => Wrap(line.Text, _regular, BodySize).Count * BodySize * LeadingFactor + 2,
        // Akapit.
        PdfBlock.Prose prose => ProseLines(prose.Content).Sum(row => row.Height) + Gap,
        // Wzór.
        PdfBlock.Formula formula => FormulaBox(formula).Height + (2 * Gap),
        // Rysunek.
        PdfBlock.Picture picture => PictureHeight(picture) + Gap,
        // Rysunek wektorowy.
        PdfBlock.Drawing drawing => (drawing.Height * DrawingScale(drawing)) + Gap,
        // Nieznany element to błąd programu.
        _ => throw new InvalidOperationException($"Nieznany element {block.GetType().Name}."),
    };

    // Skala rysunku wektorowego: mieści się w kolumnie i w największej wysokości rysunku.
    private static double DrawingScale(PdfBlock.Drawing drawing) =>
        // Najmniejsza z trzech granic.
        drawing.Width <= 0 || drawing.Height <= 0 ? 0 : Math.Min(0.8, Math.Min(ContentWidth / drawing.Width, MaxPictureHeight / drawing.Height));

    // Rysuje jeden element.
    private void Draw(PdfPage page, PdfBlock block, double y, double height)
    {
        // Rysunek zależy od rodzaju.
        switch (block)
        {
            // Nagłówek.
            case PdfBlock.Heading heading:
                {
                    // Rozmiar nagłówka.
                    double size = HeadingSize(heading.Level);
                    // Tekst pogrubiony.
                    page.Save().FillColor(PdfColor.Black).Text(_bold, size, Margin, y + (size * 1.1), heading.Text).Restore();
                    // Nagłówki 1. i 2. poziomu mają kreskę.
                    if (heading.Level <= 2)
                    {
                        // Kreska pod nagłówkiem.
                        page.Save().StrokeColor(PdfColor.Grey(190)).LineWidth(0.6).Line(Margin, y + height - 3, Margin + ContentWidth, y + height - 3).Restore();
                    }

                    // Koniec przypadku.
                    break;
                }

            // Linia tekstu.
            case PdfBlock.Line line:
                {
                    // Linia bazowa.
                    double at = y + BodySize;
                    // Kolor tekstu.
                    page.Save().FillColor(line.Muted ? Muted : PdfColor.Black);
                    // Każda zawinięta linia.
                    foreach (string text in Wrap(line.Text, _regular, BodySize))
                    {
                        // Tekst.
                        page.Text(_regular, BodySize, Margin, at, text);
                        // Następna linia.
                        at += BodySize * LeadingFactor;
                    }

                    // Przywracamy stan grafiki.
                    page.Restore();
                    // Koniec przypadku.
                    break;
                }

            // Akapit.
            case PdfBlock.Prose prose:
                {
                    // Pozycja.
                    double at = y;
                    // Każdy wiersz akapitu.
                    foreach (ProseRow row in ProseLines(prose.Content))
                    {
                        // Wiersz na swojej linii bazowej.
                        row.Draw(page, Margin, at + row.Ascent + ((row.Height - row.Ascent - row.Descent) / 2));
                        // Następny wiersz.
                        at += row.Height;
                    }

                    // Koniec przypadku.
                    break;
                }

            // Wzór.
            case PdfBlock.Formula formula:
                {
                    // Złożony wzór.
                    MathBox box = FormulaBox(formula);
                    // Na środku kolumny.
                    box.Draw(page, Margin + Math.Max(0, (ContentWidth - box.Width) / 2), y + Gap + box.Ascent);
                    // Koniec przypadku.
                    break;
                }

            // Rysunek.
            case PdfBlock.Picture picture:
                // Schemat.
                _painter.Draw(page, picture.Diagram, Margin, y, ContentWidth, PictureBoxHeight(picture), picture.Highlighted);
                // Koniec przypadku.
                break;
            // Rysunek wektorowy: na środku kolumny, w skali.
            case PdfBlock.Drawing drawing:
                {
                    // Skala.
                    double scale = DrawingScale(drawing);
                    // Rysowanie od lewego górnego rogu.
                    page.Save();
                    // Rysunek.
                    drawing.Paint(page, _regular, Margin + Math.Max(0, (ContentWidth - (drawing.Width * scale)) / 2), y, scale);
                    // Przywrócenie stanu.
                    page.Restore();
                    // Koniec przypadku.
                    break;
                }
        }
    }

    // Rozmiar nagłówka według poziomu.
    private static double HeadingSize(int level) => level switch { 1 => 22, 2 => 17, 3 => 14, _ => 12.5 };

    // A formula in 14 pt, shrunk until it fits the width.
    private MathBox FormulaBox(PdfBlock.Formula formula)
    {
        // Rozmiar startowy.
        double size = 14;
        // Układ wzoru.
        MathBox box = _math.Layout(formula.Node, size);
        // Zmniejszamy, dopóki się nie mieści.
        while (box.Width > ContentWidth && size > 6)
        {
            // Mniejszy.
            size *= 0.92;
            // Nowy układ.
            box = _math.Layout(formula.Node, size);
        }

        // Wzór.
        return box;
    }

    // Wysokość miejsca na rysunek.
    private static double PictureBoxHeight(PdfBlock.Picture picture) => PictureScale(picture) * (DiagramPdfPainter.SizeAt(picture.Diagram, 1).Height);

    // Wysokość rysunku (zero dla pustego).
    private static double PictureHeight(PdfBlock.Picture picture) => picture.Diagram.Elements.IsEmpty ? 0 : PictureBoxHeight(picture);

    // Skala rysunku mieszcząca się w kolumnie.
    private static double PictureScale(PdfBlock.Picture picture)
    {
        // Rozmiar w kratkach.
        (double unitsWide, double unitsHigh) = DiagramPdfPainter.SizeAt(picture.Diagram, 1);
        // Skala ograniczona szerokością, wysokością i limitem.
        return Math.Min(MaxPointsPerUnit, Math.Min(ContentWidth / unitsWide, MaxPictureHeight / unitsHigh));
    }

    // The words of a text broken into lines no wider than the column.
    private static List<string> Wrap(string text, PdfFont font, double size)
    {
        // Linie wynikowe.
        List<string> lines = [];
        // Każdy akapit tekstu.
        foreach (string paragraph in text.Split('\n'))
        {
            // Bieżąca linia.
            string current = string.Empty;
            // Każde słowo.
            foreach (string word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                // Linia z dopisanym słowem.
                string candidate = current.Length == 0 ? word : current + " " + word;
                // Za szeroka: zamykamy linię.
                if (current.Length > 0 && font.Measure(candidate, size) > ContentWidth)
                {
                    // Dodajemy linię.
                    lines.Add(current);
                    // Słowo zaczyna nową.
                    current = word;
                }
                // Mieści się.
                else
                {
                    // Dopisujemy słowo.
                    current = candidate;
                }
            }

            // Ostatnia linia akapitu.
            lines.Add(current);
        }

        // Linie.
        return lines;
    }

    // ---- rich text ----

    // Kawałek tekstu sformatowanego: wymiary, czy to odstęp i sposób rysowania.
    private sealed record Piece(double Width, double Ascent, double Descent, bool Glue, Action<PdfPage, double, double> Paint);

    // Wiersz akapitu: kawałki, wymiary i przesunięcie.
    private sealed record ProseRow(IReadOnlyList<Piece> Pieces, double Ascent, double Descent, double Height, double Offset)
    {
        // Rysuje wiersz.
        public void Draw(PdfPage page, double x, double baseline)
        {
            // Początek z przesunięciem.
            double at = x + Offset;
            // Każdy kawałek.
            foreach (Piece piece in Pieces)
            {
                // Rysujemy kawałek.
                piece.Paint(page, at, baseline);
                // Przesuwamy pozycję.
                at += piece.Width;
            }
        }
    }

    // Dzieli tekst sformatowany na wiersze mieszczące się w kolumnie.
    private List<ProseRow> ProseLines(RichText content)
    {
        // Wiersze.
        List<ProseRow> rows = [];
        // Bieżący wiersz.
        List<Piece> line = [];
        // Szerokość bieżącego wiersza.
        double width = 0;

        // Zamyka bieżący wiersz (opcjonalnie wyśrodkowany).
        void Flush(bool centre = false)
        {
            // Odstępy na końcu wiersza usuwamy.
            while (line.Count > 0 && line[^1].Glue)
            {
                // Odejmujemy ich szerokość.
                width -= line[^1].Width;
                // Usuwamy odstęp.
                line.RemoveAt(line.Count - 1);
            }

            // Pusty wiersz pomijamy.
            if (line.Count == 0)
            {
                // Bez wiersza.
                return;
            }

            // Wysokość wiersza.
            double ascent = Math.Max(BodySize * 0.8, line.Max(piece => piece.Ascent));
            // Głębokość wiersza.
            double descent = Math.Max(BodySize * 0.25, line.Max(piece => piece.Descent));
            // Wysokość z odstępem między wierszami.
            double height = Math.Max(BodySize * LeadingFactor, ascent + descent + 3);
            // Dodajemy wiersz.
            rows.Add(new ProseRow([.. line], ascent, descent, height, centre ? Math.Max(0, (ContentWidth - width) / 2) : 0));
            // Nowy pusty wiersz.
            line = [];
            // Szerokość od zera.
            width = 0;
        }

        // Dodaje kawałek, przenosząc do nowego wiersza, gdy się nie mieści.
        void Add(Piece piece)
        {
            // Nie mieści się: zamykamy wiersz.
            if (!piece.Glue && width + piece.Width > ContentWidth && line.Count > 0)
            {
                // Zamykamy.
                Flush();
            }

            // Odstęp na początku wiersza pomijamy.
            if (piece.Glue && line.Count == 0)
            {
                // Bez dodawania.
                return;
            }

            // Dodajemy kawałek.
            line.Add(piece);
            // Zwiększamy szerokość.
            width += piece.Width;
        }

        // Każdy fragment tekstu.
        foreach (RichText.Segment segment in content.Segments)
        {
            // Sposób dodania zależy od rodzaju fragmentu.
            switch (segment)
            {
                // Wzór blokowy: osobny wyśrodkowany wiersz.
                case RichText.MathSegment { Mode: MathDisplayMode.Block } block:
                    // Zamykamy poprzedni wiersz.
                    Flush();
                    // Wzór większą czcionką.
                    MathBox displayed = _math.Layout(block.Node, 13);
                    // Kawałek ze wzorem.
                    line.Add(new Piece(displayed.Width, displayed.Ascent + 3, displayed.Descent + 3, false, (page, x, y) => displayed.Draw(page, x, y)));
                    // Szerokość wzoru.
                    width = displayed.Width;
                    // Wiersz wyśrodkowany.
                    Flush(centre: true);
                    // Koniec przypadku.
                    break;
                // Wzór w tekście.
                case RichText.MathSegment inline:
                    // Wzór w rozmiarze tekstu.
                    MathBox box = _math.Layout(inline.Node, BodySize + 0.5);
                    // Kawałek ze wzorem.
                    Add(new Piece(box.Width, box.Ascent, box.Descent, false, (page, x, y) => box.Draw(page, x, y)));
                    // Koniec przypadku.
                    break;
                // Pogrubienie.
                case RichText.StrongSegment strong:
                    // Słowa pogrubione.
                    AddWords(strong.Text, _bold, Add);
                    // Koniec przypadku.
                    break;
                // Odwołanie.
                case RichText.ReferenceSegment reference:
                    // Słowa podpisu.
                    AddWords(reference.Label, _regular, Add);
                    // Koniec przypadku.
                    break;
                // Zwykły tekst.
                case RichText.TextSegment plain:
                    // Słowa zwykłe.
                    AddWords(plain.Text, _regular, Add);
                    // Koniec przypadku.
                    break;
            }
        }

        // Ostatni wiersz.
        Flush();
        // Wiersze.
        return rows;
    }

    // Dzieli tekst na słowa i odstępy (kawałki).
    private static void AddWords(string text, PdfFont font, Action<Piece> add)
    {
        // Pozycja w tekście.
        int at = 0;
        // Do końca tekstu.
        while (at < text.Length)
        {
            // Czy to odstęp.
            bool space = text[at] is ' ' or '\n';
            // Koniec kawałka.
            int end = at;
            // Do zmiany rodzaju znaku.
            while (end < text.Length && (text[end] is ' ' or '\n') == space)
            {
                // Następny znak.
                end++;
            }

            // Odstęp jako jedna spacja, inaczej słowo.
            string chunk = space ? " " : text[at..end];
            // Szerokość kawałka.
            double chunkWidth = font.Measure(chunk, BodySize);
            // Odstęp.
            if (space)
            {
                // Kawałek-odstęp bez rysowania.
                add(new Piece(chunkWidth, 0, 0, true, (_, _, _) => { }));
            }
            // Słowo.
            else
            {
                // Kawałek-słowo z rysowaniem tekstu.
                add(new Piece(chunkWidth, BodySize * 0.75, BodySize * 0.22, false, (page, x, y) => page.Text(font, BodySize, x, y, chunk)));
            }

            // Dalej.
            at = end;
        }
    }
}
