using System.ComponentModel;
using BlokLab.Algebra.Display;

namespace BlokLab.WinForms.Formulas;

/// <summary>
/// Shows one formula, like the website's <c>MathView</c>: a block formula (on its own line, centred, larger) or an
/// inline one. Sizes follow the website (body text 12 pt; block formulas ×1.35, inline ×1.1) and the monitor DPI.
/// The right-click menu copies the formula as text or LaTeX, like the website's copy buttons.
/// </summary>
public sealed class MathView : Control
{
    /// <summary>Formula size in points for a block formula (the website: 1.35 × 16 px).</summary>
    public const float BlockPoints = 16.2F;

    /// <summary>Formula size in points for an inline formula (the website: 1.1 × 16 px).</summary>
    public const float InlinePoints = 13.2F;

    private readonly MathNodeRenderer _renderer = new();
    private MathNode? _node;
    private bool _block = true;
    private MathBox? _box;

    private readonly Func<string, bool> _copy;

    /// <summary>An empty view that copies to the Windows clipboard.</summary>
    public MathView()
        : this(BlokLab.WinForms.Controls.WindowsClipboard.SetText)
    {
    }

    /// <summary>An empty view that copies with <paramref name="copy"/> (true when the text was copied; tests use a fake).</summary>
    public MathView(Func<string, bool> copy)
    {
        _copy = copy ?? throw new ArgumentNullException(nameof(copy));
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        CopyTextItem = new ToolStripMenuItem(Ui.CopyAsText, image: null, (_, _) => CopyAsText());
        CopyLatexItem = new ToolStripMenuItem(Ui.CopyAsLatex, image: null, (_, _) => CopyAsLatex());
        ContextMenuStrip = new ContextMenuStrip();
        ContextMenuStrip.Items.AddRange([CopyTextItem, CopyLatexItem]);
        ContextMenuStrip.Opening += (_, e) => e.Cancel = _node is null;
    }

    /// <summary>„Kopiuj jako tekst” in the right-click menu.</summary>
    public ToolStripMenuItem CopyTextItem { get; }

    /// <summary>„Kopiuj jako LaTeX” in the right-click menu.</summary>
    public ToolStripMenuItem CopyLatexItem { get; }

    /// <summary>Copies the formula as plain text (the same text as the website's button); false when nothing was copied.</summary>
    public bool CopyAsText() => _node is not null && _copy(TextFormatter.Format(_node));

    /// <summary>Copies the formula as LaTeX; false when nothing was copied.</summary>
    public bool CopyAsLatex() => _node is not null && _copy(LatexFormatter.Format(_node));

    /// <summary>The formula; <see langword="null"/> shows nothing.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public MathNode? Node
    {
        get => _node;
        set
        {
            _node = value;
            Relayout();
        }
    }

    /// <summary>Whether this is a block formula (default) or an inline one.</summary>
    [DefaultValue(true)]
    public bool Block
    {
        get => _block;
        set
        {
            _block = value;
            Relayout();
        }
    }

    /// <summary>Whether a formula wider than the view is drawn smaller so that it fits (down to the smallest readable size).</summary>
    [DefaultValue(false)]
    public bool FitWidth { get; set; }

    /// <summary>
    /// The laid-out formula for <paramref name="width"/> pixels: with <see cref="FitWidth"/> a wider formula is shrunk,
    /// to at most 60 % of its size (smaller would be hard to read); null without a formula.
    /// </summary>
    internal MathBox? BoxFor(int width)
    {
        if (Box is not { } box || _node is null)
        {
            return null;
        }

        return FitWidth && box.Width > width && width > 0
            ? _renderer.MeasureToFit(_node, new SizeF(width, float.MaxValue), FormulaPixels, FormulaPixels * 0.6F)
            : box;
    }

    /// <summary>The font size of the formula in pixels at the current DPI.</summary>
    public float FormulaPixels => (_block ? BlockPoints : InlinePoints) * DeviceDpi / 72F;

    /// <summary>The laid-out formula, or <see langword="null"/> when there is none.</summary>
    public MathBox? Box => _box ??= _node is null ? null : _renderer.Measure(_node, FormulaPixels, _block);

    public override Size GetPreferredSize(Size proposedSize)
    {
        if (Box is not { } box)
        {
            return Padding.Size;
        }

        return new Size((int)MathF.Ceiling(box.Width) + Padding.Horizontal, (int)MathF.Ceiling(box.Height) + Padding.Vertical);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Box is not { } box)
        {
            return;
        }

        Rectangle area = new(Padding.Left, Padding.Top, ClientSize.Width - Padding.Horizontal, ClientSize.Height - Padding.Vertical);
        box = BoxFor(area.Width) ?? box;

        // Too wide even so: the beginning (such as „Y/U =”) stays visible, the end is cut.
        float x = _block && box.Width <= area.Width ? area.Left + ((area.Width - box.Width) / 2) : area.Left;
        float baseline = area.Top + ((area.Height - box.Height) / 2) + box.Ascent;
        _renderer.Draw(e.Graphics, box, new PointF(MathF.Round(x), MathF.Round(baseline)), ForeColor);
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        Relayout();
    }

    private void Relayout()
    {
        _box = null;
        AccessibleName = _node is null ? null : UnicodeFormatter.Format(_node);
        Parent?.PerformLayout(this, nameof(Node));
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ContextMenuStrip?.Dispose();
            _renderer.Dispose();
        }

        base.Dispose(disposing);
    }
}
