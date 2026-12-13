using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Pdf;

/// <summary>
/// Puts a list of <see cref="PdfBlock"/> on A4 pages: headings, wrapped text, formulas and diagrams as vector drawing with real text. A heading
/// never stays alone at the bottom of a page. Every page gets a number in the footer.
/// </summary>
public sealed class PdfFlowComposer
{
    private const double Margin = 56;
    private const double FooterReserve = 26;
    private const double BodySize = 11;
    private const double LeadingFactor = 1.45;
    private const double Gap = 7;
    private const double MaxPictureHeight = 300;
    private const double MaxPointsPerUnit = 14;

    private static readonly PdfColor Muted = PdfColor.Grey(100);

    private readonly PdfFont _regular;
    private readonly PdfFont _bold;
    private readonly MathPdfLayout _math;
    private readonly DiagramPdfPainter _painter;
    private readonly string _pageNumberFormat;

    /// <summary>A composer using two fonts of a document; <paramref name="pageNumberFormat"/> has {0} for the page and {1} for the page count.</summary>
    public PdfFlowComposer(PdfFont regular, PdfFont bold, string pageNumberFormat)
    {
        ArgumentNullException.ThrowIfNull(regular);
        ArgumentNullException.ThrowIfNull(bold);
        ArgumentNullException.ThrowIfNull(pageNumberFormat);
        _regular = regular;
        _bold = bold;
        _pageNumberFormat = pageNumberFormat;
        _math = new MathPdfLayout(regular);
        _painter = new DiagramPdfPainter(regular);
    }

    /// <summary>The width of the text column in points.</summary>
    public static double ContentWidth => PdfDocument.A4Width - (2 * Margin);

    /// <summary>The height of the text column on a page in points.</summary>
    public static double ContentHeight => PdfDocument.A4Height - (2 * Margin) - FooterReserve;

    /// <summary>
    /// Adds the pages for <paramref name="blocks"/> to <paramref name="document"/>; returns the number of pages added. With a <paramref name="cover"/>
    /// the first page is the title page (counted in „Strona X z Y” but without a number); with a <paramref name="header"/> (the file name) every other
    /// page has it at the top.
    /// </summary>
    public int Compose(PdfDocument document, IEnumerable<PdfBlock> blocks, PdfCover? cover = null, string? header = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(blocks);
        List<List<(PdfBlock Block, double Y, double Height)>> pages = Paginate(blocks);
        int offset = cover is null ? 0 : 1;
        int total = pages.Count + offset;
        int first = document.Pages.Count;
        if (cover is not null)
        {
            DrawCover(document.AddPage(), cover);
        }

        for (int index = 0; index < pages.Count; index++)
        {
            PdfPage page = document.AddPage();
            foreach ((PdfBlock block, double y, double height) in pages[index])
            {
                Draw(page, block, Margin + y, height);
            }

            string number = string.Format(System.Globalization.CultureInfo.InvariantCulture, _pageNumberFormat, index + 1 + offset, total);
            page.Save().FillColor(Muted).Text(_regular, 9, PdfDocument.A4Width - Margin - _regular.Measure(number, 9), PdfDocument.A4Height - Margin + 6, number);
            if (!string.IsNullOrEmpty(header))
            {
                page.Text(_regular, 9, Margin, Margin - 20, header);
                page.StrokeColor(PdfColor.Grey(200)).LineWidth(0.5).Line(Margin, Margin - 14, Margin + ContentWidth, Margin - 14);
            }

            page.Restore();
        }

        return document.Pages.Count - first;
    }

    // The title page: title, task, the diagram, the results, and the date and version at the bottom.
    private void DrawCover(PdfPage page, PdfCover cover)
    {
        double y = Margin + 70;
        page.Save().FillColor(PdfColor.Black);
        double titleSize = 30;
        while (_bold.Measure(cover.Title, titleSize) > ContentWidth && titleSize > 14)
        {
            titleSize -= 2;
        }

        page.Text(_bold, titleSize, Margin, y, cover.Title);
        page.StrokeColor(PdfColor.Grey(160)).LineWidth(1).Line(Margin, y + 14, Margin + ContentWidth, y + 14);
        y += 14 + 30;
        if (cover.Task.Length > 0)
        {
            double size = 16;
            foreach (string line in Wrap(cover.Task, _regular, size))
            {
                page.FillColor(Muted).Text(_regular, size, Margin, y, line);
                y += size * 1.4;
            }

            y += 10;
        }

        if (cover.Diagram is { Elements.IsEmpty: false } diagram)
        {
            double used = _painter.Draw(page, diagram, Margin, y, ContentWidth, 250);
            y += used + 24;
        }

        if (cover.Results.Count > 0)
        {
            page.FillColor(PdfColor.Black).Text(_bold, 14, Margin, y + 12, cover.ResultHeading);
            y += 30;
            foreach (MathBox box in cover.Results.Select(result => FormulaBox(new PdfBlock.Formula(result))))
            {
                if (y + box.Height + 16 > PdfDocument.A4Height - Margin - 40)
                {
                    break;
                }

                box.Draw(page, Margin + Math.Max(0, (ContentWidth - box.Width) / 2), y + box.Ascent);
                y += box.Height + 16;
            }
        }

        page.FillColor(Muted).Text(_regular, 10, Margin, PdfDocument.A4Height - Margin, cover.Footer);
        page.Restore();
    }

