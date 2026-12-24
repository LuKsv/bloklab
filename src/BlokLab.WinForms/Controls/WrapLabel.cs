// Przestrzeń nazw własnych kontrolek.
namespace BlokLab.WinForms.Controls;

/// <summary>A label whose text wraps at the width it is given (a paragraph); its height follows the text.</summary>
// Etykieta z zawijaniem tekstu; dziedziczy po Label.
public class WrapLabel : Label
{
    // Ustawienia rysowania.
    private const TextFormatFlags Flags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;

    /// <summary>A paragraph with <paramref name="text"/>.</summary>
    // Konstruktor z tekstem.
    public WrapLabel(string text)
    {
        // Rozmiar ręczny.
        AutoSize = false;
        // Bez skrótów z &.
        UseMnemonic = false;
        // Tekst.
        Text = text;
        // Nazwa dla czytników ekranu.
        AccessibleName = text;
    }

    // Preferowany rozmiar.
    public override Size GetPreferredSize(Size proposedSize)
    {
        // Szerokość.
        int width = proposedSize.Width is > 0 and < int.MaxValue ? proposedSize.Width : Math.Max(1, Width);
        // Rozmiar zawiniętego tekstu.
        Size text = TextRenderer.MeasureText(Text, Font, new Size(Math.Max(1, width - Padding.Horizontal), int.MaxValue), Flags);
        // Rozmiar.
        return new Size(width, text.Height + Padding.Vertical);
    }

    // Rysowanie.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Obszar tekstu.
        Rectangle area = new(Padding.Left, Padding.Top, Math.Max(0, Width - Padding.Horizontal), Math.Max(0, Height - Padding.Vertical));
        // Własne tło…
        if (BackColor != Color.Transparent && Parent is not null && BackColor != Parent.BackColor)
        {
            // …pędzel…
            using var brush = new SolidBrush(BackColor);
            // …wypełniamy.
            e.Graphics.FillRectangle(brush, ClientRectangle);
        }

        // Tekst.
        TextRenderer.DrawText(e.Graphics, Text, Font, area, ForeColor, Flags);
    }
}
