// Biblioteka z atrybutami dla projektanta; potem wzory i motywy.
using System.ComponentModel;
using BlokLab.Algebra.Display;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw rysowania wzorów.
namespace BlokLab.WinForms.Formulas;

/// <summary>
/// Shows one formula, like the website's <c>MathView</c>: a block formula (on its own line, centred, larger) or an
/// inline one. Sizes follow the website (body text 12 pt; block formulas ×1.35, inline ×1.1) and the monitor DPI.
/// The right-click menu copies the formula as text or LaTeX, like the website's copy buttons.
/// </summary>
// Kontrolka pokazująca wzór; dziedziczy po Control i realizuje IThemed (kolory wyróżnień z palety).
public sealed class MathView : Control, IThemed
{
    /// <summary>Formula size in points for a block formula (the website: 1.35 × 16 px).</summary>
    // Rozmiar wzoru wyświetlanego (punkty).
    public const float BlockPoints = 16.2F;

    /// <summary>Formula size in points for an inline formula (the website: 1.1 × 16 px).</summary>
    // Rozmiar wzoru w linii (punkty).
    public const float InlinePoints = 13.2F;

    // Rysowanie wzorów.
    private readonly MathNodeRenderer _renderer = new();
    // Wzór.
    private MathNode? _node;
    // Czy wyświetlany.
    private bool _block = true;
    // Ułożony wzór.
    private MathBox? _box;

    // Funkcja kopiowania.
    private readonly Func<string, bool> _copy;

    /// <summary>An empty view that copies to the Windows clipboard.</summary>
    // Konstruktor bez parametrów (dla projektanta).
    public MathView()
        : this(BlokLab.WinForms.Controls.WindowsClipboard.SetText)
    {
    }

    /// <summary>An empty view that copies with <paramref name="copy"/> (true when the text was copied; tests use a fake).</summary>
    // Konstruktor z funkcją kopiowania.
    public MathView(Func<string, bool> copy)
    {
        // Funkcja nie może być null.
        _copy = copy ?? throw new ArgumentNullException(nameof(copy));
        // Rysowanie własne z podwójnym buforem.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        // Pozycja „Kopiuj jako tekst”.
        CopyTextItem = new ToolStripMenuItem(Ui.CopyAsText, image: null, (_, _) => CopyAsText());
        // Pozycja „Kopiuj jako LaTeX”.
        CopyLatexItem = new ToolStripMenuItem(Ui.CopyAsLatex, image: null, (_, _) => CopyAsLatex());
        // Menu podręczne.
        ContextMenuStrip = new ContextMenuStrip();
        // Pozycje.
        ContextMenuStrip.Items.AddRange([CopyTextItem, CopyLatexItem]);
        // Bez wzoru menu się nie otwiera.
        ContextMenuStrip.Opening += (_, e) => e.Cancel = _node is null;
    }

    /// <summary>„Kopiuj jako tekst” in the right-click menu.</summary>
    // Pozycja „Kopiuj jako tekst”.
    public ToolStripMenuItem CopyTextItem { get; }

    /// <summary>„Kopiuj jako LaTeX” in the right-click menu.</summary>
    // Pozycja „Kopiuj jako LaTeX”.
    public ToolStripMenuItem CopyLatexItem { get; }

    /// <summary>Copies the formula as plain text (the same text as the website's button); false when nothing was copied.</summary>
    // Kopiuje jako tekst.
    public bool CopyAsText() => _node is not null && _copy(TextFormatter.Format(_node));

    /// <summary>Copies the formula as LaTeX; false when nothing was copied.</summary>
    // Kopiuje jako LaTeX.
    public bool CopyAsLatex() => _node is not null && _copy(LatexFormatter.Format(_node));

