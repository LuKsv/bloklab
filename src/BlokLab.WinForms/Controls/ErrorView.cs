using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Controls;

/// <summary>
/// A message about a mistake, as on the website (<c>.expression-error</c>): a yellow panel with a red edge, the message,
/// and optionally the typed text with the wrong character marked (bold, wavy red line).
/// </summary>
public sealed class ErrorView : Control, IThemed
{
    private static readonly string MonospaceFamily = FontFamily.Families.Any(f => f.Name == "Cascadia Mono") ? "Cascadia Mono" : "Consolas";
    private const TextFormatFlags MessageFlags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.TextBoxControl;
    private const TextFormatFlags SourceFlags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
    private ThemePalette _palette = Theme.Light;
    private string _message = "";
    private string? _source;
    private int? _position;
    private Font? _mono;
    private Font? _monoBold;

    /// <summary>An empty error view.</summary>
    public ErrorView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        AccessibleRole = AccessibleRole.Alert;
    }

    /// <summary>The message (Polish: what is wrong and how to fix it).</summary>
    public string Message => _message;

    /// <summary>The typed text shown under the message, or null.</summary>
    public string? Source => _source;

    /// <summary>The marked character in <see cref="Source"/> (may equal its length: the place after the end), or null.</summary>
    public int? Position => _position;

    /// <summary>Shows <paramref name="message"/> and, when <paramref name="position"/> is given, <paramref name="source"/> with that place marked.</summary>
    public void Show(string message, string? source, int? position)
    {
        _message = message;
        _source = position is null ? null : source;
        _position = position;
        AccessibleName = message;
        AccessibleDescription = _source is null ? null : $"{Ui.ExpressionErrorAt}: {Before}[{At}]{After}";
        Invalidate();
    }

    // The source split around the marked place; after the end a space is marked (as on the website).
    internal string Before => _source is null || _position is not int p ? "" : _source[..Math.Min(p, _source.Length)];

    internal string At => _source is null || _position is not int p ? "" : p < _source.Length ? _source[p].ToString() : " ";

    internal string After => _source is null || _position is not int p ? "" : p + 1 < _source.Length ? _source[(p + 1)..] : "";

    private int Pad => LogicalToDeviceUnits(Theme.Space(3));

    private int PadX => LogicalToDeviceUnits(Theme.Space(4));

    private int Edge => LogicalToDeviceUnits(4);

    private Font Mono => _mono ??= new Font(MonospaceFamily, Font.SizeInPoints);

    private Font MonoBold => _monoBold ??= new Font(MonospaceFamily, Font.SizeInPoints, FontStyle.Bold);

    /// <summary>The height needed at <paramref name="width"/> pixels.</summary>
    public int MeasureHeight(int width)
    {
        int textWidth = Math.Max(1, width - Edge - (2 * PadX));
        int height = TextRenderer.MeasureText(_message, Font, new Size(textWidth, int.MaxValue), MessageFlags).Height;
        if (_source is not null)
        {
            height += LogicalToDeviceUnits(Theme.Space(1)) + TextRenderer.MeasureText("Ag", Mono, Size.Empty, SourceFlags).Height + LogicalToDeviceUnits(4);
        }

        return height + (2 * Pad);
    }

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette;
        Invalidate();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        _mono?.Dispose();
        _monoBold?.Dispose();
        _mono = null;
        _monoBold = null;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.Clear(Parent?.BackColor ?? _palette.Bg);
        // The panel, then its red left edge clipped to the same rounded outline.
        float radius = LogicalToDeviceUnits(Theme.Radius);
        RoundedRectangle.Paint(g, ClientRectangle, radius, _palette.ErrorBg, _palette.ErrorBg, 0);
        using (System.Drawing.Drawing2D.GraphicsPath outline = RoundedRectangle.Path(new RectangleF(0, 0, Width - 1, Height - 1), radius))
        using (var clip = new Region(outline))
        using (var edge = new SolidBrush(_palette.HlReplaced))
        {
            g.SetClip(clip, System.Drawing.Drawing2D.CombineMode.Replace);
            g.FillRectangle(edge, 0, 0, Edge, Height);
            g.ResetClip();
        }

        int x = Edge + PadX;
        int textWidth = Math.Max(1, Width - x - PadX);
        Size message = TextRenderer.MeasureText(_message, Font, new Size(textWidth, int.MaxValue), MessageFlags);
        TextRenderer.DrawText(g, _message, Font, new Rectangle(x, Pad, textWidth, message.Height), _palette.ErrorText, MessageFlags);
        if (_source is null)
        {
            return;
        }

        int y = Pad + message.Height + LogicalToDeviceUnits(Theme.Space(1));
        int before = TextRenderer.MeasureText(g, Before, Mono, Size.Empty, SourceFlags).Width;
        int at = TextRenderer.MeasureText(g, At, MonoBold, Size.Empty, SourceFlags).Width;
        int height = TextRenderer.MeasureText(g, "Ag", Mono, Size.Empty, SourceFlags).Height;
        TextRenderer.DrawText(g, Before, Mono, new Point(x, y), _palette.ErrorText, SourceFlags);
        TextRenderer.DrawText(g, At, MonoBold, new Point(x + before, y), _palette.ErrorText, SourceFlags);
        TextRenderer.DrawText(g, After, Mono, new Point(x + before + at, y), _palette.ErrorText, SourceFlags);
        RoundedRectangle.Wave(g, _palette.HlReplaced, x + before, x + before + Math.Max(at, height / 2), y + height + 1, LogicalToDeviceUnits(2), LogicalToDeviceUnits(1) * 1.5F);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _mono?.Dispose();
            _monoBold?.Dispose();
        }

        base.Dispose(disposing);
    }
}
