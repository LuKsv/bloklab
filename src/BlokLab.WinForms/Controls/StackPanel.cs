// Przestrzeń nazw własnych kontrolek.
namespace BlokLab.WinForms.Controls;

/// <summary>
/// Puts its children one under another at its own width, each as tall as it needs (like a column of blocks on the
/// website), and grows to fit them. A long formula that may be drawn smaller (<see cref="Formulas.MathView.FitWidth"/>) gets the
/// width of the column when it fits there at 60 % of its size or more; a child wider than that keeps its width, so a scrolling
/// parent can show it.
/// </summary>
// Panel układający dzieci w kolumnie; dziedziczy po Panel.
public class StackPanel : Panel
{
    /// <summary>An empty column.</summary>
    // Konstruktor.
    public StackPanel()
    {
        // Przezroczyste tło dozwolone.
        SetStyle(ControlStyles.SupportsTransparentBackColor, true);
    }

    /// <summary>The space between children, in logical pixels (96 DPI).</summary>
    // Atrybut: wartość domyślna 8.
    [System.ComponentModel.DefaultValue(8)]
    public int Gap { get; set; } = 8;

    /// <summary>Lays the children out for <paramref name="width"/> pixels and returns the height they need.</summary>
    // Układa dzieci; zwraca wysokość.
    public int Arrange(int width)
    {
        // Odstęp.
        int gap = LogicalToDeviceUnits(Gap);
        // Góra.
        int y = Padding.Top;
        // Szerokość wnętrza.
        int inner = Math.Max(1, width - Padding.Horizontal);
        // Największa szerokość.
        int widest = width;
        // Dla każdego dziecka…
        foreach (Control child in Controls)
        {
            // …niewidoczne…
            if (!child.Visible)
            {
                // …pomijamy.
                continue;
            }

            // Wcięcie.
            int indent = child.Margin.Left;
            // Dostępna szerokość.
            int available = Math.Max(1, inner - indent);
            // Rozmiar według rodzaju (polimorfizm przez dopasowanie wzorca).
            (int childWidth, int height) = child switch
            {
                // Karta wyniku.
                ResultCard card => (available, card.Arrange(available)),
                // Panel zagnieżdżony.
                StackPanel stack => (available, stack.Arrange(available)),
                // Miniatura schematu.
                Canvas.DiagramCanvas { ReadOnly: true } thumbnail => (available, thumbnail.ThumbnailHeight(available)),
                // Wzór.
                Formulas.MathView math => FormulaSize(math, available),
                // Inne.
                _ => (available, child.GetPreferredSize(new Size(available, 0)).Height),
            };
            // Położenie.
            child.SetBounds(Padding.Left + indent, y, childWidth, height);
            // Największa szerokość.
            widest = Math.Max(widest, Padding.Left + indent + childWidth + Padding.Right);
            // Następna góra.
            y += height + gap;
        }

        // Wysokość całości.
        int total = Math.Max(0, y - gap) + Padding.Bottom;
        // Rozmiar panelu.
        Size = new Size(widest, total);
        // Wysokość.
        return total;
    }

    // The size of a formula in a column of available pixels: smaller when it may shrink and then fits, else its own size.
    private static (int Width, int Height) FormulaSize(Formulas.MathView math, int available)
    {
        // Preferowany rozmiar.
        Size preferred = math.GetPreferredSize(Size.Empty);
        // Miejsce.
        int room = available - math.Padding.Horizontal;
        // Za szeroki, może się zmniejszyć i wtedy się mieści…
        if (preferred.Width > available && math.FitWidth && math.BoxFor(room) is { } box && box.Width <= room)
        {
            // …mniejszy.
            return (available, (int)MathF.Ceiling(box.Height) + math.Padding.Vertical);
        }

        // Własny rozmiar.
        return (Math.Max(1, preferred.Width), preferred.Height);
    }
}
