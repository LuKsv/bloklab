// Biblioteka z atrybutami dla projektanta; potem przestrzeń nazw motywów.
using System.ComponentModel;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw wykresów.
namespace BlokLab.WinForms.Plots;

/// <summary>
/// A line plot drawn in <see cref="OnPaint"/> (the twin of the website's <c>LineChart.razor</c>): grid with "nice" ticks,
/// axis names, labelled reference lines and the lines of the series; the mouse shows the point nearest to it.
/// The values live in <see cref="PlotFrame"/>, which is tested without a window.
/// </summary>
// Wykres liniowy z kursorem i legendą; dziedziczy po Control, realizuje IThemed, rysowany w OnPaint.
public sealed class LineChartView : Control, IThemed
{
    // Kolory kolejnych serii.
    private static readonly Color[] SeriesColors =
    [
        Color.FromArgb(0x1F, 0x6F, 0xEB), Color.FromArgb(0xD9, 0x73, 0x06), Color.FromArgb(0x2E, 0x9E, 0x5B),
        Color.FromArgb(0xC2, 0x41, 0x8F), Color.FromArgb(0x7A, 0x5A, 0xD6), Color.FromArgb(0x0E, 0x9F, 0xB0),
    ];

    // Paleta.
    private ThemePalette _palette = Theme.Light;
    // Serie.
    private IReadOnlyList<PlotSeries> _series = [];
    // Opisy.
    private IReadOnlyList<PlotAnnotation> _annotations = [];
    // Podpis osi x.
    private string _xLabel = "t";
    // Podpis osi y.
    private string _yLabel = "y";
    // Osie (albo brak).
    private (PlotAxis X, PlotAxis Y)? _axes;
    // Kursor (albo brak).
    private double? _cursor;
    // Czy legenda.
    private bool _showLegend;
    // Czy oś x logarytmiczna.
    private bool _logarithmicX;

    /// <summary>An empty plot.</summary>
    // Konstruktor.
    public LineChartView()
    {
        // Bez migotania, rysowanie własne.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        // Rola: grafika.
        AccessibleRole = AccessibleRole.Graphic;
        // Nazwa dla czytników ekranu.
        AccessibleName = Ui.ChartLabel;
    }

