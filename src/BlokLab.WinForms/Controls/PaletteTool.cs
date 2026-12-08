using System.ComponentModel;
using System.Drawing.Text;
using BlokLab.Editing;
using BlokLab.WinForms.Icons;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Controls;

/// <summary>
/// One tool of the palette, like on the website: the icon, the name and the shortcut letter in a key cap; flat, with
/// the accent outline when the tool is chosen and a visible focus outline.
/// </summary>
public sealed class PaletteTool : Control, IThemed
{
    private readonly SvgIcon _icon;
    private ThemePalette _palette = Theme.Light;
    private bool _checked;
    private bool _hover;
    private Point? _pressedAt;

    /// <summary>A palette button for <paramref name="tool"/>.</summary>
    public PaletteTool(EditorTool tool, string iconName, string label, string shortcut, string hint)
    {
        Tool = tool;
        _icon = SvgIcon.Load(iconName);
        Label = label;
        Shortcut = shortcut;
        Hint = hint;
        Text = label;
        AccessibleName = label;
        AccessibleDescription = hint;
        AccessibleRole = AccessibleRole.PushButton;
        TabStop = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        Cursor = Cursors.Hand;
    }

    /// <summary>The editor tool this button chooses.</summary>
    public EditorTool Tool { get; }

    /// <summary>The name shown under the icon.</summary>
    public string Label { get; }

    /// <summary>The shortcut letter.</summary>
    public string Shortcut { get; }

    /// <summary>The tooltip (what the tool does and its shortcut).</summary>
    public string Hint { get; }

    /// <summary>The name of the icon file.</summary>
    public string IconName => _icon.Name;

    /// <summary>Whether this tool is the chosen one.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked != value)
            {
                _checked = value;
                AccessibilityNotifyClients(AccessibleEvents.StateChange, -1);
                Invalidate();
            }
        }
    }

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        BackColor = palette.Surface;
        ForeColor = palette.Text;
        Invalidate();
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        Size text = TextRenderer.MeasureText(Label, Font);
        return new Size(Math.Max(LogicalToDeviceUnits(72), text.Width + LogicalToDeviceUnits(16)), LogicalToDeviceUnits(30) + text.Height + LogicalToDeviceUnits(10));
    }

    /// <summary>Raised when the user starts dragging the tool out of the palette (before the drag begins).</summary>
    public event EventHandler? DragStarting;

    /// <summary>The data a drag of this tool carries (the canvas accepts it, see <see cref="Canvas.DiagramCanvas.ToolDataFormat"/>).</summary>
    public DataObject DragData()
    {
        var data = new DataObject();
        data.SetData(Canvas.DiagramCanvas.ToolDataFormat, Tool.ToString());
        return data;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left)
        {
            _pressedAt = e.Location;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_pressedAt is Point start && e.Button == MouseButtons.Left)
        {
            Size drag = SystemInformation.DragSize;
            if (Math.Abs(e.X - start.X) > drag.Width / 2 || Math.Abs(e.Y - start.Y) > drag.Height / 2)
            {
                _pressedAt = null;
                DragStarting?.Invoke(this, EventArgs.Empty);
                DoDragDrop(DragData(), DragDropEffects.Copy);
            }
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _pressedAt = null;
    }

    /// <summary>Clicks the button from code (as a mouse click or Space/Enter would).</summary>
    public void PerformClick() => OnClick(EventArgs.Empty);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Space or Keys.Enter)
        {
            PerformClick();
            e.Handled = true;
        }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hover = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = false;
        Invalidate();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.Clear(_palette.Surface);
        Rectangle card = new(1, 1, Width - 3, Height - 3);
        Color fill = _checked || _hover ? _palette.Bg : _palette.Surface;
        Color border = Focused ? _palette.Focus : _checked ? _palette.Accent : _palette.Border;
        RoundedRectangle.Paint(g, card, LogicalToDeviceUnits(Theme.Radius), fill, border, Focused || _checked ? LogicalToDeviceUnits(2) : 1);

        int iconSize = LogicalToDeviceUnits(22);
        _icon.Draw(g, new RectangleF((Width - iconSize) / 2F, LogicalToDeviceUnits(6), iconSize, iconSize), _checked ? _palette.Accent : _palette.Text);

        Rectangle labelArea = new(0, LogicalToDeviceUnits(30), Width, Height - LogicalToDeviceUnits(34));
        TextRenderer.DrawText(g, Label, Font, labelArea, _palette.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.EndEllipsis);

        // The shortcut letter in a small key cap in the top-right corner.
        using var small = new Font(Font.FontFamily, Font.Size * 0.8F);
        Size key = TextRenderer.MeasureText(Shortcut, small);
        Rectangle cap = new(Width - key.Width - LogicalToDeviceUnits(6), LogicalToDeviceUnits(4), key.Width + LogicalToDeviceUnits(2), key.Height);
        RoundedRectangle.Paint(g, cap, LogicalToDeviceUnits(3), _palette.Bg, _palette.Border, 1);
        TextRenderer.DrawText(g, Shortcut, small, cap, _palette.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    protected override AccessibleObject CreateAccessibilityInstance() => new PaletteToolAccessibleObject(this);

    // The chosen tool reads as pressed to screen readers (aria-pressed on the website).
    private sealed class PaletteToolAccessibleObject(PaletteTool owner) : ControlAccessibleObject(owner)
    {
        public override AccessibleStates State => base.State | (owner.Checked ? AccessibleStates.Pressed : AccessibleStates.None);

        public override string DefaultAction => owner.Label;

        public override void DoDefaultAction() => owner.PerformClick();
    }
}