    private List<List<(PdfBlock, double, double)>> Paginate(IEnumerable<PdfBlock> blocks)
    {
        List<List<(PdfBlock, double, double)>> pages = [];
        List<(PdfBlock, double, double)> page = [];
        double y = 0;
        foreach (PdfBlock block in blocks)
        {
            double height = HeightOf(block);
            if (y + height > ContentHeight && page.Count > 0)
            {
                // Headings at the bottom of the page move with the block that did not fit.
                List<PdfBlock> carried = [];
                while (page.Count > 0 && page[^1].Item1 is PdfBlock.Heading)
                {
                    carried.Insert(0, page[^1].Item1);
                    page.RemoveAt(page.Count - 1);
                }

                pages.Add(page);
                page = [];
                y = 0;
                foreach (PdfBlock heading in carried)
                {
                    double headingHeight = HeightOf(heading);
                    page.Add((heading, y, headingHeight));
                    y += headingHeight;
                }
            }

            page.Add((block, y, Math.Min(height, ContentHeight)));
            y += height;
        }

        if (page.Count > 0 || pages.Count == 0)
        {
            pages.Add(page);
        }

        return pages;
    }

    private double HeightOf(PdfBlock block) => block switch
    {
        PdfBlock.Heading heading => (HeadingSize(heading.Level) * 1.5) + (heading.Level <= 2 ? Gap : 2),
        PdfBlock.Line line => Wrap(line.Text, _regular, BodySize).Count * BodySize * LeadingFactor + 2,
        PdfBlock.Prose prose => ProseLines(prose.Content).Sum(row => row.Height) + Gap,
        PdfBlock.Formula formula => FormulaBox(formula).Height + (2 * Gap),
        PdfBlock.Picture picture => PictureHeight(picture) + Gap,
        _ => throw new InvalidOperationException($"Nieznany element {block.GetType().Name}."),
    };

    private void Draw(PdfPage page, PdfBlock block, double y, double height)
    {
        switch (block)
        {
            case PdfBlock.Heading heading:
                {
                    double size = HeadingSize(heading.Level);
                    page.Save().FillColor(PdfColor.Black).Text(_bold, size, Margin, y + (size * 1.1), heading.Text).Restore();
                    if (heading.Level <= 2)
                    {
                        page.Save().StrokeColor(PdfColor.Grey(190)).LineWidth(0.6).Line(Margin, y + height - 3, Margin + ContentWidth, y + height - 3).Restore();
                    }

                    break;
                }

            case PdfBlock.Line line:
                {
                    double at = y + BodySize;
                    page.Save().FillColor(line.Muted ? Muted : PdfColor.Black);
                    foreach (string text in Wrap(line.Text, _regular, BodySize))
                    {
                        page.Text(_regular, BodySize, Margin, at, text);
                        at += BodySize * LeadingFactor;
                    }

                    page.Restore();
                    break;
                }

            case PdfBlock.Prose prose:
                {
                    double at = y;
                    foreach (ProseRow row in ProseLines(prose.Content))
                    {
                        row.Draw(page, Margin, at + row.Ascent + ((row.Height - row.Ascent - row.Descent) / 2));
                        at += row.Height;
                    }

                    break;
                }

            case PdfBlock.Formula formula:
                {
                    MathBox box = FormulaBox(formula);
                    box.Draw(page, Margin + Math.Max(0, (ContentWidth - box.Width) / 2), y + Gap + box.Ascent);
                    break;
                }

            case PdfBlock.Picture picture:
                _painter.Draw(page, picture.Diagram, Margin, y, ContentWidth, PictureBoxHeight(picture), picture.Highlighted);
                break;
        }
    }

    private static double HeadingSize(int level) => level switch { 1 => 22, 2 => 17, 3 => 14, _ => 12.5 };

    // A formula in 14 pt, shrunk until it fits the width.
    private MathBox FormulaBox(PdfBlock.Formula formula)
    {
        double size = 14;
        MathBox box = _math.Layout(formula.Node, size);
        while (box.Width > ContentWidth && size > 6)
        {
            size *= 0.92;
            box = _math.Layout(formula.Node, size);
        }

        return box;
    }

