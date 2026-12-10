namespace BlokLab.WinForms.Controls;

/// <summary>
/// Puts its children one under another at its own width, each as tall as it needs (like a column of blocks on the
/// website), and grows to fit them. A child wider than the column (a long formula) keeps its width, so a scrolling
/// parent can show it.
/// </summary>
public class StackPanel : Panel
{
    /// <summary>An empty column.</summary>
    public StackPanel()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor, true);
    }

    /// <summary>The space between children, in logical pixels (96 DPI).</summary>
    [System.ComponentModel.DefaultValue(8)]
    public int Gap { get; set; } = 8;

    /// <summary>Lays the children out for <paramref name="width"/> pixels and returns the height they need.</summary>
    public int Arrange(int width)
    {
        int gap = LogicalToDeviceUnits(Gap);
        int y = Padding.Top;
        int inner = Math.Max(1, width - Padding.Horizontal);
        int widest = width;
        foreach (Control child in Controls)
        {
            if (!child.Visible)
            {
                continue;
            }

            int indent = child.Margin.Left;
            int available = Math.Max(1, inner - indent);
            (int childWidth, int height) = child switch
            {
                ResultCard card => (available, card.Arrange(available)),
                StackPanel stack => (available, stack.Arrange(available)),
                Canvas.DiagramCanvas { ReadOnly: true } thumbnail => (available, thumbnail.ThumbnailHeight(available)),
                Formulas.MathView math => (Math.Max(1, math.GetPreferredSize(Size.Empty).Width), math.GetPreferredSize(Size.Empty).Height),
                _ => (available, child.GetPreferredSize(new Size(available, 0)).Height),
            };
            child.SetBounds(Padding.Left + indent, y, childWidth, height);
            widest = Math.Max(widest, Padding.Left + indent + childWidth + Padding.Right);
            y += height + gap;
        }

        int total = Math.Max(0, y - gap) + Padding.Bottom;
        Size = new Size(widest, total);
        return total;
    }
}
