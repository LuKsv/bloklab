// Biblioteki: atrybuty projektanta, liczby zespolone; potem przestrzenie nazw projektu.
using System.ComponentModel;
using System.Numerics;
using BlokLab.Engine.Numeric;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw wykresów.
namespace BlokLab.WinForms.Plots;

/// <summary>The poles (×) and zeros (○) on the s plane (the twin of the website's <c>PoleZeroMap.razor</c>); the mouse shows the value of a marker.</summary>
// Mapa biegunów i zer; dziedziczy po Control, realizuje IThemed, rysowana w OnPaint.
public sealed class PoleZeroMapView : Control, IThemed
{
    // Paleta.
    private ThemePalette _palette = Theme.Light;
    // Bieguny i zera.
    private PolesAndZeros? _roots;
    // Oś rzeczywista.
    private PlotAxis _re = PlotTicks.Nice(-1, 1);
    // Oś urojona.
    private PlotAxis _im = PlotTicks.Nice(-1, 1);
    // Znaczniki.
    private IReadOnlyList<PlotMarker> _markers = [];
    // Znacznik pod myszą.
    private PlotMarker? _hover;

    /// <summary>An empty map.</summary>
    // Konstruktor.
    public PoleZeroMapView()
    {
        // Bez migotania, rysowanie własne.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        // Rola: grafika.
        AccessibleRole = AccessibleRole.Graphic;
        // Nazwa dla czytników ekranu.
        AccessibleName = Ui.PoleZeroMapLabel;
    }

