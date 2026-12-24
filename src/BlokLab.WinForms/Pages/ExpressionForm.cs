// Przestrzeń nazw motywów.
using BlokLab.WinForms.Theming;

// Przestrzeń nazw okien zadań.
namespace BlokLab.WinForms.Pages;

/// <summary>The „Wyrażenie” view in its own window (menu Widok → Wyrażenie), the twin of the website's /wyrazenie.</summary>
// Okno wzoru; klasa częściowa (reszta w ExpressionForm.Designer.cs), dziedziczy po Form.
public sealed partial class ExpressionForm : Form
{
    /// <summary>A window with the „Wyrażenie” view in <paramref name="palette"/>.</summary>
    // Konstruktor.
    public ExpressionForm(ThemePalette palette)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Czcionka okna.
        Font = new Font(Theme.UiFontFamily, 9F);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Ikona.
        Icon = AppIcon.Load();
        // Fokus w polu.
        ActiveControl = Page.Input;
        // Paleta.
        Palette = palette;
        // Motyw.
        Theme.Apply(this, palette);
    }

    /// <summary>The view inside.</summary>
    // Strona wzoru.
    public ExpressionPage Page => expressionPage;

    /// <summary>The colours of the window (those of the main window when it was opened).</summary>
    // Paleta.
    public ThemePalette Palette { get; }

    // Po utworzeniu uchwytu okna…
    protected override void OnHandleCreated(EventArgs e)
    {
        // …metoda bazowa…
        base.OnHandleCreated(e);
        // …motyw (także ramka okna).
        Theme.Apply(this, Palette);
    }

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne…
        if (disposing)
        {
            // …ikona.
            Icon?.Dispose();
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }
}
