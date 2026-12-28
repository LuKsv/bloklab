// Biblioteki: atrybuty projektanta i motyw.
using System.ComponentModel;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw działu Laplace’a.
namespace BlokLab.WinForms.Laplace;

/// <summary>
/// Pomoc → „Jak zapisywać zadania” (LDZ-026): the table of the notation of tasks from docs/DSL.md §10 (D24), what to type,
/// what it means and how it looks.
/// </summary>
// Okno z tabelą zapisu zadań.
public sealed partial class NotationForm : Form
{
    /// <summary>The window in the colours of the system theme (also what the designer creates).</summary>
    // Konstruktor bez parametrów (dla projektanta).
    public NotationForm()
        : this(Theme.SystemPrefersDark() ? Theme.Dark : Theme.Light)
    {
    }

    /// <summary>The window in <paramref name="palette"/>, with the rows of <see cref="Ui.LaplaceNotationRows"/>.</summary>
    // Główny konstruktor.
    public NotationForm(ThemePalette palette)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Ikona.
        Icon = AppIcon.Load();
        // Każdy wiersz tabeli…
        foreach ((string typed, string meaning, string shown) in Ui.LaplaceNotationRows)
        {
            // …pozycja z trzema kolumnami.
            notationList.Items.Add(new ListViewItem([typed, meaning, shown]));
        }

        // Motyw.
        Theme.Apply(this, palette);
    }

    /// <summary>The table.</summary>
    // Atrybut: projektant tego nie pokazuje (tabela).
    [Browsable(false)]
    public ListView Table => notationList;
}
