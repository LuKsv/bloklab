// Biblioteki: atrybuty projektanta i motywy.
using System.ComponentModel;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw działu Laplace’a.
namespace BlokLab.WinForms.Laplace;

/// <summary>
/// The window shown before the PDF of a set is saved with „Wstęp teoretyczny” on (LDZ-033): the introduction once at the
/// beginning (shared by all the tasks) or at every task.
/// </summary>
// Okno wyboru miejsca wstępu teoretycznego w PDF.
public partial class PdfIntroForm : Form
{
    /// <summary>The window for the designer.</summary>
    // Konstruktor dla projektanta.
    public PdfIntroForm()
        : this(Theme.Light)
    {
    }

    /// <summary>The window in the colours of <paramref name="palette"/>, „Raz na początku” chosen.</summary>
    // Konstruktor: motyw.
    public PdfIntroForm(ThemePalette palette)
    {
        // Motyw musi być podany.
        ArgumentNullException.ThrowIfNull(palette);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Ikona.
        Icon = AppIcon.Load();
        // Kolory motywu.
        Theme.Apply(this, palette);
    }

    /// <summary>True for „Raz na początku”, false for „Przy każdym zadaniu”.</summary>
    // Atrybut: projektant tego nie zapisuje (wybór).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Once
    {
        // Wybór.
        get => onceRadioButton.Checked;
        // Nowy wybór.
        set => (onceRadioButton.Checked, eachRadioButton.Checked) = (value, !value);
    }
}
