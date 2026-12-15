using System.ComponentModel;
using BlokLab.WinForms.Animation;
using BlokLab.WinForms.Icons;
using BlokLab.WinForms.Start;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Controls;

/// <summary>
/// The card of a section on the start screen (UX-016): the icon, the title, the description, a „wkrótce” badge for a section
/// that is only announced and the number of its shortcut. The card rises when the mouse is over it, shows a ring when it has the
/// focus, and is chosen by a click, Enter or Space. A section that is not available is dimmed but stays readable and chooses nothing.
/// </summary>
public class SectionCard : Control, IThemed
{
    private readonly Animator _animator;
    private readonly AnimationClock _clock;
    private AnimationHandle? _move;
    private ThemePalette _palette = Theme.Light;
    private ISection? _section;
    private int _number;
    private bool _hover;
    private double _lift;
    private bool? _highContrast;
    // Made once: creating three fonts on every repaint was a large part of the time a card took to draw (UX-046).
    private readonly Font _smallFont = new(Theme.UiFontFamily, 8.5F, FontStyle.Bold);
    private readonly Font _titleFont = new(Theme.UiFontFamily, 11F, FontStyle.Bold);
    private readonly Font _bodyFont = new(Theme.UiFontFamily, 9.5F);

    /// <summary>A card that animates while the program's animation policy allows it.</summary>
    public SectionCard()
        : this(() => AnimationPolicy.Enabled)
    {
    }

    /// <summary>A card that animates only while <paramref name="animationsEnabled"/> returns true.</summary>
    public SectionCard(Func<bool> animationsEnabled)
    {
        ArgumentNullException.ThrowIfNull(animationsEnabled);
        _animator = new Animator(animationsEnabled);
        _clock = new AnimationClock(_animator);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.StandardClick | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        TabStop = true;
        Size = new Size(260, 230);
        AccessibleRole = AccessibleRole.PushButton;
    }

    /// <summary>Raised when the user chooses an available card.</summary>
    public event EventHandler? SectionChosen;

    /// <summary>The section the card shows.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ISection? Section
    {
        get => _section;
        set
        {
            _section = value;
            AccessibleName = value?.Title;
            UpdateAccessibleDescription();
            Cursor = value is { IsAvailable: true } ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    /// <summary>The number of the keyboard shortcut shown in the corner (0: none).</summary>
    [DefaultValue(0)]
    public int Number
    {
        get => _number;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            _number = value;
            UpdateAccessibleDescription();
            Invalidate();
        }
    }

    /// <summary>Draw with the Windows high-contrast colours (a plain frame and system colours); follows the system setting unless set.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool HighContrast { get => _highContrast ?? SystemInformation.HighContrast; set { _highContrast = value; Invalidate(); } }

    /// <summary>Whether the section can be opened.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsAvailable => _section is { IsAvailable: true };

    /// <summary>Whether the „wkrótce” badge is shown.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool BadgeVisible => _section is { IsAvailable: false };

    /// <summary>Whether the mouse is over the card now.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsHot => _hover;

    /// <summary>How high the card is lifted now, 0 (at rest) to 1 (under the mouse); it moves smoothly.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double Lift => _lift;

    /// <summary>Chooses the section as a click does; false (and no event) when the card has no available section.</summary>
    public bool TryChoose()
    {
        if (!IsAvailable)
        {
            return false;
        }

        SectionChosen?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette;
        Invalidate();
    }

    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Enter or Keys.Space or Keys.Left or Keys.Right or Keys.Up or Keys.Down || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Enter or Keys.Space)
        {
            e.Handled = true;
            TryChoose();
        }
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        Focus();
        TryChoose();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hover = true;
        MoveTo(IsAvailable ? 1 : 0);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = false;
        MoveTo(0);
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

    // The colours of Windows high-contrast mode: window colours, a text-coloured frame, grey for what is not available.
    private static ThemePalette HighContrastPalette() => Theme.HighContrastPalette();

