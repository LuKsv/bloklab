// Przestrzenie nazw: kontrolki i motywy.
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw panelu rozwiązania.
namespace BlokLab.WinForms.Solving;

/// <summary>
/// The look shared by every step card (LDZ-007): a column of controls in a thin frame in the colour of the theme. A step of
/// a diagram (<see cref="StepCard"/>) and a step of the Laplace transform (<see cref="LaplaceStepCard"/>) inherit it.
/// </summary>
// Wspólny wygląd kart kroków; klasa abstrakcyjna dziedzicząca po StackPanel.
public abstract class BorderedCard : StackPanel, IThemed
{
    // Kolor ramki.
    private Color _border = Theme.Light.Border;

    /// <summary>A card with the padding of the theme.</summary>
    // Konstruktor chroniony (tylko dla klas pochodnych).
    protected BorderedCard()
    {
        // Wypełnienie.
        Padding = new Padding(LogicalToDeviceUnits(Theme.Space(3)));
        // Odświeżanie przy zmianie rozmiaru.
        SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
    }

    /// <inheritdoc/>
    // Stosuje motyw; klasy pochodne mogą dodać swoje kolory.
    public virtual void ApplyTheme(ThemePalette palette)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Kolor ramki.
        _border = palette.Border;
        // Odświeżamy.
        Invalidate();
    }

    // Rysowanie ramki.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Argument nie może być null.
        ArgumentNullException.ThrowIfNull(e);
        // Metoda bazowa.
        base.OnPaint(e);
        // Pióro.
        using var pen = new Pen(_border);
        // Ramka.
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }
}
