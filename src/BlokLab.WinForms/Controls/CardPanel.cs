using System.ComponentModel;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Controls;

/// <summary>
/// A card of the new look (D21): a rounded surface with a border and a soft shadow. With <see cref="Interactive"/> it
/// reacts to the mouse (hover colour, higher shadow) and to the keyboard focus (a ring). Its children live inside the shape:
/// <see cref="DisplayRectangle"/> leaves room for the shadow and the padding.
/// </summary>
public class CardPanel : Panel, IThemed
{
    private ThemePalette _palette = Theme.Light;
    private bool _hover;
    private int _elevation = 1;
    private bool _interactive;

    /// <summary>A card at elevation 1.</summary>
    public CardPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.ContainerControl | ControlStyles.SupportsTransparentBackColor, true);
        Padding = new Padding(Theme.Space(4));
    }

    /// <summary>The height of the shadow, 1 (at rest) to 3 (a window over the screen).</summary>
    [DefaultValue(1)]
    public int Elevation
    {
        get => _elevation;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 3);
            _elevation = value;
            Invalidate();
        }
    }

    /// <summary>Whether the card reacts to the mouse and can take the focus (a section card, a clickable tile).</summary>
    [DefaultValue(false)]
    public bool Interactive
    {
        get => _interactive;
        set
        {
            _interactive = value;
            SetStyle(ControlStyles.Selectable, value);
            TabStop = value;
            Cursor = value ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    /// <summary>Whether the mouse is over the card now.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsHot => _interactive && _hover;

    /// <summary>The elevation the card is drawn with now: one level higher under the mouse (at most 3).</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int DrawnElevation => IsHot ? Math.Min(3, _elevation + 1) : _elevation;

    /// <inheritdoc/>
    public override Rectangle DisplayRectangle
    {
        get
        {
            int room = RoomAt(DeviceDpi, _elevation);
            Rectangle inside = Rectangle.Inflate(ClientRectangle, -room, -room);
            return new Rectangle(inside.X + Padding.Left, inside.Y + Padding.Top, Math.Max(0, inside.Width - Padding.Horizontal), Math.Max(0, inside.Height - Padding.Vertical));
        }
    }

    /// <summary>Space kept around the shape for the shadow at <paramref name="dpi"/> and <paramref name="elevation"/> (the card stays put when it rises).</summary>
    public static int RoomAt(int dpi, int elevation)
    {
        (int offset, int blur) = ThemeLook.Elevation(Math.Min(3, elevation + 1));
        return AccentButton.Scale(offset + blur, dpi);
    }

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette;
        Invalidate();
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
        if (BackColor.A == 255)
        {
            g.Clear(Parent?.BackColor ?? _palette.Bg);
        }

        ThemeLook look = ThemeLook.For(_palette);
        float radius = AccentButton.Scale(ThemeLook.RadiusLarge, DeviceDpi);
        int room = RoomAt(DeviceDpi, _elevation);
        Rectangle shape = Rectangle.Inflate(ClientRectangle, -room, -room);
        (int offset, int blur) = ThemeLook.Elevation(DrawnElevation);
        if (!_palette.HighContrast)
        {
            ShadowPainter.Paint(g, shape, radius, look.Shadow, AccentButton.Scale(offset, DeviceDpi), Math.Min(room, AccentButton.Scale(blur, DeviceDpi)));
        }

        Color fill = IsHot && !_palette.HighContrast ? look.CardHover : _palette.Surface;
        bool ring = _interactive && Focused && ShowFocusCues;
        RoundedRectangle.Paint(g, shape, radius, fill, ring ? _palette.Focus : _palette.Border, AccentButton.Scale(ring || _palette.HighContrast ? 2 : 1, DeviceDpi));
    }
}