    private void UpdateAccessibleDescription()
    {
        if (_section is null)
        {
            AccessibleDescription = null;
            return;
        }

        string text = _section.IsAvailable ? _section.Description : $"{_section.Description} ({Ui.SectionSoon})";
        AccessibleDescription = _number > 0 ? string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.SectionShortcutFormat, text, _number) : text;
    }

    private void MoveTo(double target)
    {
        _move?.Cancel();
        double from = _lift;
        _move = _animator.Start(140, Easing.EaseOut, t =>
        {
            _lift = from + ((target - from) * t);
            Invalidate();
        });
        if (_animator.IsBusy)
        {
            _clock.Run();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        if (BackColor.A == 255)
        {
            g.Clear(Parent?.BackColor ?? _palette.Bg);
        }

        bool contrast = HighContrast || _palette.HighContrast;
        ThemePalette p = contrast ? HighContrastPalette() : _palette;
        ThemeLook look = ThemeLook.For(p);
        bool available = IsAvailable;
        int dpi = DeviceDpi;
        int room = CardPanel.RoomAt(dpi, 2);
        int rise = (int)Math.Round(AccentButton.Scale(3, dpi) * _lift);
        Rectangle shape = Rectangle.Inflate(ClientRectangle, -room, -room);
        shape.Offset(0, -rise);
        float radius = AccentButton.Scale(ThemeLook.RadiusLarge, dpi);
        (int offset, int blur) = ThemeLook.Elevation(_lift > 0.5 ? 2 : 1);
        if (!contrast)
        {
            ShadowPainter.Paint(g, shape, radius, look.Shadow, AccentButton.Scale(offset, dpi) + rise, Math.Min(room, AccentButton.Scale(blur, dpi)));
        }

        bool ring = Focused && ShowFocusCues;
        Color fill = _hover && available ? look.CardHover : p.Surface;
        RoundedRectangle.Paint(g, shape, radius, fill, ring ? p.Focus : p.Border, AccentButton.Scale(ring || contrast ? 2 : 1, dpi));

        int pad = AccentButton.Scale(16, dpi);
        Color ink = available ? p.Accent : p.TextMuted;
        int icon = AccentButton.Scale(40, dpi);
        if (_section is not null)
        {
            SectionIcons.Draw(g, new RectangleF(shape.X + pad, shape.Y + pad, icon, icon), _section.Kind, ink);
        }

        Rectangle top = new(shape.X + pad + icon + pad, shape.Y + pad, shape.Width - icon - (3 * pad), icon);
        if (_number > 0)
        {
            Font small = _smallFont;
            TextRenderer.DrawText(g, _number.ToString(System.Globalization.CultureInfo.InvariantCulture), small, new Rectangle(shape.Right - pad - icon, shape.Y + pad, icon, icon / 2), p.TextMuted, TextFormatFlags.Right | TextFormatFlags.Top);
        }

        Font titleFont = _titleFont;
        Font bodyFont = _bodyFont;
        if (_section is null)
        {
            return;
        }

        TextRenderer.DrawText(g, _section.Title, titleFont, new Rectangle(shape.X + pad, shape.Y + pad + icon + (pad / 2), shape.Width - (2 * pad), AccentButton.Scale(24, dpi)), available ? p.Text : p.TextMuted, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        int bodyTop = shape.Y + pad + icon + (pad / 2) + AccentButton.Scale(26, dpi);
        TextRenderer.DrawText(g, _section.Description, bodyFont, new Rectangle(shape.X + pad, bodyTop, shape.Width - (2 * pad), shape.Bottom - bodyTop - pad - (BadgeVisible ? AccentButton.Scale(24, dpi) : 0)), p.TextMuted, TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        if (BadgeVisible)
        {
            Font badgeFont = _smallFont;
            Size text = TextRenderer.MeasureText(g, Ui.SectionSoon, badgeFont, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
            int width = text.Width + AccentButton.Scale(16, dpi);
            int height = text.Height + AccentButton.Scale(6, dpi);
            Rectangle pill = new(shape.X + pad, shape.Bottom - pad - height, width, height);
            RoundedRectangle.Paint(g, pill, height / 2F, p.Bg, p.Border, 1);
            TextRenderer.DrawText(g, Ui.SectionSoon, badgeFont, pill, p.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _clock.Dispose();
            _smallFont.Dispose();
            _titleFont.Dispose();
            _bodyFont.Dispose();
        }

        base.Dispose(disposing);
    }
}
