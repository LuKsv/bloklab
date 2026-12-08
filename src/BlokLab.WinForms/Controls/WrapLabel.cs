namespace BlokLab.WinForms.Controls;

/// <summary>A label whose text wraps at the width it is given (a paragraph); its height follows the text.</summary>
public class WrapLabel : Label
{
    private const TextFormatFlags Flags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;

    /// <summary>A paragraph with <paramref name="text"/>.</summary>
    public WrapLabel(string text)
    {
        AutoSize = false;
        UseMnemonic = false;
        Text = text;
        AccessibleName = text;
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        int width = proposedSize.Width is > 0 and < int.MaxValue ? proposedSize.Width : Math.Max(1, Width);
        Size text = TextRenderer.MeasureText(Text, Font, new Size(Math.Max(1, width - Padding.Horizontal), int.MaxValue), Flags);
        return new Size(width, text.Height + Padding.Vertical);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Rectangle area = new(Padding.Left, Padding.Top, Math.Max(0, Width - Padding.Horizontal), Math.Max(0, Height - Padding.Vertical));
        if (BackColor != Color.Transparent && Parent is not null && BackColor != Parent.BackColor)
        {
            using var brush = new SolidBrush(BackColor);
            e.Graphics.FillRectangle(brush, ClientRectangle);
        }

        TextRenderer.DrawText(e.Graphics, Text, Font, area, ForeColor, Flags);
    }
}
