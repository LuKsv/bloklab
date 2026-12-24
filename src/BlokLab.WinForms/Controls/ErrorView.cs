// Przestrzeń nazw motywów.
using BlokLab.WinForms.Theming;

// Przestrzeń nazw własnych kontrolek.
namespace BlokLab.WinForms.Controls;

/// <summary>
/// A message about a mistake, as on the website (<c>.expression-error</c>): a yellow panel with a red edge, the message,
/// and optionally the typed text with the wrong character marked (bold, wavy red line).
/// </summary>
// Ramka błędu: komunikat i tekst z zaznaczonym miejscem; dziedziczy po Control i realizuje IThemed.
public sealed class ErrorView : Control, IThemed
{
    // Czcionka o stałej szerokości.
    private static readonly string MonospaceFamily = FontFamily.Families.Any(f => f.Name == "Cascadia Mono") ? "Cascadia Mono" : "Consolas";
    // Ustawienia rysowania komunikatu.
    private const TextFormatFlags MessageFlags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.TextBoxControl;
    // Ustawienia rysowania tekstu źródłowego.
    private const TextFormatFlags SourceFlags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
    // Bieżąca paleta.
    private ThemePalette _palette = Theme.Light;
    // Komunikat.
    private string _message = "";
    // Tekst źródłowy.
    private string? _source;
    // Miejsce błędu.
    private int? _position;
    // Czcionka stała.
    private Font? _mono;
    // Czcionka stała pogrubiona.
    private Font? _monoBold;

    /// <summary>An empty error view.</summary>
    // Konstruktor.
    public ErrorView()
    {
        // Rysowanie własne z podwójnym buforem.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        // Rola: alert.
        AccessibleRole = AccessibleRole.Alert;
    }

    /// <summary>The message (Polish: what is wrong and how to fix it).</summary>
    // Komunikat.
    public string Message => _message;

    /// <summary>The typed text shown under the message, or null.</summary>
    // Tekst źródłowy.
    public string? Source => _source;

    /// <summary>The marked character in <see cref="Source"/> (may equal its length: the place after the end), or null.</summary>
    // Miejsce błędu.
    public int? Position => _position;

    /// <summary>Shows <paramref name="message"/> and, when <paramref name="position"/> is given, <paramref name="source"/> with that place marked.</summary>
    // Pokazuje błąd.
    public void Show(string message, string? source, int? position)
    {
        // Komunikat.
        _message = message;
        // Tekst tylko przy znanym miejscu.
        _source = position is null ? null : source;
        // Miejsce.
        _position = position;
        // Nazwa dla czytników ekranu.
        AccessibleName = message;
        // Opis z zaznaczonym miejscem.
        AccessibleDescription = _source is null ? null : $"{Ui.ExpressionErrorAt}: {Before}[{At}]{After}";
        // Odświeżamy.
        Invalidate();
    }

    // The source split around the marked place; after the end a space is marked (as on the website).
    internal string Before => _source is null || _position is not int p ? "" : _source[..Math.Min(p, _source.Length)];

    // Zaznaczony znak.
    internal string At => _source is null || _position is not int p ? "" : p < _source.Length ? _source[p].ToString() : " ";

    // Tekst za zaznaczonym znakiem.
    internal string After => _source is null || _position is not int p ? "" : p + 1 < _source.Length ? _source[(p + 1)..] : "";

    // Margines pionowy.
    private int Pad => LogicalToDeviceUnits(Theme.Space(3));

    // Margines poziomy.
    private int PadX => LogicalToDeviceUnits(Theme.Space(4));

    // Szerokość czerwonej krawędzi.
    private int Edge => LogicalToDeviceUnits(4);

    // Czcionka stała (tworzona raz).
    private Font Mono => _mono ??= new Font(MonospaceFamily, Font.SizeInPoints);

    // Pogrubiona (tworzona raz).
    private Font MonoBold => _monoBold ??= new Font(MonospaceFamily, Font.SizeInPoints, FontStyle.Bold);

