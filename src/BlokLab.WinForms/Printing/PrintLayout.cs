using System.Collections.Immutable;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Printing;

/// <summary>An item placed on a page: its top edge and its height, in pixels at 96 DPI from the top of the printable area.</summary>
public sealed record PlacedPrintItem(PrintItem Item, float Y, float Height);

/// <summary>One page of the printout.</summary>
public sealed record PrintedPage(ImmutableArray<PlacedPrintItem> Items);

/// <summary>
/// Measures the items of a printout, puts them on pages and draws a page. All in pixels at 96 DPI (a page of 8.27 × 11.69
/// inches is 794 × 1123 pixels); the printing document scales to the printer. A heading never stays alone at the bottom
/// of a page, a formula wider than the page shrinks to fit and a picture taller than the page is scaled down.
/// </summary>
public sealed class PrintLayout : IDisposable
{
    private const float Dpi = 96F;
    private const float ProseSize = 12F * Dpi / 72F;
    private const float InlineSize = 12F * Dpi / 72F;
    private const float BlockSize = 14F * Dpi / 72F;
    private const float Gap = 8F;
    private const int MaximumPictureWidth = 640;

    private readonly GdiMathFont _prose = new(Theme.UiFontFamily);
    private readonly GdiMathFont _strong = new(Theme.UiFontFamily, FontStyle.Bold);
    private readonly GdiMathFont _math = new();
    private readonly MathNodeRenderer _renderer = new();
    private readonly RichTextLayout _rich;

