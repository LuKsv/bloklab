using System.ComponentModel;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Controls;

/// <summary>
/// The main button of the new look (D21): rounded, in the accent colour, with a shadow that grows on hover, a darker
/// pressed state, a muted disabled state and a focus ring. It paints itself; every size follows the screen DPI.
/// </summary>
public class AccentButton : Button, IThemed
{
    private const int HeightAt96 = 36;
    private ThemePalette _palette = Theme.Light;
    private bool _hover;
    private bool _pressed;

    /// <summary>A button in the accent colour.</summary>
    public AccentButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        Cursor = Cursors.Hand;
        Size = new Size(120, HeightAt96);
        Font = new Font(Theme.UiFontFamily, 9.5F, FontStyle.Bold);
    }

    /// <summary>The state the button is drawn in now.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public AccentState State => !Enabled ? AccentState.Disabled : _pressed ? AccentState.Pressed : _hover ? AccentState.Hover : AccentState.Normal;

    /// <summary>The scaled value of <paramref name="pixels"/> (given at 96 DPI) at <paramref name="dpi"/>.</summary>
    public static int Scale(int pixels, int dpi) => (int)Math.Round(pixels * dpi / 96.0);

    /// <summary>The height of the button at <paramref name="dpi"/>.</summary>
    public static int HeightAt(int dpi) => Scale(HeightAt96, dpi);

    /// <summary>Fill colour of the button in <paramref name="state"/>.</summary>
    public static Color FillOf(ThemePalette palette, AccentState state)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return state switch
        {
            AccentState.Hover => Blend(palette.Accent, Color.Black, 0.08),
            AccentState.Pressed => Blend(palette.Accent, Color.Black, 0.18),
            AccentState.Disabled => palette.Border,
            _ => palette.Accent,
        };
    }

    /// <summary>Text colour of the button in <paramref name="state"/>.</summary>
    public static Color TextOf(ThemePalette palette, AccentState state)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return state == AccentState.Disabled ? palette.TextMuted : palette.AccentText;
    }

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette;
        Invalidate();
    }

    /// <inheritdoc/>
    public override Size GetPreferredSize(Size proposedSize)
    {
        Size text = TextRenderer.MeasureText(Text, Font);
        return new Size(text.Width + (2 * Scale(Theme.Space(5), DeviceDpi)), HeightAt(DeviceDpi));
    }

    // A transparent button shows what is behind it (the gradient of the start screen): the parent paints its background under us.
    private void PaintBehind(Graphics g)
    {
        if (Parent is null)
        {
            return;
        }

        System.Drawing.Drawing2D.GraphicsState state = g.Save();
        g.TranslateTransform(-Left, -Top);
        using var parentEvent = new PaintEventArgs(g, Parent.ClientRectangle);
        InvokePaintBackground(Parent, parentEvent);
        g.Restore(state);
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
        _pressed = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        base.OnMouseDown(mevent);
        if (mevent.Button == MouseButtons.Left)
        {
            _pressed = true;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        base.OnMouseUp(mevent);
        _pressed = false;
        Invalidate();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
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

    protected override void OnPaint(PaintEventArgs pevent)
    {
        Graphics g = pevent.Graphics;
        if (BackColor.A == 255)
        {
            g.Clear(Parent?.BackColor ?? _palette.Bg);
        }
        else
        {
            PaintBehind(g);
        }

        AccentState state = State;
        ThemeLook look = ThemeLook.For(_palette);
        float radius = Scale(ThemeLook.RadiusLarge, DeviceDpi);
        int room = ShadowRoom;
        Rectangle shape = Rectangle.Inflate(ClientRectangle, -room, -room);
        if (state == AccentState.Hover)
        {
            (int offset, int blur) = ThemeLook.Elevation(1);
            ShadowPainter.Paint(g, shape, radius, look.Shadow, Scale(offset, DeviceDpi), Math.Min(room, Scale(blur, DeviceDpi)));
        }

        RoundedRectangle.Paint(g, shape, radius, FillOf(_palette, state), Color.Transparent, 0);
        if (Focused && ShowFocusCues)
        {
            Rectangle ring = Rectangle.Inflate(shape, Scale(2, DeviceDpi), Scale(2, DeviceDpi));
            RoundedRectangle.Paint(g, ring, radius + Scale(2, DeviceDpi), Color.Transparent, _palette.Focus, Scale(2, DeviceDpi));
        }

        TextRenderer.DrawText(g, Text, Font, shape, TextOf(_palette, state), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }

    private int ShadowRoom => Scale(4, DeviceDpi);

    private static Color Blend(Color from, Color to, double amount) => Color.FromArgb(
        (int)Math.Round(from.R + ((to.R - from.R) * amount)),
        (int)Math.Round(from.G + ((to.G - from.G) * amount)),
        (int)Math.Round(from.B + ((to.B - from.B) * amount)));
}