    /// <summary>The poles and zeros to draw.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (bieguny i zera).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public PolesAndZeros? Roots
    {
        // Odczyt.
        get => _roots;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _roots = value;
            // …przeliczamy.
            Recompute();
        }
    }

    /// <summary>The markers (poles first, then zeros).</summary>
    // Atrybut: projektant tego nie pokazuje (znaczniki).
    [Browsable(false)]
    public IReadOnlyList<PlotMarker> Markers => _markers;

    /// <summary>The axis of real parts.</summary>
    // Atrybut: projektant tego nie pokazuje (oś rzeczywista).
    [Browsable(false)]
    public PlotAxis RealAxis => _re;

    /// <summary>The axis of imaginary parts.</summary>
    // Atrybut: projektant tego nie pokazuje (oś urojona).
    [Browsable(false)]
    public PlotAxis ImaginaryAxis => _im;

    /// <summary>The marker under the mouse, or null.</summary>
    // Atrybut: projektant tego nie pokazuje (znacznik pod myszą).
    [Browsable(false)]
    public PlotMarker? Hover => _hover;

    /// <summary>The conversion between values and pixels: real part to the horizontal, imaginary part to the vertical axis.</summary>
    // Atrybut: projektant tego nie pokazuje (ramka).
    [Browsable(false)]
    public PlotFrame Frame => new(PlotFrame.AreaFor(ClientSize, LogicalToDeviceUnits(56), LogicalToDeviceUnits(12), LogicalToDeviceUnits(16), LogicalToDeviceUnits(44)), _re, _im);

    /// <summary>"biegun = −1 + 1,7321j (×2)" for the marker under the mouse, or empty.</summary>
    // Atrybut: projektant tego nie pokazuje (odczyt).
    [Browsable(false)]
    public string Readout => _hover is { } marker
        ? $"{(marker.IsPole ? Ui.PoleZeroPole : Ui.PoleZeroZero)} = {Describe(marker.Value)}{(marker.Multiplicity > 1 ? $" (×{marker.Multiplicity})" : string.Empty)}"
        : "";

    /// <summary>The marker nearest to the pixel (within 11 pixels), or null.</summary>
    // Znacznik pod pikselem.
    public PlotMarker? MarkerAt(PointF pixel)
    {
        // Ramka.
        PlotFrame frame = Frame;
        // Zasięg.
        float reach = LogicalToDeviceUnits(11);
        // Najbliższy w zasięgu.
        return _markers
            .Select(marker => (Marker: marker, Distance: Distance(pixel, new PointF(frame.PixelX(marker.Value.Real), frame.PixelY(marker.Value.Imaginary)))))
            .Where(item => item.Distance <= reach)
            .OrderBy(item => item.Distance)
            .Select(item => item.Marker)
            .FirstOrDefault();
    }

    /// <summary>The number as the map writes it: −1 + 1,7321j; a real root is just the number.</summary>
    // Liczba zespolona jako tekst.
    public static string Describe(Complex value)
    {
        // Część rzeczywista.
        string real = PlotTicks.Label(Math.Round(value.Real, 4), 0.0001);
        // Bez części urojonej…
        if (Math.Abs(value.Imaginary) < 1e-9)
        {
            // …tylko rzeczywista.
            return real;
        }

        // Część urojona.
        string imaginary = PlotTicks.Label(Math.Abs(Math.Round(value.Imaginary, 4)), 0.0001) + "j";
        // Tekst.
        return $"{real} {(value.Imaginary < 0 ? "−" : "+")} {imaginary}";
    }

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Paleta nie może być null.
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        // Tło.
        BackColor = palette.Surface;
        // Tekst.
        ForeColor = palette.Text;
        // Odświeżamy.
        Invalidate();
    }

    /// <inheritdoc/>
    // Preferowany rozmiar (proporcja 16:9).
    public override Size GetPreferredSize(Size proposedSize)
    {
        // Szerokość.
        int width = proposedSize.Width is > 0 and < int.MaxValue ? proposedSize.Width : Math.Max(1, Width);
        // Wysokość w granicach.
        return new Size(width, Math.Clamp((int)(width * 360d / 640d), LogicalToDeviceUnits(180), LogicalToDeviceUnits(360)));
    }

    // Ruch myszy.
    protected override void OnMouseMove(MouseEventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseMove(e);
        // Znacznik pod myszą.
        SetHover(MarkerAt(e.Location));
    }

    // Wyjście myszy.
    protected override void OnMouseLeave(EventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseLeave(e);
        // Bez znacznika.
        SetHover(null);
    }

    /// <summary>Sets the marker under the mouse (tests call it directly).</summary>
    // Ustawia znacznik pod myszą.
    internal void SetHover(PlotMarker? marker)
    {
        // Zmiana…
        if (!Equals(_hover, marker))
        {
            // …zapamiętujemy…
            _hover = marker;
            // …odświeżamy.
            Invalidate();
        }
    }

    // Rysowanie mapy.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Argument nie może być null.
        ArgumentNullException.ThrowIfNull(e);
        // Grafika.
        Graphics g = e.Graphics;
        // Tło.
        g.Clear(_palette.Surface);
        // Wygładzanie.
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        // Ramka.
        PlotFrame frame = Frame;
        // Obszar.
        RectangleF area = frame.Area;
        // Czcionka.
        using var font = new Font(Theme.UiFontFamily, 8.5F);
        // Siatka.
        using var grid = new Pen(Color.FromArgb(80, _palette.Border));
        // Krawędź.
        using var frameLine = new Pen(_palette.Border);
        // Tekst przygaszony.
        using var muted = new SolidBrush(_palette.TextMuted);
        // Tekst.
        using var strong = new SolidBrush(_palette.Text);
        // Do środka.
        var centre = new StringFormat { Alignment = StringAlignment.Center };
        // Do prawej.
        var far = new StringFormat { Alignment = StringAlignment.Far };
        // Dla każdej podziałki Re…
        foreach (double tick in _re.Values)
        {
            // …x…
            float x = frame.PixelX(tick);
            // …linia…
            g.DrawLine(grid, x, area.Top, x, area.Bottom);
            // …napis.
            g.DrawString(PlotTicks.Label(tick, _re.Step), font, muted, x, area.Bottom + 3, centre);
        }

        // Dla każdej podziałki Im…
        foreach (double tick in _im.Values)
        {
            // …y…
            float y = frame.PixelY(tick);
            // …linia…
            g.DrawLine(grid, area.Left, y, area.Right, y);
            // …napis.
            g.DrawString(PlotTicks.Label(tick, _im.Step) + "j", font, muted, area.Left - 4, y - (font.Height / 2F), far);
        }

        // Ramka.
        g.DrawRectangle(frameLine, area.X, area.Y, area.Width, area.Height);
        // Zero w zakresie…
        if (_re.Min <= 0 && _re.Max >= 0)
        {
            // …pióro…
            using var axis = new Pen(_palette.Text, 1.5F);
            // …oś urojona.
            g.DrawLine(axis, frame.PixelX(0), area.Top, frame.PixelX(0), area.Bottom);
        }

        // Podpis Re.
        g.DrawString(Ui.PoleZeroRealAxis, font, strong, area.Left + (area.Width / 2), Height - font.Height - 2, centre);
        // Stan grafiki.
        System.Drawing.Drawing2D.GraphicsState state = g.Save();
        // Przesunięcie.
        g.TranslateTransform(2, area.Top + (area.Height / 2));
        // Obrót.
        g.RotateTransform(-90);
        // Podpis Im.
        g.DrawString(Ui.PoleZeroImaginaryAxis, font, strong, 0, 0, centre);
        // Przywracamy.
        g.Restore(state);

        // Dla każdego znacznika…
        foreach (PlotMarker marker in _markers)
        {
            // …x…
            float x = frame.PixelX(marker.Value.Real);
            // …y…
            float y = frame.PixelY(marker.Value.Imaginary);
            // …kolor…
            Color color = marker.IsPole ? _palette.ErrorText : _palette.Accent;
            // …pióro…
            using var pen = new Pen(color, marker == _hover ? 3F : 2F);
            // …biegun…
            if (marker.IsPole)
            {
                // …krzyżyk…
                g.DrawLine(pen, x - 6, y - 6, x + 6, y + 6);
                // …(druga kreska)…
                g.DrawLine(pen, x - 6, y + 6, x + 6, y - 6);
            }
            // …zero…
            else
            {
                // …kółko.
                g.DrawEllipse(pen, x - 6, y - 6, 12, 12);
            }
        }

        // Legenda.
        string legend = $"× {Ui.PoleZeroPoles}   ○ {Ui.PoleZeroZeros}";
        // Rysujemy.
        g.DrawString(legend, font, muted, area.Right - 4, area.Top + 2, far);
        // Znacznik pod myszą…
        if (_hover is not null)
        {
            // …odczyt.
            g.DrawString(Readout, font, strong, area.Left + 4, area.Top + 2);
        }
    }

    // Przelicza osie i znaczniki.
    private void Recompute()
    {
        // Bieguny i zera.
        (Complex Value, bool IsPole, int Multiplicity)[] raw = _roots is null
            ? []
            :
            [
                .. _roots.Poles.Select(r => (r.Value, true, r.Multiplicity)),
                .. _roots.Zeros.Select(r => (r.Value, false, r.Multiplicity)),
            ];
        // Części rzeczywiste.
        double[] res = [.. raw.Select(m => m.Value.Real), 0];
        // Margines.
        double span = 0.1 * Math.Max(1, res.Max() - res.Min());
        // Zasięg urojony.
        double reach = Math.Max(1, raw.Select(m => Math.Abs(m.Value.Imaginary)).DefaultIfEmpty(0).Max());
        // Oś Re.
        _re = PlotTicks.Nice(res.Min() - span, res.Max() + span);
        // Oś Im.
        _im = PlotTicks.Nice(-reach * 1.15, reach * 1.15);
        // Znaczniki.
        _markers = [.. raw.Select(m => new PlotMarker(m.Value, m.IsPole, m.Multiplicity))];
        // Bez znacznika pod myszą.
        _hover = null;
        // Odświeżamy.
        Invalidate();
    }

    // Odległość punktów.
    private static float Distance(PointF a, PointF b) => MathF.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));
}
