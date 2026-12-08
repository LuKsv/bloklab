using System.Collections.Immutable;
using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Formulas;

/// <summary>
/// Shows <see cref="RichText"/> like the website's <c>RichTextView</c>: prose in the interface font, formulas inline or on
/// their own line, references in the link colour with a dotted underline. Moving the mouse over a reference raises
/// <see cref="ReferenceHover"/>, so the canvas can highlight the elements it names.
/// </summary>
public sealed class RichTextView : Control, IThemed
{
    /// <summary>Prose size in points (the website: 16 px body text).</summary>
    public const float ProsePoints = 12F;

    private readonly GdiMathFont _prose = new(Theme.UiFontFamily);
    private readonly GdiMathFont _strong = new(Theme.UiFontFamily, FontStyle.Bold);
    private readonly GdiMathFont _math = new();
    private readonly MathNodeRenderer _renderer = new();
    private readonly RichTextLayout _layout;
    private RichText? _content;
    private LaidOutRichText? _box;
    private int _boxWidth;
    private int _hovered = -1;

    /// <summary>An empty view.</summary>
    public RichTextView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        _layout = new RichTextLayout(_prose, _strong, _math);
        AccessibleRole = AccessibleRole.StaticText;
    }

    /// <summary>The text shown; <see langword="null"/> shows nothing.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RichText? Content
    {
        get => _content;
        set
        {
            _content = value;
            _hovered = -1;
            Relayout();
        }
    }

    /// <summary>The colour of references (the theme's link colour).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color LinkColor { get; set; } = Theme.Light.Link;

    /// <summary>Raised when the mouse enters a reference (its element ids) or leaves it (empty ids).</summary>
    public event EventHandler<ReferenceHoverEventArgs>? ReferenceHover;

    /// <summary>The index of the reference under the mouse in <see cref="LayoutFor"/>'s references, or -1.</summary>
    internal int HoveredReference => _hovered;

    /// <summary>The text laid out for <paramref name="width"/> pixels at the current DPI.</summary>
    public LaidOutRichText LayoutFor(int width)
    {
        if (_content is null || width <= 0)
        {
            return LaidOutRichText.Empty;
        }

        if (_box is null || _boxWidth != width)
        {
            float scale = DeviceDpi / 72F;
            _box = _layout.Layout(_content, width, ProsePoints * scale, MathView.InlinePoints * scale, MathView.BlockPoints * scale);
            _boxWidth = width;
        }

        return _box;
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        int width = proposedSize.Width is > 0 and < int.MaxValue ? proposedSize.Width - Padding.Horizontal : Math.Max(1, ClientSize.Width - Padding.Horizontal);
        LaidOutRichText box = LayoutFor(Math.Max(1, width));
        return new Size((int)MathF.Ceiling(box.Width) + Padding.Horizontal, (int)MathF.Ceiling(box.Height) + Padding.Vertical);
    }

    /// <summary>Updates the hovered reference for the mouse at <paramref name="location"/> (client coordinates).</summary>
    internal void HoverAt(Point location)
    {
        LaidOutRichText box = LayoutFor(ContentWidth);
        PointF point = new(location.X - Padding.Left, location.Y - Padding.Top);
        int index = -1;
        for (int i = 0; i < box.References.Length && index < 0; i++)
        {
            if (box.References[i].Contains(point))
            {
                index = i;
            }
        }

        if (index == _hovered)
        {
            return;
        }

        _hovered = index;
        Cursor = index >= 0 ? Cursors.Help : Cursors.Default;
        Invalidate();
        ReferenceHover?.Invoke(this, new ReferenceHoverEventArgs(index >= 0 ? box.References[index].ElementIds : ImmutableArray<string>.Empty));
    }

    private int ContentWidth => Math.Max(1, ClientSize.Width - Padding.Horizontal);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        HoverAt(e.Location);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        HoverAt(new Point(-1, -1));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        LaidOutRichText box = LayoutFor(ContentWidth);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using var text = new SolidBrush(ForeColor);
        using var link = new SolidBrush(LinkColor);
        foreach (RichTextItem item in box.Items)
        {
            switch (item)
            {
                case RichTextItem.Words w:
                    float x = Padding.Left + w.X;
                    float baseline = Padding.Top + w.Baseline;
                    GdiMathFont font = w.Style == RichTextStyle.Strong ? _strong : _prose;
                    font.Draw(g, w.Text, w.Size, x, baseline, w.Style == RichTextStyle.Reference ? link : text);
                    if (w.Style == RichTextStyle.Reference)
                    {
                        // Dotted underline as on the website; solid while the mouse is over the reference.
                        using var pen = new Pen(LinkColor, Math.Max(1F, w.Size / 16F)) { DashStyle = w.Reference == _hovered ? DashStyle.Solid : DashStyle.Dot };
                        float underline = MathF.Round(baseline + (w.Size * 0.12F)) + 0.5F;
                        float width = box.References[w.Reference].Areas.FirstOrDefault(a => Math.Abs(a.X - w.X) < 0.01F).Width;
                        g.DrawLine(pen, x, underline, x + (width > 0 ? width : w.Width), underline);
                    }

                    break;
                case RichTextItem.Formula f:
                    _renderer.Draw(g, f.Box, new PointF(MathF.Round(Padding.Left + f.X), MathF.Round(Padding.Top + f.Baseline)), ForeColor);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        LinkColor = palette.Link;
        Invalidate();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        Relayout();
    }

    private void Relayout()
    {
        _box = null;
        AccessibleName = _content?.ToPlainText();
        Parent?.PerformLayout(this, nameof(Content));
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _renderer.Dispose();
            _prose.Dispose();
            _strong.Dispose();
            _math.Dispose();
        }

        base.Dispose(disposing);
    }
}