    /// <summary>The lines to draw (each needs at least two finite points).</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (serie).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<PlotSeries> Series
    {
        // Odczyt.
        get => _series;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _series = value ?? [];
            // …przeliczamy osie.
            Recompute();
        }
    }

    /// <summary>Reference lines with labels (steady value, times); they are inside the axis ranges.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (opisy).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<PlotAnnotation> Annotations
    {
        // Odczyt.
        get => _annotations;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _annotations = value ?? [];
            // …przeliczamy osie.
            Recompute();
        }
    }

    /// <summary>Whether the horizontal axis is logarithmic (a Bode plot): ticks at the powers of ten, points with x ≤ 0 are not drawn.</summary>
    // Atrybut projektanta: domyślnie fałsz (oś logarytmiczna).
    [DefaultValue(false)]
    public bool LogarithmicX
    {
        // Odczyt.
        get => _logarithmicX;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _logarithmicX = value;
            // …przeliczamy osie.
            Recompute();
        }
    }

    /// <summary>Raised when the cursor moves to another point (or leaves the plot); not raised by <see cref="SetCursor"/>.</summary>
    // Zdarzenie: ruch kursora.
    public event EventHandler? CursorMoved;

    /// <summary>Puts the cursor at the point nearest to <paramref name="x"/> (null removes it), e.g. to follow another plot; raises no event.</summary>
    // Ustawia kursor (z drugiego wykresu).
    public void SetCursor(double? x)
    {
        // Poprzedni.
        double? previous = _cursor;
        // Najbliższe x danych.
        _cursor = x is double value && _axes is not null ? NearestX(value) : null;
        // Zmiana…
        if (previous != _cursor)
        {
            // …odświeżamy.
            Invalidate();
        }
    }

    /// <summary>Whether a legend (a colour sample and the name of every series) is drawn in the lower right corner of the plot.</summary>
    // Atrybut projektanta: domyślnie fałsz (legenda).
    [DefaultValue(false)]
    public bool ShowLegend
    {
        // Odczyt.
        get => _showLegend;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _showLegend = value;
            // …odświeżamy.
            Invalidate();
        }
    }

    /// <summary>The legend entries (name and line colour of every series), also when the legend is not shown.</summary>
    // Atrybut: projektant tego nie pokazuje (pozycje legendy).
    [Browsable(false)]
    public IReadOnlyList<(string Name, Color Color)> LegendItems => [.. _series.Select((series, index) => (series.Name, SeriesColors[index % SeriesColors.Length]))];

    /// <summary>Name of the horizontal axis, e.g. "t [s]".</summary>
    // Atrybut projektanta: domyślnie „t” (podpis x).
    [DefaultValue("t")]
    public string XLabel
    {
        // Odczyt.
        get => _xLabel;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _xLabel = value ?? "";
            // …odświeżamy.
            Invalidate();
        }
    }

    /// <summary>Name of the vertical axis, e.g. "y".</summary>
    // Atrybut projektanta: domyślnie „y” (podpis y).
    [DefaultValue("y")]
    public string YLabel
    {
        // Odczyt.
        get => _yLabel;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _yLabel = value ?? "";
            // …odświeżamy.
            Invalidate();
        }
    }

    /// <summary>The axes chosen for the data, or null when there is nothing to draw.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (osie).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public (PlotAxis X, PlotAxis Y)? Axes => _axes;

    /// <summary>The conversion between values and pixels for the current size, or null when there is nothing to draw.</summary>
    // Atrybut: projektant tego nie pokazuje (ramka).
    [Browsable(false)]
    public PlotFrame? Frame => _axes is { } axes
        ? new PlotFrame(PlotFrame.AreaFor(ClientSize, LogicalToDeviceUnits(56), LogicalToDeviceUnits(12), LogicalToDeviceUnits(16), LogicalToDeviceUnits(44)), axes.X, axes.Y)
        : null;

    /// <summary>The value of x under the mouse (the nearest point of the data), or null.</summary>
    // Atrybut: projektant tego nie pokazuje (kursor).
    [Browsable(false)]
    public double? CursorX => _cursor;

    /// <summary>The text of the point under the mouse: "name: t = …; y = …" for every series, or empty.</summary>
    // Atrybut: projektant tego nie pokazuje (odczyt kursora).
    [Browsable(false)]
    public string Readout
    {
        // Odczyt…
        get
        {
            // …brak kursora albo osi…
            if (_cursor is not double cursor || _axes is not { } axes)
            {
                // …pusty.
                return "";
            }

            // Części.
            var parts = new List<string>();
            // Dla każdej serii…
            foreach (PlotSeries series in _series)
            {
                // …najbliższy punkt…
                if (Nearest(series, cursor) is { } at)
                {
                    // …tekst.
                    parts.Add($"{series.Name}: {_xLabel} = {PlotTicks.Label(at.X, axes.X.Step / 10)}; {_yLabel} = {PlotTicks.Label(at.Y, axes.Y.Step / 10)}");
                }
            }

            // Odczyt.
            return string.Join("   ", parts);
        }
    }

    /// <summary>Moves the cursor to the point of the data nearest to the pixel column <paramref name="pixelX"/> (null when it is outside the plot).</summary>
    // Przesuwa kursor do piksela.
    public void MoveCursor(float? pixelX)
    {
        // Poprzedni.
        double? previous = _cursor;
        // Piksel w obszarze…
        if (Frame is { } frame && pixelX is float x && frame.Contains(new PointF(x, frame.Area.Top + 1)))
        {
            // …najbliższe x.
            _cursor = NearestX(frame.ValueX(x));
        }
        // Inaczej…
        else
        {
            // …bez kursora.
            _cursor = null;
        }

        // Zmiana…
        if (previous != _cursor)
        {
            // …odświeżamy…
            Invalidate();
            // …zdarzenie.
            CursorMoved?.Invoke(this, EventArgs.Empty);
        }
    }

    // The x of the data nearest to the value (on a logarithmic axis by the ratio), or null without data.
    private double? NearestX(double value)
    {
        // Wszystkie x danych.
        double[] xs = [.. _series.SelectMany(series => series.Points.Select(p => p.X)).Where(x => !_logarithmicX || x > 0)];
        // Brak…
        if (xs.Length == 0 || (_logarithmicX && value <= 0))
        {
            // …null.
            return null;
        }

        // Najbliższe.
        return _logarithmicX ? xs.MinBy(candidate => Math.Abs(Math.Log(candidate / value))) : xs.MinBy(candidate => Math.Abs(candidate - value));
    }

    // Najbliższy punkt serii.
    private (double X, double Y)? Nearest(PlotSeries series, double x) => _logarithmicX ? PlotAxes.NearestPointLog(series, x) : PlotAxes.NearestPoint(series, x);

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
        // Kursor.
        MoveCursor(e.X);
    }

    // Wyjście myszy.
    protected override void OnMouseLeave(EventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseLeave(e);
        // Bez kursora.
        MoveCursor(null);
    }

    // Rysowanie wykresu.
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
        // Brak osi…
        if (Frame is not { } frame)
        {
            // …koniec.
            return;
        }

        // Czcionka.
        using var font = new Font(Theme.UiFontFamily, 8.5F);
        // Siatka.
        using var grid = new Pen(Color.FromArgb(80, _palette.Border));
        // Ramka.
        using var frameLine = new Pen(_palette.Border);
        // Tekst przygaszony.
        using var text = new SolidBrush(_palette.TextMuted);
        // Tekst.
        using var strong = new SolidBrush(_palette.Text);
        // Do lewej.
        var near = new StringFormat { Alignment = StringAlignment.Near };
        // Do środka.
        var centre = new StringFormat { Alignment = StringAlignment.Center };
        // Do prawej.
        var far = new StringFormat { Alignment = StringAlignment.Far };
        // Obszar.
        RectangleF area = frame.Area;
        // Oś logarytmiczna…
        if (frame.X.Logarithmic)
        {
            // Between two decades the lines of 2…9 × the lower one, lighter, as on logarithmic paper.
            using var minor = new Pen(Color.FromArgb(32, _palette.Border));
            // …dla każdej dekady…
            foreach (double decade in frame.X.Values.Take(frame.X.Values.Count - 1))
            {
                // …dla 2…9…
                for (int multiple = 2; multiple <= 9; multiple++)
                {
                    // …x…
                    float x = frame.PixelX(decade * multiple);
                    // …linia.
                    g.DrawLine(minor, x, area.Top, x, area.Bottom);
                }
            }
        }

        // Dla każdej podziałki x…
        foreach (double tick in frame.X.Values)
        {
            // …x…
            float x = frame.PixelX(tick);
            // …linia…
            g.DrawLine(grid, x, area.Top, x, area.Bottom);
            // …napis.
            g.DrawString(PlotTicks.Label(tick, frame.X.Step), font, text, x, area.Bottom + 3, centre);
        }

        // Dla każdej podziałki y…
        foreach (double tick in frame.Y.Values)
        {
            // …y…
            float y = frame.PixelY(tick);
            // …linia…
            g.DrawLine(grid, area.Left, y, area.Right, y);
            // …napis.
            g.DrawString(PlotTicks.Label(tick, frame.Y.Step), font, text, area.Left - 4, y - (font.Height / 2F), far);
        }

        // Ramka.
        g.DrawRectangle(frameLine, area.X, area.Y, area.Width, area.Height);
        // Podpis x.
        g.DrawString(_xLabel, font, strong, area.Left + (area.Width / 2), Height - font.Height - 2, centre);
        // Stan grafiki.
        System.Drawing.Drawing2D.GraphicsState state = g.Save();
        // Przesunięcie.
        g.TranslateTransform(2, area.Top + (area.Height / 2));
        // Obrót.
        g.RotateTransform(-90);
        // Podpis y.
        g.DrawString(_yLabel, font, strong, 0, 0, centre);
        // Przywracamy.
        g.Restore(state);

        // Pióro opisów.
        using var noteLine = new Pen(_palette.TextMuted) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
        // Dla każdego opisu…
        foreach (PlotAnnotation note in _annotations)
        {
            // …pionowy…
            if (note.Vertical)
            {
                // …ujemny na osi log…
                if (_logarithmicX && note.Value <= 0)
                {
                    // …pomijamy…
                    continue;
                }

                // …x…
                float x = frame.PixelX(note.Value);
                // …linia…
                g.DrawLine(noteLine, x, area.Top, x, area.Bottom);
                // …napis.
                g.DrawString(note.Label, font, strong, x + 4, area.Top + 2, near);
            }
            // Poziomy…
            else
            {
                // …y…
                float y = frame.PixelY(note.Value);
                // …linia…
                g.DrawLine(noteLine, area.Left, y, area.Right, y);
                // …napis.
                g.DrawString(note.Label, font, strong, area.Right - 4, y - font.Height - 1, far);
            }
        }

        // Rysujemy w obszarze.
        g.SetClip(area);
        // Dla każdej serii…
        for (int s = 0; s < _series.Count; s++)
        {
            // …punkty…
            PointF[] line = [.. _series[s].Points.Where(p => !_logarithmicX || p.X > 0).Select(p => new PointF(frame.PixelX(p.X), frame.PixelY(p.Y)))];
            // …pióro…
            using var pen = new Pen(SeriesColors[s % SeriesColors.Length], 2F);
            // …kropki (np. punkty symulacji)…
            if (_series[s].Dots)
            {
                // …pędzel…
                using var dot = new SolidBrush(SeriesColors[s % SeriesColors.Length]);
                // …każdy punkt jako kółko.
                foreach (PointF point in line)
                {
                    // Kółko o średnicy 6 px.
                    g.FillEllipse(dot, point.X - 3, point.Y - 3, 6, 6);
                }
            }
            // …co najmniej dwa…
            else if (line.Length >= 2)
            {
                // …linia.
                g.DrawLines(pen, line);
            }
        }

        // Bez ograniczenia.
        g.ResetClip();
        // Legenda…
        if (_showLegend)
        {
            // …rysujemy.
            DrawLegend(g, font, strong, area);
        }

        // Kursor…
        if (_cursor is double cursor)
        {
            // …x…
            float x = frame.PixelX(cursor);
            // …pióro…
            using var cursorPen = new Pen(_palette.Accent);
            // …linia…
            g.DrawLine(cursorPen, x, area.Top, x, area.Bottom);
            // …dla każdej serii…
            for (int s = 0; s < _series.Count; s++)
            {
                // …najbliższy punkt…
                if (Nearest(_series[s], cursor) is { } at)
                {
                    // …pędzel…
                    using var dot = new SolidBrush(SeriesColors[s % SeriesColors.Length]);
                    // …kropka…
                    g.FillEllipse(dot, frame.PixelX(at.X) - 3.5F, frame.PixelY(at.Y) - 3.5F, 7, 7);
                }
            }

            // …odczyt.
            g.DrawString(Readout, font, strong, area.Left + 4, area.Top + 2, near);
        }
    }

    // A box in the lower right corner of the plot: a short line in the colour of the series and its name, one per row.
    private void DrawLegend(Graphics g, Font font, Brush textBrush, RectangleF area)
    {
        // Pozycje.
        IReadOnlyList<(string Name, Color Color)> items = LegendItems;
        // Brak…
        if (items.Count == 0)
        {
            // …koniec.
            return;
        }

        // Długość próbki.
        float sample = LogicalToDeviceUnits(22);
        // Margines.
        float pad = LogicalToDeviceUnits(6);
        // Najszerszy napis.
        float widest = items.Max(item => g.MeasureString(item.Name, font).Width);
        // Szerokość.
        float width = pad + sample + pad + widest + pad;
        // Wysokość.
        float height = pad + (items.Count * font.Height) + pad;
        // Ramka.
        var box = new RectangleF(area.Right - width - pad, area.Bottom - height - pad, width, height);
        // Wypełnienie.
        using var fill = new SolidBrush(Color.FromArgb(220, _palette.Surface));
        // Krawędź.
        using var edge = new Pen(_palette.Border);
        // Tło.
        g.FillRectangle(fill, box);
        // Krawędź.
        g.DrawRectangle(edge, box.X, box.Y, box.Width, box.Height);
        // Dla każdej pozycji…
        for (int i = 0; i < items.Count; i++)
        {
            // …y…
            float y = box.Top + pad + (i * font.Height) + (font.Height / 2F);
            // …pióro…
            using var pen = new Pen(items[i].Color, 2F);
            // …linia…
            g.DrawLine(pen, box.Left + pad, y, box.Left + pad + sample, y);
            // …nazwa.
            g.DrawString(items[i].Name, font, textBrush, box.Left + pad + sample + pad, y - (font.Height / 2F));
        }
    }

    // Przelicza osie.
    private void Recompute()
    {
        // Osie.
        _axes = PlotAxes.For(_series, _annotations, _logarithmicX);
        // Kursor poza osią…
        if (_cursor is double cursor && (_axes is null || cursor < _axes.Value.X.Min || cursor > _axes.Value.X.Max))
        {
            // …usuwamy.
            _cursor = null;
        }

        // Odświeżamy.
        Invalidate();
    }
}