    /// <summary>A layout for pages of <paramref name="pageWidth"/> × <paramref name="pageHeight"/> printable pixels at 96 DPI.</summary>
    public PrintLayout(float pageWidth, float pageHeight)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pageWidth, 50F);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageHeight, 50F);
        PageWidth = pageWidth;
        PageHeight = pageHeight;
        _rich = new RichTextLayout(_prose, _strong, _math);
    }

    /// <summary>The width of the printable area.</summary>
    public float PageWidth { get; }

    /// <summary>The height of the printable area.</summary>
    public float PageHeight { get; }

    /// <summary>The pages, after <see cref="Layout"/>.</summary>
    public ImmutableArray<PrintedPage> Pages { get; private set; } = [];

    /// <summary>The height of <paramref name="item"/> on a page of this width, including the space below it.</summary>
    public float HeightOf(PrintItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item switch
        {
            PrintItem.Heading heading => (HeadingSize(heading.Level) * 1.5F) + (heading.Level <= 2 ? Gap : 2F),
            PrintItem.Line line => LineHeight(line) + 2F,
            PrintItem.Prose prose => _rich.Layout(prose.Content, PageWidth, ProseSize, InlineSize, BlockSize).Height + Gap,
            PrintItem.Formula formula => _renderer.MeasureToFit(formula.Node, new SizeF(PageWidth, float.MaxValue), BlockSize, MathLayout.MinimumSize).Height + (2 * Gap),
            PrintItem.Picture picture => Math.Min(PageHeight, PictureSize(picture).Height) + Gap,
            PrintItem.PageBreak => 0F,
            _ => throw new InvalidOperationException($"Unknown print item {item.GetType().Name}."),
        };
    }

    /// <summary>Puts <paramref name="items"/> on pages: in order, a new page when the next item does not fit, headings kept with what follows.</summary>
    public ImmutableArray<PrintedPage> Layout(IEnumerable<PrintItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var pages = new List<List<PlacedPrintItem>>();
        var page = new List<PlacedPrintItem>();
        float y = 0;
        foreach (PrintItem item in items)
        {
            if (item is PrintItem.PageBreak)
            {
                if (page.Count > 0)
                {
                    pages.Add(page);
                    page = [];
                    y = 0;
                }

                continue;
            }

            float height = HeightOf(item);
            if (y + height > PageHeight && page.Count > 0)
            {
                // The headings at the bottom of the page move with the item that did not fit.
                var carried = new List<PrintItem>();
                while (page.Count > 0 && page[^1].Item is PrintItem.Heading)
                {
                    carried.Insert(0, page[^1].Item);
                    page.RemoveAt(page.Count - 1);
                }

                if (page.Count > 0)
                {
                    pages.Add(page);
                }

                page = [];
                y = 0;
                foreach (PrintItem heading in carried)
                {
                    float headingHeight = HeightOf(heading);
                    page.Add(new PlacedPrintItem(heading, y, headingHeight));
                    y += headingHeight;
                }
            }

            page.Add(new PlacedPrintItem(item, y, height));
            y += height;
        }

        if (page.Count > 0)
        {
            pages.Add(page);
        }

        Pages = [.. pages.Select(onPage => new PrintedPage([.. onPage]))];
        return Pages;
    }

    /// <summary>Draws page <paramref name="index"/> (0-based) on <paramref name="g"/>, whose unit is one pixel at 96 DPI and whose origin is the corner of the printable area.</summary>
    public void DrawPage(Graphics g, int index)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Pages.Length);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        foreach (PlacedPrintItem placed in Pages[index].Items)
        {
            Draw(g, placed);
        }
    }

    /// <summary>The size a picture takes on the page (its width up to the page width and 640 pixels, the height following its shape).</summary>
    public SizeF PictureSize(PrintItem.Picture picture)
    {
        ArgumentNullException.ThrowIfNull(picture);
        using var canvas = Canvas(picture.Diagram, picture, (int)MathF.Min(PageWidth, MaximumPictureWidth), 1);
        float width = MathF.Min(PageWidth, MaximumPictureWidth);
        float height = canvas.ThumbnailHeight((int)width);
        if (height > PageHeight)
        {
            width *= PageHeight / height;
            height = PageHeight;
        }

        return new SizeF(width, height);
    }

    public void Dispose()
    {
        _renderer.Dispose();
        _prose.Dispose();
        _strong.Dispose();
        _math.Dispose();
    }

    private static float HeadingSize(int level) => level switch { 1 => 22F, 2 => 17F, 3 => 14F, _ => 12.5F } * Dpi / 72F;

    private float LineHeight(PrintItem.Line line) => ProseSize * 1.5F * (1 + ((line.Text.Length * ProseSize * 0.5F) / PageWidth > 1 ? (int)((line.Text.Length * ProseSize * 0.5F) / PageWidth) : 0));

    private void Draw(Graphics g, PlacedPrintItem placed)
    {
        switch (placed.Item)
        {
            case PrintItem.Heading heading:
                _strong.Draw(g, heading.Text, HeadingSize(heading.Level), 0, placed.Y + (HeadingSize(heading.Level) * 1.1F), Brushes.Black);
                if (heading.Level <= 2)
                {
                    using var rule = new Pen(Color.Silver);
                    g.DrawLine(rule, 0, placed.Y + (placed.Height - 3), PageWidth, placed.Y + (placed.Height - 3));
                }

                break;
            case PrintItem.Line line:
                using (var brush = new SolidBrush(line.Muted ? Color.DimGray : Color.Black))
                {
                    DrawWrapped(g, line.Text, placed.Y, brush);
                }

                break;
            case PrintItem.Prose prose:
                DrawProse(g, _rich.Layout(prose.Content, PageWidth, ProseSize, InlineSize, BlockSize), placed.Y);
                break;
            case PrintItem.Formula formula:
                MathBox box = _renderer.MeasureToFit(formula.Node, new SizeF(PageWidth, float.MaxValue), BlockSize, MathLayout.MinimumSize);
                _renderer.Draw(g, box, new PointF(MathF.Max(0, (PageWidth - box.Width) / 2), placed.Y + Gap + box.Ascent), Color.Black);
                break;
            case PrintItem.Picture picture:
                DrawPicture(g, picture, placed);
                break;
        }
    }

    private void DrawWrapped(Graphics g, string text, float y, Brush brush)
    {
        using var font = new Font(Theme.UiFontFamily, 12F, GraphicsUnit.Point);
        g.DrawString(text, font, brush, new RectangleF(0, y, PageWidth, float.MaxValue), StringFormat.GenericTypographic);
    }

    private void DrawProse(Graphics g, LaidOutRichText box, float top)
    {
        foreach (RichTextItem item in box.Items)
        {
            switch (item)
            {
                case RichTextItem.Words words:
                    (words.Style == RichTextStyle.Strong ? _strong : _prose).Draw(g, words.Text, words.Size, words.X, top + words.Baseline, Brushes.Black);
                    break;
                case RichTextItem.Formula formula:
                    _renderer.Draw(g, formula.Box, new PointF(formula.X, top + formula.Baseline), Color.Black);
                    break;
            }
        }
    }

    private void DrawPicture(Graphics g, PrintItem.Picture picture, PlacedPrintItem placed)
    {
        SizeF size = PictureSize(picture);
        const int Scale = 2;
        using DiagramCanvas canvas = Canvas(picture.Diagram, picture, (int)size.Width, Scale);
        canvas.Size = new Size((int)size.Width * Scale, (int)size.Height * Scale);
        canvas.FitToView();
        using var bitmap = new Bitmap(canvas.Width, canvas.Height);
        using (Graphics bitmapGraphics = Graphics.FromImage(bitmap))
        {
            canvas.Render(bitmapGraphics);
        }

        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.DrawImage(bitmap, new RectangleF(MathF.Max(0, (PageWidth - size.Width) / 2), placed.Y, size.Width, size.Height));
    }

    // A read-only canvas of the light theme, fitted to the picture; the new and changed elements of a step are marked.
    private static DiagramCanvas Canvas(Diagram diagram, PrintItem.Picture picture, int width, int scale)
    {
        var state = new EditorState(Ui.EditorTexts);
        state.Load(diagram, Ui.PrintDiagram);
        var canvas = new DiagramCanvas(state)
        {
            ReadOnly = true,
            Size = new Size(Math.Max(31, width * scale), Math.Max(31, (int)(width * scale * 0.6))),
            FixedHighlights =
            [
                new DiagramHighlight([.. picture.Added], [], HighlightStyle.New),
                new DiagramHighlight([.. picture.Changed], [], HighlightStyle.Affected),
            ],
        };
        canvas.ApplyTheme(Theme.Light);
        return canvas;
    }
}
