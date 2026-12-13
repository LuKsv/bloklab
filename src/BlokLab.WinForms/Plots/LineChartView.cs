using System.ComponentModel;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Plots;

/// <summary>
/// A line plot drawn in <see cref="OnPaint"/> (the twin of the website's <c>LineChart.razor</c>): grid with "nice" ticks,
/// axis names, labelled reference lines and the lines of the series; the mouse shows the point nearest to it.
/// The values live in <see cref="PlotFrame"/>, which is tested without a window.
/// </summary>
public sealed class LineChartView : Control, IThemed
{
    private static readonly Color[] SeriesColors =
    [
        Color.FromArgb(0x1F, 0x6F, 0xEB), Color.FromArgb(0xD9, 0x73, 0x06), Color.FromArgb(0x2E, 0x9E, 0x5B),
        Color.FromArgb(0xC2, 0x41, 0x8F), Color.FromArgb(0x7A, 0x5A, 0xD6), Color.FromArgb(0x0E, 0x9F, 0xB0),
    ];

    private ThemePalette _palette = Theme.Light;
    private IReadOnlyList<PlotSeries> _series = [];
    private IReadOnlyList<PlotAnnotation> _annotations = [];
    private string _xLabel = "t";
    private string _yLabel = "y";
    private (PlotAxis X, PlotAxis Y)? _axes;
    private double? _cursor;
    private bool _showLegend;
    private bool _logarithmicX;

