using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Controls;

/// <summary>A pill-shaped button with a formula written in the math font (the website's <c>.chip</c>), e.g. an example to try.</summary>
public sealed class ChipButton : Button, IThemed
{
    private readonly GdiMathFont _mathFont = new();
    private ThemePalette _palette = Theme.Light;
    private bool _hover;

    /// <summary>A chip showing <paramref name="text"/>.</summary>
    public ChipButton(string text)
    {
        Text = text;
        AccessibleName = text;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
    }

    private float TextPixels => 10.5F * DeviceDpi / 72F;

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette;
        Invalidate();
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        float width = _mathFont.Width(Text, TextPixels);
        return new Size((int)MathF.Ceiling(width) + (2 * LogicalToDeviceUnits(Theme.Space(2) + 2)), (int)MathF.Ceiling(TextPixels * 1.6F));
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

    protected override void OnPaint(PaintEventArgs pevent)
    {
        Graphics g = pevent.Graphics;
        g.Clear(Parent?.BackColor ?? _palette.Bg);
        bool focusRing = Focused && ShowFocusCues;
        int ring = focusRing ? LogicalToDeviceUnits(2) : 0;
        Rectangle pill = Rectangle.Inflate(ClientRectangle, -ring, -ring);
        RoundedRectangle.Paint(g, pill, pill.Height / 2F, _palette.Surface, _hover || focusRing ? _palette.Accent : _palette.Border, LogicalToDeviceUnits(1));
        if (focusRing)
        {
            RoundedRectangle.Paint(g, ClientRectangle, Height / 2F, Color.Transparent, _palette.Focus, ring);
        }

        float size = TextPixels;
        float width = _mathFont.Width(Text, size);
        float baseline = (Height / 2F) + (0.3F * size);
        using var brush = new SolidBrush(_palette.Text);
        _mathFont.Draw(g, Text, size, (Width - width) / 2F, baseline, brush);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _mathFont.Dispose();
        }

        base.Dispose(disposing);
    }
}
