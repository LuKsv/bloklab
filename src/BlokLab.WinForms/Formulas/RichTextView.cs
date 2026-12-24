// Biblioteki: kolekcje, atrybuty projektanta, grafika, tekst; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw rysowania wzorów.
namespace BlokLab.WinForms.Formulas;

/// <summary>
/// Shows <see cref="RichText"/> like the website's <c>RichTextView</c>: prose in the interface font, formulas inline or on
/// their own line, references in the link colour with a dotted underline. Moving the mouse over a reference raises
/// <see cref="ReferenceHover"/>, so the canvas can highlight the elements it names.
/// </summary>
// Kontrolka tekstu z wzorami i odwołaniami; dziedziczy po Control i realizuje IThemed.
public sealed class RichTextView : Control, IThemed
{
    /// <summary>Prose size in points (the website: 16 px body text).</summary>
    // Rozmiar tekstu (punkty).
    public const float ProsePoints = 12F;

    // Czcionka zwykła.
    private readonly GdiMathFont _prose = new(Theme.UiFontFamily);
    // Czcionka pogrubiona.
    private readonly GdiMathFont _strong = new(Theme.UiFontFamily, FontStyle.Bold);
    // Czcionka wzorów.
    private readonly GdiMathFont _math = new();
    // Rysowanie wzorów.
    private readonly MathNodeRenderer _renderer = new();
    // Układanie.
    private readonly RichTextLayout _layout;
    // Treść.
    private RichText? _content;
    // Ułożona treść.
    private LaidOutRichText? _box;
    // Szerokość ułożenia.
    private int _boxWidth;
    // Odwołanie pod myszą.
    private int _hovered = -1;

    /// <summary>An empty view.</summary>
    // Konstruktor.
    public RichTextView()
    {
        // Rysowanie własne z podwójnym buforem.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        // Układanie z czcionkami.
        _layout = new RichTextLayout(_prose, _strong, _math);
        // Rola: tekst.
        AccessibleRole = AccessibleRole.StaticText;
    }