    /// <summary>The height needed at <paramref name="width"/> pixels.</summary>
    // Wysokość potrzebna przy danej szerokości.
    public int MeasureHeight(int width)
    {
        // Szerokość tekstu.
        int textWidth = Math.Max(1, width - Edge - (2 * PadX));
        // Wysokość komunikatu.
        int height = TextRenderer.MeasureText(_message, Font, new Size(textWidth, int.MaxValue), MessageFlags).Height;
        // Jest tekst źródłowy…
        if (_source is not null)
        {
            // …dodajemy jego wiersz.
            height += LogicalToDeviceUnits(Theme.Space(1)) + TextRenderer.MeasureText("Ag", Mono, Size.Empty, SourceFlags).Height + LogicalToDeviceUnits(4);
        }

        // Z marginesami.
        return height + (2 * Pad);
    }

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Zapamiętujemy paletę.
        _palette = palette;
        // Odświeżamy.
        Invalidate();
    }

    // Zmiana czcionki…
    protected override void OnFontChanged(EventArgs e)
    {
        // …metoda bazowa…
        base.OnFontChanged(e);
        // …zwalniamy…
        _mono?.Dispose();
        // …obie czcionki…
        _monoBold?.Dispose();
        // …i tworzymy…
        _mono = null;
        // …na nowo przy potrzebie.
        _monoBold = null;
    }

    // Rysowanie.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Metoda bazowa.
        base.OnPaint(e);
        // Grafika.
        Graphics g = e.Graphics;
        // Tło rodzica.
        g.Clear(Parent?.BackColor ?? _palette.Bg);
        // The panel, then its red left edge clipped to the same rounded outline.
        float radius = LogicalToDeviceUnits(Theme.Radius);
        // Tło ramki.
        RoundedRectangle.Paint(g, ClientRectangle, radius, _palette.ErrorBg, _palette.ErrorBg, 0);
        // Kształt, obszar i pędzel krawędzi…
        using (System.Drawing.Drawing2D.GraphicsPath outline = RoundedRectangle.Path(new RectangleF(0, 0, Width - 1, Height - 1), radius))
        using (var clip = new Region(outline))
        using (var edge = new SolidBrush(_palette.HlReplaced))
        {
            // …przycinamy…
            g.SetClip(clip, System.Drawing.Drawing2D.CombineMode.Replace);
            // …czerwona krawędź…
            g.FillRectangle(edge, 0, 0, Edge, Height);
            // …bez przycinania.
            g.ResetClip();
        }

        // Lewa krawędź tekstu.
        int x = Edge + PadX;
        // Szerokość.
        int textWidth = Math.Max(1, Width - x - PadX);
        // Rozmiar komunikatu.
        Size message = TextRenderer.MeasureText(_message, Font, new Size(textWidth, int.MaxValue), MessageFlags);
        // Komunikat.
        TextRenderer.DrawText(g, _message, Font, new Rectangle(x, Pad, textWidth, message.Height), _palette.ErrorText, MessageFlags);
        // Brak tekstu źródłowego…
        if (_source is null)
        {
            // …koniec.
            return;
        }

        // Góra wiersza.
        int y = Pad + message.Height + LogicalToDeviceUnits(Theme.Space(1));
        // Szerokość przed znakiem.
        int before = TextRenderer.MeasureText(g, Before, Mono, Size.Empty, SourceFlags).Width;
        // Szerokość znaku.
        int at = TextRenderer.MeasureText(g, At, MonoBold, Size.Empty, SourceFlags).Width;
        // Wysokość wiersza.
        int height = TextRenderer.MeasureText(g, "Ag", Mono, Size.Empty, SourceFlags).Height;
        // Tekst przed.
        TextRenderer.DrawText(g, Before, Mono, new Point(x, y), _palette.ErrorText, SourceFlags);
        // Znak (pogrubiony).
        TextRenderer.DrawText(g, At, MonoBold, new Point(x + before, y), _palette.ErrorText, SourceFlags);
        // Tekst po.
        TextRenderer.DrawText(g, After, Mono, new Point(x + before + at, y), _palette.ErrorText, SourceFlags);
        // Falka pod znakiem.
        RoundedRectangle.Wave(g, _palette.HlReplaced, x + before, x + before + Math.Max(at, height / 2), y + height + 1, LogicalToDeviceUnits(2), LogicalToDeviceUnits(1) * 1.5F);
    }

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne…
        if (disposing)
        {
            // …czcionka…
            _mono?.Dispose();
            // …pogrubiona.
            _monoBold?.Dispose();
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }
}