    /// <summary>An empty plot.</summary>
    public LineChartView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        AccessibleRole = AccessibleRole.Graphic;
        AccessibleName = Ui.ChartLabel;
    }

    /// <summary>The lines to draw (each needs at least two finite points).</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<PlotSeries> Series
    {
        get => _series;
        set
        {
            _series = value ?? [];
            Recompute();
        }
    }

    /// <summary>Reference lines with labels (steady value, times); they are inside the axis ranges.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<PlotAnnotation> Annotations
    {
        get => _annotations;
        set
        {
            _annotations = value ?? [];
            Recompute();
        }
    }

    /// <summary>Whether the horizontal axis is logarithmic (a Bode plot): ticks at the powers of ten, points with x ≤ 0 are not drawn.</summary>
    [DefaultValue(false)]
    public bool LogarithmicX
    {
        get => _logarithmicX;
        set
        {
            _logarithmicX = value;
            Recompute();
        }
    }

    /// <summary>Raised when the cursor moves to another point (or leaves the plot); not raised by <see cref="SetCursor"/>.</summary>
    public event EventHandler? CursorMoved;

    /// <summary>Puts the cursor at the point nearest to <paramref name="x"/> (null removes it), e.g. to follow another plot; raises no event.</summary>
    public void SetCursor(double? x)
    {
        double? previous = _cursor;
        _cursor = x is double value && _axes is not null ? NearestX(value) : null;
        if (previous != _cursor)
        {
            Invalidate();
        }
    }

    /// <summary>Whether a legend (a colour sample and the name of every series) is drawn in the lower right corner of the plot.</summary>
    [DefaultValue(false)]
    public bool ShowLegend
    {
        get => _showLegend;
        set
        {
            _showLegend = value;
            Invalidate();
        }
    }

    /// <summary>The legend entries (name and line colour of every series), also when the legend is not shown.</summary>
    [Browsable(false)]
    public IReadOnlyList<(string Name, Color Color)> LegendItems => [.. _series.Select((series, index) => (series.Name, SeriesColors[index % SeriesColors.Length]))];

    /// <summary>Name of the horizontal axis, e.g. "t [s]".</summary>
    [DefaultValue("t")]
    public string XLabel
    {
        get => _xLabel;
        set
        {
            _xLabel = value ?? "";
            Invalidate();
        }
    }

    /// <summary>Name of the vertical axis, e.g. "y".</summary>
    [DefaultValue("y")]
    public string YLabel
    {
        get => _yLabel;
        set
        {
            _yLabel = value ?? "";
            Invalidate();
        }
    }

    /// <summary>The axes chosen for the data, or null when there is nothing to draw.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public (PlotAxis X, PlotAxis Y)? Axes => _axes;

    /// <summary>The conversion between values and pixels for the current size, or null when there is nothing to draw.</summary>
    [Browsable(false)]
    public PlotFrame? Frame => _axes is { } axes
        ? new PlotFrame(PlotFrame.AreaFor(ClientSize, LogicalToDeviceUnits(56), LogicalToDeviceUnits(12), LogicalToDeviceUnits(16), LogicalToDeviceUnits(44)), axes.X, axes.Y)
        : null;

    /// <summary>The value of x under the mouse (the nearest point of the data), or null.</summary>
    [Browsable(false)]
    public double? CursorX => _cursor;

    /// <summary>The text of the point under the mouse: "name: t = …; y = …" for every series, or empty.</summary>
    [Browsable(false)]
    public string Readout
    {
        get
        {
            if (_cursor is not double cursor || _axes is not { } axes)
            {
                return "";
            }

            var parts = new List<string>();
            foreach (PlotSeries series in _series)
            {
                if (Nearest(series, cursor) is { } at)
                {
                    parts.Add($"{series.Name}: {_xLabel} = {PlotTicks.Label(at.X, axes.X.Step / 10)}; {_yLabel} = {PlotTicks.Label(at.Y, axes.Y.Step / 10)}");
                }
            }

            return string.Join("   ", parts);
        }
    }

    /// <summary>Moves the cursor to the point of the data nearest to the pixel column <paramref name="pixelX"/> (null when it is outside the plot).</summary>
    public void MoveCursor(float? pixelX)
    {
        double? previous = _cursor;
        if (Frame is { } frame && pixelX is float x && frame.Contains(new PointF(x, frame.Area.Top + 1)))
        {
            _cursor = NearestX(frame.ValueX(x));
        }
        else
        {
            _cursor = null;
        }

        if (previous != _cursor)
        {
            Invalidate();
            CursorMoved?.Invoke(this, EventArgs.Empty);
        }
    }

    // The x of the data nearest to the value (on a logarithmic axis by the ratio), or null without data.
    private double? NearestX(double value)
    {
        double[] xs = [.. _series.SelectMany(series => series.Points.Select(p => p.X)).Where(x => !_logarithmicX || x > 0)];
        if (xs.Length == 0 || (_logarithmicX && value <= 0))
        {
            return null;
        }

        return _logarithmicX ? xs.MinBy(candidate => Math.Abs(Math.Log(candidate / value))) : xs.MinBy(candidate => Math.Abs(candidate - value));
    }

    private (double X, double Y)? Nearest(PlotSeries series, double x) => _logarithmicX ? PlotAxes.NearestPointLog(series, x) : PlotAxes.NearestPoint(series, x);

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        BackColor = palette.Surface;
        ForeColor = palette.Text;
        Invalidate();
    }

    /// <inheritdoc/>
    public override Size GetPreferredSize(Size proposedSize)
    {
        int width = proposedSize.Width is > 0 and < int.MaxValue ? proposedSize.Width : Math.Max(1, Width);
        return new Size(width, Math.Clamp((int)(width * 360d / 640d), LogicalToDeviceUnits(180), LogicalToDeviceUnits(360)));
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        MoveCursor(e.X);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        MoveCursor(null);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        Graphics g = e.Graphics;
        g.Clear(_palette.Surface);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        if (Frame is not { } frame)
        {
            return;
        }

        using var font = new Font(Theme.UiFontFamily, 8.5F);
        using var grid = new Pen(Color.FromArgb(80, _palette.Border));
        using var frameLine = new Pen(_palette.Border);
        using var text = new SolidBrush(_palette.TextMuted);
        using var strong = new SolidBrush(_palette.Text);
        var near = new StringFormat { Alignment = StringAlignment.Near };
        var centre = new StringFormat { Alignment = StringAlignment.Center };
        var far = new StringFormat { Alignment = StringAlignment.Far };
        RectangleF area = frame.Area;
        if (frame.X.Logarithmic)
        {
            // Between two decades the lines of 2…9 × the lower one, lighter, as on logarithmic paper.
            using var minor = new Pen(Color.FromArgb(32, _palette.Border));
            foreach (double decade in frame.X.Values.Take(frame.X.Values.Count - 1))
            {
                for (int multiple = 2; multiple <= 9; multiple++)
                {
                    float x = frame.PixelX(decade * multiple);
                    g.DrawLine(minor, x, area.Top, x, area.Bottom);
                }
            }
        }

        foreach (double tick in frame.X.Values)
        {
            float x = frame.PixelX(tick);
            g.DrawLine(grid, x, area.Top, x, area.Bottom);
            g.DrawString(PlotTicks.Label(tick, frame.X.Step), font, text, x, area.Bottom + 3, centre);
        }

        foreach (double tick in frame.Y.Values)
        {
            float y = frame.PixelY(tick);
            g.DrawLine(grid, area.Left, y, area.Right, y);
            g.DrawString(PlotTicks.Label(tick, frame.Y.Step), font, text, area.Left - 4, y - (font.Height / 2F), far);
        }

        g.DrawRectangle(frameLine, area.X, area.Y, area.Width, area.Height);
        g.DrawString(_xLabel, font, strong, area.Left + (area.Width / 2), Height - font.Height - 2, centre);
        System.Drawing.Drawing2D.GraphicsState state = g.Save();
        g.TranslateTransform(2, area.Top + (area.Height / 2));
        g.RotateTransform(-90);
        g.DrawString(_yLabel, font, strong, 0, 0, centre);
        g.Restore(state);

        using var noteLine = new Pen(_palette.TextMuted) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
        foreach (PlotAnnotation note in _annotations)
        {
            if (note.Vertical)
            {
                if (_logarithmicX && note.Value <= 0)
                {
                    continue;
                }

                float x = frame.PixelX(note.Value);
                g.DrawLine(noteLine, x, area.Top, x, area.Bottom);
                g.DrawString(note.Label, font, strong, x + 4, area.Top + 2, near);
            }
            else
            {
                float y = frame.PixelY(note.Value);
                g.DrawLine(noteLine, area.Left, y, area.Right, y);
                g.DrawString(note.Label, font, strong, area.Right - 4, y - font.Height - 1, far);
            }
        }

        g.SetClip(area);
        for (int s = 0; s < _series.Count; s++)
        {
            PointF[] line = [.. _series[s].Points.Where(p => !_logarithmicX || p.X > 0).Select(p => new PointF(frame.PixelX(p.X), frame.PixelY(p.Y)))];
            using var pen = new Pen(SeriesColors[s % SeriesColors.Length], 2F);
            if (line.Length >= 2)
            {
                g.DrawLines(pen, line);
            }
        }

        g.ResetClip();
        if (_showLegend)
        {
            DrawLegend(g, font, strong, area);
        }

        if (_cursor is double cursor)
        {
            float x = frame.PixelX(cursor);
            using var cursorPen = new Pen(_palette.Accent);
            g.DrawLine(cursorPen, x, area.Top, x, area.Bottom);
            for (int s = 0; s < _series.Count; s++)
            {
                if (Nearest(_series[s], cursor) is { } at)
                {
                    using var dot = new SolidBrush(SeriesColors[s % SeriesColors.Length]);
                    g.FillEllipse(dot, frame.PixelX(at.X) - 3.5F, frame.PixelY(at.Y) - 3.5F, 7, 7);
                }
            }

            g.DrawString(Readout, font, strong, area.Left + 4, area.Top + 2, near);
        }
    }

    // A box in the lower right corner of the plot: a short line in the colour of the series and its name, one per row.
    private void DrawLegend(Graphics g, Font font, Brush textBrush, RectangleF area)
    {
        IReadOnlyList<(string Name, Color Color)> items = LegendItems;
        if (items.Count == 0)
        {
            return;
        }

        float sample = LogicalToDeviceUnits(22);
        float pad = LogicalToDeviceUnits(6);
        float widest = items.Max(item => g.MeasureString(item.Name, font).Width);
        float width = pad + sample + pad + widest + pad;
        float height = pad + (items.Count * font.Height) + pad;
        var box = new RectangleF(area.Right - width - pad, area.Bottom - height - pad, width, height);
        using var fill = new SolidBrush(Color.FromArgb(220, _palette.Surface));
        using var edge = new Pen(_palette.Border);
        g.FillRectangle(fill, box);
        g.DrawRectangle(edge, box.X, box.Y, box.Width, box.Height);
        for (int i = 0; i < items.Count; i++)
        {
            float y = box.Top + pad + (i * font.Height) + (font.Height / 2F);
            using var pen = new Pen(items[i].Color, 2F);
            g.DrawLine(pen, box.Left + pad, y, box.Left + pad + sample, y);
            g.DrawString(items[i].Name, font, textBrush, box.Left + pad + sample + pad, y - (font.Height / 2F));
        }
    }

    private void Recompute()
    {
        _axes = PlotAxes.For(_series, _annotations, _logarithmicX);
        if (_cursor is double cursor && (_axes is null || cursor < _axes.Value.X.Min || cursor > _axes.Value.X.Max))
        {
            _cursor = null;
        }

        Invalidate();
    }
}
