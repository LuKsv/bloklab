// Biblioteka jakości rysowania.
using System.Drawing.Drawing2D;

// Przestrzeń nazw motywów.
namespace BlokLab.WinForms.Theming;

/// <summary>Draws menus and tool bars in the theme colours: text, arrows and check marks included (none stay black in the dark theme).</summary>
// Rysowanie menu i pasków w kolorach motywu; dziedziczy po ToolStripProfessionalRenderer (nadpisuje metody).
public sealed class ThemeRenderer : ToolStripProfessionalRenderer
{
    // Paleta.
    private readonly ThemePalette _palette;

    /// <summary>A renderer for <paramref name="palette"/>.</summary>
    // Konstruktor (kolory z palety).
    public ThemeRenderer(ThemePalette palette)
        : base(new ThemeColorTable(palette))
    {
        // Paleta.
        _palette = palette;
        // Proste rogi.
        RoundedEdges = false;
    }

    /// <summary>The palette this renderer draws with.</summary>
    // Paleta.
    public ThemePalette Palette => _palette;

    /// <summary>Put in <see cref="ToolStripItem.Tag"/> of the main action (“Rozwiąż”): drawn in the accent colour, like on the website.</summary>
    // Znacznik głównego przycisku.
    public static object PrimaryItem { get; } = new();

    // Tło przycisku.
    protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
    {
        // Nie główny…
        if (e.Item.Tag != PrimaryItem)
        {
            // …metoda bazowa…
            base.OnRenderButtonBackground(e);
            // …koniec.
            return;
        }

        // Obszar.
        Rectangle bounds = new(1, 1, e.Item.Width - 3, e.Item.Height - 3);
        // Wypełnienie.
        Color fill = e.Item.Enabled ? _palette.Accent : _palette.Bg;
        // Ramka.
        Color border = e.Item.Enabled ? (e.Item.Selected || e.Item.Pressed ? _palette.Focus : _palette.Accent) : _palette.Border;
        // Zaokrąglone tło.
        RoundedRectangle.Paint(e.Graphics, bounds, Theme.Radius, fill, border, e.Item.Selected ? 2 : 1);
    }

    // Tekst pozycji.
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        // Kolor tekstu.
        e.TextColor = !e.Item.Enabled ? _palette.TextMuted : e.Item.Tag == PrimaryItem ? _palette.AccentText : _palette.Text;
        // Metoda bazowa.
        base.OnRenderItemText(e);
    }

    // Strzałka.
    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        // Kolor strzałki.
        e.ArrowColor = e.Item?.Enabled == false ? _palette.TextMuted : _palette.Text;
        // Metoda bazowa.
        base.OnRenderArrow(e);
    }

    // Znacznik zaznaczenia.
    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        // A tick drawn as lines, so that it has the text colour (the system bitmap is always black).
        Rectangle box = e.ImageRectangle;
        // Pusty obszar…
        if (box.Width <= 0 || box.Height <= 0)
        {
            // …koniec.
            return;
        }

        // Grafika.
        Graphics g = e.Graphics;
        // Poprzednie wygładzanie.
        SmoothingMode previous = g.SmoothingMode;
        // Wygładzanie.
        g.SmoothingMode = SmoothingMode.AntiAlias;
        // Jednostka.
        float unit = box.Height / 16F;
        // Pióro.
        using var pen = new Pen(_palette.Text, Math.Max(1.5F, 1.75F * unit)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        // Ptaszek.
        g.DrawLines(pen,
        [
            new PointF(box.Left + (3.5F * unit), box.Top + (8.5F * unit)),
            new PointF(box.Left + (6.5F * unit), box.Top + (11.5F * unit)),
            new PointF(box.Left + (12.5F * unit), box.Top + (4.5F * unit)),
        ]);
        // Przywracamy.
        g.SmoothingMode = previous;
    }
}
