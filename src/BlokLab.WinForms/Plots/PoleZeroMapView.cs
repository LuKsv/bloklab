using System.ComponentModel;
using System.Numerics;
using BlokLab.Engine.Numeric;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Plots;

/// <summary>The poles (×) and zeros (○) on the s plane (the twin of the website's <c>PoleZeroMap.razor</c>); the mouse shows the value of a marker.</summary>
public sealed class PoleZeroMapView : Control, IThemed
{
    private ThemePalette _palette = Theme.Light;
    private PolesAndZeros? _roots;
    private PlotAxis _re = PlotTicks.Nice(-1, 1);
    private PlotAxis _im = PlotTicks.Nice(-1, 1);
    private IReadOnlyList<PlotMarker> _markers = [];
    private PlotMarker? _hover;

    /// <summary>An empty map.</summary>
    public PoleZeroMapView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        AccessibleRole = AccessibleRole.Graphic;
        AccessibleName = Ui.PoleZeroMapLabel;
    }

    /// <summary>The poles and zeros to draw.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public PolesAndZeros? Roots
    {
        get => _roots;
        set
        {
            _roots = value;
            Recompute();
        }
    }

    /// <summary>The markers (poles first, then zeros).</summary>
    [Browsable(false)]
    public IReadOnlyList<PlotMarker> Markers => _markers;

    /// <summary>The axis of real parts.</summary>
    [Browsable(false)]
    public PlotAxis RealAxis => _re;

    /// <summary>The axis of imaginary parts.</summary>
    [Browsable(false)]
    public PlotAxis ImaginaryAxis => _im;

    /// <summary>The marker under the mouse, or null.</summary>
    [Browsable(false)]
    public PlotMarker? Hover => _hover;

    /// <summary>The conversion between values and pixels: real part to the horizontal, imaginary part to the vertical axis.</summary>
    [Browsable(false)]
    public PlotFrame Frame => new(PlotFrame.AreaFor(ClientSize, LogicalToDeviceUnits(56), LogicalToDeviceUnits(12), LogicalToDeviceUnits(16), LogicalToDeviceUnits(44)), _re, _im);

    /// <summary>"biegun = −1 + 1,7321j (×2)" for the marker under the mouse, or empty.</summary>
    [Browsable(false)]
    public string Readout => _hover is { } marker
        ? $"{(marker.IsPole ? Ui.PoleZeroPole : Ui.PoleZeroZero)} = {Describe(marker.Value)}{(marker.Multiplicity > 1 ? $" (×{marker.Multiplicity})" : string.Empty)}"
        : "";

    /// <summary>The marker nearest to the pixel (within 11 pixels), or null.</summary>
    public PlotMarker? MarkerAt(PointF pixel)
    {
        PlotFrame frame = Frame;
        float reach = LogicalToDeviceUnits(11);
        return _markers
            .Select(marker => (Marker: marker, Distance: Distance(pixel, new PointF(frame.PixelX(marker.Value.Real), frame.PixelY(marker.Value.Imaginary)))))
            .Where(item => item.Distance <= reach)
            .OrderBy(item => item.Distance)
            .Select(item => item.Marker)
            .FirstOrDefault();
    }

    /// <summary>The number as the map writes it: −1 + 1,7321j; a real root is just the number.</summary>
    public static string Describe(Complex value)
    {
        string real = PlotTicks.Label(Math.Round(value.Real, 4), 0.0001);
        if (Math.Abs(value.Imaginary) < 1e-9)
        {
            return real;
        }

        string imaginary = PlotTicks.Label(Math.Abs(Math.Round(value.Imaginary, 4)), 0.0001) + "j";
        return $"{real} {(value.Imaginary < 0 ? "−" : "+")} {imaginary}";
    }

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
        SetHover(MarkerAt(e.Location));
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        SetHover(null);
    }

    /// <summary>Sets the marker under the mouse (tests call it directly).</summary>
    internal void SetHover(PlotMarker? marker)
    {
        if (!Equals(_hover, marker))
        {
            _hover = marker;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        Graphics g = e.Graphics;
        g.Clear(_palette.Surface);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        PlotFrame frame = Frame;
        RectangleF area = frame.Area;
        using var font = new Font(Theme.UiFontFamily, 8.5F);
        using var grid = new Pen(Color.FromArgb(80, _palette.Border));
        using var frameLine = new Pen(_palette.Border);
        using var muted = new SolidBrush(_palette.TextMuted);
        using var strong = new SolidBrush(_palette.Text);
        var centre = new StringFormat { Alignment = StringAlignment.Center };
        var far = new StringFormat { Alignment = StringAlignment.Far };
        foreach (double tick in _re.Values)
        {
            float x = frame.PixelX(tick);
            g.DrawLine(grid, x, area.Top, x, area.Bottom);
            g.DrawString(PlotTicks.Label(tick, _re.Step), font, muted, x, area.Bottom + 3, centre);
        }

        foreach (double tick in _im.Values)
        {
            float y = frame.PixelY(tick);
            g.DrawLine(grid, area.Left, y, area.Right, y);
            g.DrawString(PlotTicks.Label(tick, _im.Step) + "j", font, muted, area.Left - 4, y - (font.Height / 2F), far);
        }

        g.DrawRectangle(frameLine, area.X, area.Y, area.Width, area.Height);
        if (_re.Min <= 0 && _re.Max >= 0)
        {
            using var axis = new Pen(_palette.Text, 1.5F);
            g.DrawLine(axis, frame.PixelX(0), area.Top, frame.PixelX(0), area.Bottom);
        }

        g.DrawString(Ui.PoleZeroRealAxis, font, strong, area.Left + (area.Width / 2), Height - font.Height - 2, centre);
        System.Drawing.Drawing2D.GraphicsState state = g.Save();
        g.TranslateTransform(2, area.Top + (area.Height / 2));
        g.RotateTransform(-90);
        g.DrawString(Ui.PoleZeroImaginaryAxis, font, strong, 0, 0, centre);
        g.Restore(state);

        foreach (PlotMarker marker in _markers)
        {
            float x = frame.PixelX(marker.Value.Real);
            float y = frame.PixelY(marker.Value.Imaginary);
            Color color = marker.IsPole ? _palette.ErrorText : _palette.Accent;
            using var pen = new Pen(color, marker == _hover ? 3F : 2F);
            if (marker.IsPole)
            {
                g.DrawLine(pen, x - 6, y - 6, x + 6, y + 6);
                g.DrawLine(pen, x - 6, y + 6, x + 6, y - 6);
            }
            else
            {
                g.DrawEllipse(pen, x - 6, y - 6, 12, 12);
            }
        }

        string legend = $"× {Ui.PoleZeroPoles}   ○ {Ui.PoleZeroZeros}";
        g.DrawString(legend, font, muted, area.Right - 4, area.Top + 2, far);
        if (_hover is not null)
        {
            g.DrawString(Readout, font, strong, area.Left + 4, area.Top + 2);
        }
    }

    private void Recompute()
    {
        (Complex Value, bool IsPole, int Multiplicity)[] raw = _roots is null
            ? []
            :
            [
                .. _roots.Poles.Select(r => (r.Value, true, r.Multiplicity)),
                .. _roots.Zeros.Select(r => (r.Value, false, r.Multiplicity)),
            ];
        double[] res = [.. raw.Select(m => m.Value.Real), 0];
        double span = 0.1 * Math.Max(1, res.Max() - res.Min());
        double reach = Math.Max(1, raw.Select(m => Math.Abs(m.Value.Imaginary)).DefaultIfEmpty(0).Max());
        _re = PlotTicks.Nice(res.Min() - span, res.Max() + span);
        _im = PlotTicks.Nice(-reach * 1.15, reach * 1.15);
        _markers = [.. raw.Select(m => new PlotMarker(m.Value, m.IsPole, m.Multiplicity))];
        _hover = null;
        Invalidate();
    }

    private static float Distance(PointF a, PointF b) => MathF.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));
}
