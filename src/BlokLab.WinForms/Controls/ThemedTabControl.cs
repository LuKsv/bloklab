// Biblioteka z atrybutami dla projektanta; potem motywy.
using System.ComponentModel;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw własnych kontrolek.
namespace BlokLab.WinForms.Controls;

/// <summary>
/// A tab control painted from the palette (UX-028): the system draws the strip of the tab headers and the frame white, which
/// is a light island in the dark theme. The pages are ordinary child controls and keep drawing themselves.
/// </summary>
// Zakładki w kolorach motywu; dziedziczy po TabControl i realizuje IThemed.
public class ThemedTabControl : TabControl, IThemed
{
    // Bieżąca paleta.
    private ThemePalette _palette = Theme.Light;

    /// <summary>A tab control in the light palette until the theme is applied.</summary>
    // Konstruktor.
    public ThemedTabControl()
    {
        // Rysowanie własne z podwójnym buforem.
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Paleta nie może być null.
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        // Odświeżamy.
        Invalidate();
    }

    // Rysowanie.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Grafika.
        Graphics g = e.Graphics;
        // Tło.
        g.Clear(_palette.Bg);
        // Są zakładki…
        if (TabCount > 0)
        {
            // …obszar strony…
            Rectangle page = TabPages[0].Bounds;
            // …pióro…
            using var border = new Pen(_palette.Border);
            // …ramka strony.
            g.DrawRectangle(border, Rectangle.Inflate(page, 1, 1));
        }

        // Dla każdej zakładki…
        for (int i = 0; i < TabCount; i++)
        {
            // …prostokąt…
            Rectangle bounds = GetTabRect(i);
            // …wybrana…
            bool selected = i == SelectedIndex;
            // …pędzel…
            using (var brush = new SolidBrush(selected ? _palette.Surface : _palette.Bg))
            {
                // …tło…
                g.FillRectangle(brush, bounds);
            }

            // …pióro…
            using (var pen = new Pen(_palette.Border))
            {
                // …ramka…
                g.DrawRectangle(pen, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height);
            }

            // …tytuł…
            TextRenderer.DrawText(g, TabPages[i].Text, Font, bounds, selected ? _palette.Text : _palette.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            // …wybrana…
            if (selected)
            {
                // …pióro akcentu…
                using var accent = new Pen(_palette.Accent, 2);
                // …kreska na górze.
                g.DrawLine(accent, bounds.Left + 1, bounds.Top + 1, bounds.Right - 2, bounds.Top + 1);
            }
        }
    }
}
