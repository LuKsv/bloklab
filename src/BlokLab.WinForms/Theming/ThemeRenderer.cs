using System.Drawing.Drawing2D;

namespace BlokLab.WinForms.Theming;

/// <summary>Draws menus and tool bars in the theme colours: text, arrows and check marks included (none stay black in the dark theme).</summary>
public sealed class ThemeRenderer : ToolStripProfessionalRenderer
{
    private readonly ThemePalette _palette;

    /// <summary>A renderer for <paramref name="palette"/>.</summary>
    public ThemeRenderer(ThemePalette palette)
        : base(new ThemeColorTable(palette))
    {
        _palette = palette;
        RoundedEdges = false;
    }

    /// <summary>The palette this renderer draws with.</summary>
    public ThemePalette Palette => _palette;

    /// <summary>Put in <see cref="ToolStripItem.Tag"/> of the main action (“Rozwiąż”): drawn in the accent colour, like on the website.</summary>
    public static object PrimaryItem { get; } = new();

    protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
    {
        if (e.Item.Tag != PrimaryItem)
        {
            base.OnRenderButtonBackground(e);
            return;
        }

        Rectangle bounds = new(1, 1, e.Item.Width - 3, e.Item.Height - 3);
        Color fill = e.Item.Enabled ? _palette.Accent : _palette.Bg;
        Color border = e.Item.Enabled ? (e.Item.Selected || e.Item.Pressed ? _palette.Focus : _palette.Accent) : _palette.Border;
        RoundedRectangle.Paint(e.Graphics, bounds, Theme.Radius, fill, border, e.Item.Selected ? 2 : 1);
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = !e.Item.Enabled ? _palette.TextMuted : e.Item.Tag == PrimaryItem ? _palette.AccentText : _palette.Text;
        base.OnRenderItemText(e);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = e.Item?.Enabled == false ? _palette.TextMuted : _palette.Text;
        base.OnRenderArrow(e);
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        // A tick drawn as lines, so that it has the text colour (the system bitmap is always black).
        Rectangle box = e.ImageRectangle;
        if (box.Width <= 0 || box.Height <= 0)
        {
            return;
        }

        Graphics g = e.Graphics;
        SmoothingMode previous = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float unit = box.Height / 16F;
        using var pen = new Pen(_palette.Text, Math.Max(1.5F, 1.75F * unit)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        g.DrawLines(pen,
        [
            new PointF(box.Left + (3.5F * unit), box.Top + (8.5F * unit)),
            new PointF(box.Left + (6.5F * unit), box.Top + (11.5F * unit)),
            new PointF(box.Left + (12.5F * unit), box.Top + (4.5F * unit)),
        ]);
        g.SmoothingMode = previous;
    }
}