    /// <summary>The formula; <see langword="null"/> shows nothing.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public MathNode? Node
    {
        // Odczyt.
        get => _node;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _node = value;
            // …układamy na nowo.
            Relayout();
        }
    }

    /// <summary>Whether this is a block formula (default) or an inline one.</summary>
    // Atrybut: wartość domyślna prawda.
    [DefaultValue(true)]
    public bool Block
    {
        // Odczyt.
        get => _block;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _block = value;
            // …układamy na nowo.
            Relayout();
        }
    }

    /// <summary>Whether a formula wider than the view is drawn smaller so that it fits (down to the smallest readable size).</summary>
    // Atrybut: wartość domyślna fałsz.
    [DefaultValue(false)]
    public bool FitWidth { get; set; }

    /// <summary>
    /// The laid-out formula for <paramref name="width"/> pixels: with <see cref="FitWidth"/> a wider formula is shrunk,
    /// to at most 60 % of its size (smaller would be hard to read); null without a formula.
    /// </summary>
    // Wzór dopasowany do szerokości.
    internal MathBox? BoxFor(int width)
    {
        // Brak wzoru…
        if (Box is not { } box || _node is null)
        {
            // …null.
            return null;
        }

        // Zmniejszony, gdy można i trzeba, inaczej zwykły.
        return FitWidth && box.Width > width && width > 0
            ? _renderer.MeasureToFit(_node, new SizeF(width, float.MaxValue), FormulaPixels, FormulaPixels * 0.6F)
            : box;
    }

    /// <summary>The font size of the formula in pixels at the current DPI.</summary>
    // Rozmiar wzoru w pikselach.
    public float FormulaPixels => (_block ? BlockPoints : InlinePoints) * DeviceDpi / 72F;

    /// <summary>The laid-out formula, or <see langword="null"/> when there is none.</summary>
    // Ułożony wzór (liczony raz).
    public MathBox? Box => _box ??= _node is null ? null : _renderer.Measure(_node, FormulaPixels, _block);

    // Preferowany rozmiar.
    public override Size GetPreferredSize(Size proposedSize)
    {
        // Brak wzoru…
        if (Box is not { } box)
        {
            // …tylko wypełnienie.
            return Padding.Size;
        }

        // Wzór z wypełnieniem.
        return new Size((int)MathF.Ceiling(box.Width) + Padding.Horizontal, (int)MathF.Ceiling(box.Height) + Padding.Vertical);
    }

    // Rysowanie.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Metoda bazowa.
        base.OnPaint(e);
        // Brak wzoru…
        if (Box is not { } box)
        {
            // …koniec.
            return;
        }

        // Obszar.
        Rectangle area = new(Padding.Left, Padding.Top, ClientSize.Width - Padding.Horizontal, ClientSize.Height - Padding.Vertical);
        // Dopasowany do szerokości.
        box = BoxFor(area.Width) ?? box;

        // Too wide even so: the beginning (such as „Y/U =”) stays visible, the end is cut.
        float x = _block && box.Width <= area.Width ? area.Left + ((area.Width - box.Width) / 2) : area.Left;
        // Linia bazowa.
        float baseline = area.Top + ((area.Height - box.Height) / 2) + box.Ascent;
        // Rysujemy.
        _renderer.Draw(e.Graphics, box, new PointF(MathF.Round(x), MathF.Round(baseline)), ForeColor);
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
        // Nazwa dla czytników ekranu: wzór w zapisie mówionym (LDZ-027).
        AccessibleName = _node is null ? null : SpokenFormatter.Format(_node);
        // Opis: ten sam wzór w zapisie z tablicy.
        AccessibleDescription = _node is null ? null : UnicodeFormatter.Format(_node);
        // Rodzic układa na nowo.
        Parent?.PerformLayout(this, nameof(Node));
        // Odświeżamy.
        Invalidate();
    }

    /// <summary>The renderer, with the colours of the highlights from the palette.</summary>
    // Rysowanie wzorów (dla testów i podglądu).
    internal MathNodeRenderer Renderer => _renderer;

    /// <summary>The highlights use <c>HlNew</c>, <c>HlReplaced</c> and <c>HlAffected</c>; in high contrast only an underline (LDZ-008).</summary>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Kolor nowej części.
        _renderer.NewColour = palette.HlNew;
        // Kolor części zastąpionej.
        _renderer.ReplacedColour = palette.HlReplaced;
        // Kolor uwagi.
        _renderer.NoteColour = palette.HlAffected;
        // Wysoki kontrast: tylko podkreślenie.
        _renderer.UnderlineOnly = palette.HighContrast;
        // Odświeżamy.
        Invalidate();
    }

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne…
        if (disposing)
        {
            // …menu…
            ContextMenuStrip?.Dispose();
            // …rysowanie wzorów.
            _renderer.Dispose();
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }
}