    private static double PictureBoxHeight(PdfBlock.Picture picture) => PictureScale(picture) * (DiagramPdfPainter.SizeAt(picture.Diagram, 1).Height);

    private static double PictureHeight(PdfBlock.Picture picture) => picture.Diagram.Elements.IsEmpty ? 0 : PictureBoxHeight(picture);

    private static double PictureScale(PdfBlock.Picture picture)
    {
        (double unitsWide, double unitsHigh) = DiagramPdfPainter.SizeAt(picture.Diagram, 1);
        return Math.Min(MaxPointsPerUnit, Math.Min(ContentWidth / unitsWide, MaxPictureHeight / unitsHigh));
    }

    // The words of a text broken into lines no wider than the column.
    private static List<string> Wrap(string text, PdfFont font, double size)
    {
        List<string> lines = [];
        foreach (string paragraph in text.Split('\n'))
        {
            string current = string.Empty;
            foreach (string word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string candidate = current.Length == 0 ? word : current + " " + word;
                if (current.Length > 0 && font.Measure(candidate, size) > ContentWidth)
                {
                    lines.Add(current);
                    current = word;
                }
                else
                {
                    current = candidate;
                }
            }

            lines.Add(current);
        }

        return lines;
    }

    // ---- rich text ----

    private sealed record Piece(double Width, double Ascent, double Descent, bool Glue, Action<PdfPage, double, double> Paint);

    private sealed record ProseRow(IReadOnlyList<Piece> Pieces, double Ascent, double Descent, double Height, double Offset)
    {
        public void Draw(PdfPage page, double x, double baseline)
        {
            double at = x + Offset;
            foreach (Piece piece in Pieces)
            {
                piece.Paint(page, at, baseline);
                at += piece.Width;
            }
        }
    }

    private List<ProseRow> ProseLines(RichText content)
    {
        List<ProseRow> rows = [];
        List<Piece> line = [];
        double width = 0;

        void Flush(bool centre = false)
        {
            while (line.Count > 0 && line[^1].Glue)
            {
                width -= line[^1].Width;
                line.RemoveAt(line.Count - 1);
            }

            if (line.Count == 0)
            {
                return;
            }

            double ascent = Math.Max(BodySize * 0.8, line.Max(piece => piece.Ascent));
            double descent = Math.Max(BodySize * 0.25, line.Max(piece => piece.Descent));
            double height = Math.Max(BodySize * LeadingFactor, ascent + descent + 3);
            rows.Add(new ProseRow([.. line], ascent, descent, height, centre ? Math.Max(0, (ContentWidth - width) / 2) : 0));
            line = [];
            width = 0;
        }

        void Add(Piece piece)
        {
            if (!piece.Glue && width + piece.Width > ContentWidth && line.Count > 0)
            {
                Flush();
            }

            if (piece.Glue && line.Count == 0)
            {
                return;
            }

            line.Add(piece);
            width += piece.Width;
        }

        foreach (RichText.Segment segment in content.Segments)
        {
            switch (segment)
            {
                case RichText.MathSegment { Mode: MathDisplayMode.Block } block:
                    Flush();
                    MathBox displayed = _math.Layout(block.Node, 13);
                    line.Add(new Piece(displayed.Width, displayed.Ascent + 3, displayed.Descent + 3, false, (page, x, y) => displayed.Draw(page, x, y)));
                    width = displayed.Width;
                    Flush(centre: true);
                    break;
                case RichText.MathSegment inline:
                    MathBox box = _math.Layout(inline.Node, BodySize + 0.5);
                    Add(new Piece(box.Width, box.Ascent, box.Descent, false, (page, x, y) => box.Draw(page, x, y)));
                    break;
                case RichText.StrongSegment strong:
                    AddWords(strong.Text, _bold, Add);
                    break;
                case RichText.ReferenceSegment reference:
                    AddWords(reference.Label, _regular, Add);
                    break;
                case RichText.TextSegment plain:
                    AddWords(plain.Text, _regular, Add);
                    break;
            }
        }

        Flush();
        return rows;
    }

    private static void AddWords(string text, PdfFont font, Action<Piece> add)
    {
        int at = 0;
        while (at < text.Length)
        {
            bool space = text[at] is ' ' or '\n';
            int end = at;
            while (end < text.Length && (text[end] is ' ' or '\n') == space)
            {
                end++;
            }

            string chunk = space ? " " : text[at..end];
            double chunkWidth = font.Measure(chunk, BodySize);
            if (space)
            {
                add(new Piece(chunkWidth, 0, 0, true, (_, _, _) => { }));
            }
            else
            {
                add(new Piece(chunkWidth, BodySize * 0.75, BodySize * 0.22, false, (page, x, y) => page.Text(font, BodySize, x, y, chunk)));
            }

            at = end;
        }
    }
}