    /// <summary>The text shown; <see langword="null"/> shows nothing.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RichText? Content
    {
        // Odczyt.
        get => _content;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _content = value;
            // …bez odwołania pod myszą…
            _hovered = -1;
            // …układamy na nowo.
            Relayout();
        }
    }

    /// <summary>The colour of references (the theme's link colour).</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color LinkColor { get; set; } = Theme.Light.Link;

    /// <summary>Raised when the mouse enters a reference (its element ids) or leaves it (empty ids).</summary>
    // Zdarzenie: najechano na odwołanie.
    public event EventHandler<ReferenceHoverEventArgs>? ReferenceHover;

    /// <summary>The index of the reference under the mouse in <see cref="LayoutFor"/>'s references, or -1.</summary>
    // Odwołanie pod myszą (do testów).
    internal int HoveredReference => _hovered;

    /// <summary>The text laid out for <paramref name="width"/> pixels at the current DPI.</summary>
    // Ułożenie dla szerokości.
    public LaidOutRichText LayoutFor(int width)
    {
        // Brak treści…
        if (_content is null || width <= 0)
        {
            // …puste.
            return LaidOutRichText.Empty;
        }

        // Inna szerokość…
        if (_box is null || _boxWidth != width)
        {
            // …skala DPI…
            float scale = DeviceDpi / 72F;
            // …układamy…
            _box = _layout.Layout(_content, width, ProsePoints * scale, MathView.InlinePoints * scale, MathView.BlockPoints * scale);
            // …zapamiętujemy szerokość.
            _boxWidth = width;
        }

        // Ułożenie.
        return _box;
    }

    // Preferowany rozmiar.
    public override Size GetPreferredSize(Size proposedSize)
    {
        // Szerokość.
        int width = proposedSize.Width is > 0 and < int.MaxValue ? proposedSize.Width - Padding.Horizontal : Math.Max(1, ClientSize.Width - Padding.Horizontal);
        // Ułożenie.
        LaidOutRichText box = LayoutFor(Math.Max(1, width));
        // Rozmiar z wypełnieniem.
        return new Size((int)MathF.Ceiling(box.Width) + Padding.Horizontal, (int)MathF.Ceiling(box.Height) + Padding.Vertical);
    }

    /// <summary>Updates the hovered reference for the mouse at <paramref name="location"/> (client coordinates).</summary>
    // Najechanie myszą w punkcie.
    internal void HoverAt(Point location)
    {
        // Ułożenie.
        LaidOutRichText box = LayoutFor(ContentWidth);
        // Punkt w treści.
        PointF point = new(location.X - Padding.Left, location.Y - Padding.Top);
        // Indeks odwołania.
        int index = -1;
        // Dla każdego odwołania…
        for (int i = 0; i < box.References.Length && index < 0; i++)
        {
            // …zawiera punkt…
            if (box.References[i].Contains(point))
            {
                // …zapamiętujemy.
                index = i;
            }
        }

        // Bez zmiany…
        if (index == _hovered)
        {
            // …koniec.
            return;
        }

        // Zapamiętujemy.
        _hovered = index;
        // Kursor pomocy nad odwołaniem.
        Cursor = index >= 0 ? Cursors.Help : Cursors.Default;
        // Odświeżamy.
        Invalidate();
        // Zdarzenie z id elementów.
        ReferenceHover?.Invoke(this, new ReferenceHoverEventArgs(index >= 0 ? box.References[index].ElementIds : ImmutableArray<string>.Empty));
    }

    // Szerokość treści.
    private int ContentWidth => Math.Max(1, ClientSize.Width - Padding.Horizontal);

    // Ruch myszy.
    protected override void OnMouseMove(MouseEventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseMove(e);
        // Najechanie.
        HoverAt(e.Location);
    }

    // Wyjście myszy.
    protected override void OnMouseLeave(EventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseLeave(e);
        // Poza treścią.
        HoverAt(new Point(-1, -1));
    }

    // Rysowanie.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Metoda bazowa.
        base.OnPaint(e);
        // Ułożenie.
        LaidOutRichText box = LayoutFor(ContentWidth);
        // Grafika.
        Graphics g = e.Graphics;
        // Wygładzanie.
        g.SmoothingMode = SmoothingMode.AntiAlias;
        // Wygładzony tekst.
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        // Pędzel tekstu.
        using var text = new SolidBrush(ForeColor);
        // Pędzel odwołań.
        using var link = new SolidBrush(LinkColor);
        // Dla każdego elementu…
        foreach (RichTextItem item in box.Items)
        {
            // …według rodzaju…
            switch (item)
            {
                // …słowa…
                case RichTextItem.Words w:
                    // …X…
                    float x = Padding.Left + w.X;
                    // …linia bazowa…
                    float baseline = Padding.Top + w.Baseline;
                    // …czcionka…
                    GdiMathFont font = w.Style == RichTextStyle.Strong ? _strong : _prose;
                    // …tekst…
                    font.Draw(g, w.Text, w.Size, x, baseline, w.Style == RichTextStyle.Reference ? link : text);
                    // …odwołanie…
                    if (w.Style == RichTextStyle.Reference)
                    {
                        // Dotted underline as on the website; solid while the mouse is over the reference.
                        using var pen = new Pen(LinkColor, Math.Max(1F, w.Size / 16F)) { DashStyle = w.Reference == _hovered ? DashStyle.Solid : DashStyle.Dot };
                        // …położenie podkreślenia…
                        float underline = MathF.Round(baseline + (w.Size * 0.12F)) + 0.5F;
                        // …szerokość…
                        float width = box.References[w.Reference].Areas.FirstOrDefault(a => Math.Abs(a.X - w.X) < 0.01F).Width;
                        // …podkreślenie…
                        g.DrawLine(pen, x, underline, x + (width > 0 ? width : w.Width), underline);
                    }

                    // …koniec.
                    break;
                // Wzór…
                case RichTextItem.Formula f:
                    // …rysujemy…
                    _renderer.Draw(g, f.Box, new PointF(MathF.Round(Padding.Left + f.X), MathF.Round(Padding.Top + f.Baseline)), ForeColor);
                    // …koniec.
                    break;
            }
        }
    }

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Kolor odwołań.
        LinkColor = palette.Link;
        // Odświeżamy.
        Invalidate();
    }

    // Zmiana DPI.
    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        // Metoda bazowa.
        base.OnDpiChangedAfterParent(e);
        // Układamy na nowo.
        Relayout();
    }

    // Układa na nowo.
    private void Relayout()
    {
        // Zapominamy ułożenie.
        _box = null;
        // Nazwa dla czytników ekranu.
        AccessibleName = _content?.ToPlainText();
        // Rodzic układa na nowo.
        Parent?.PerformLayout(this, nameof(Content));
        // Odświeżamy.
        Invalidate();
    }

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne…
        if (disposing)
        {
            // …rysowanie wzorów…
            _renderer.Dispose();
            // …czcionka…
            _prose.Dispose();
            // …pogrubiona…
            _strong.Dispose();
            // …wzorów.
            _math.Dispose();
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }
}
