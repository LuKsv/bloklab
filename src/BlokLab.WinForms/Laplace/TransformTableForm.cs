// Biblioteki: atrybuty projektanta; potem tablica i własności transformaty oraz motywy.
using System.ComponentModel;
using BlokLab.Engine.Laplace.Time;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw działu Laplace’a.
namespace BlokLab.WinForms.Laplace;

/// <summary>
/// The non-modal window „Tablica transformat” (LDZ-009): every entry T1… of the table of the engine and every property W1…
/// (docs/MATH.md §12), with search by name („sinus”, „opóźnienie”). A badge „T7” of a step opens it with that row lit.
/// </summary>
// Okno tablicy transformat; klasa częściowa, dziedziczy po Form.
public sealed partial class TransformTableForm : Form
{
    // Wszystkie wiersze: odwołanie, nazwa, oryginał, transformata.
    private readonly List<(string Label, string Name, string Original, string Transform)> _rows;

    /// <summary>A window with the whole table in <paramref name="palette"/>.</summary>
    // Konstruktor.
    public TransformTableForm(ThemePalette palette)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Czcionka okna.
        Font = new Font(Theme.UiFontFamily, 10F);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Ikona.
        Icon = AppIcon.Load();
        // Paleta.
        Palette = palette;
        // Pozycje tablicy z nazwą z Ui…
        _rows = [.. LaplaceTable.Entries.Select(entry => (entry.Label, Ui.TransformTableNames[entry.Number - 1], entry.Original, entry.Transform))];
        // …i własności.
        _rows.AddRange(LaplaceProperties.Entries.Select(entry => (entry.Label, entry.Name, entry.Formula, "")));
        // Lista bez filtra.
        Fill(string.Empty);
        // Motyw.
        Theme.Apply(this, palette);
    }

    /// <summary>The colours of the window.</summary>
    // Paleta.
    public ThemePalette Palette { get; }

    /// <summary>The list of the entries.</summary>
    // Atrybut: projektant tego nie pokazuje (lista).
    [Browsable(false)]
    public ListView EntryList => entryList;

    /// <summary>The text that narrows the list (in the label, name, original or transform; case ignored).</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (filtr).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Filter
    {
        // Odczyt.
        get => searchBox.Text;
        // Zapis.
        set => searchBox.Text = value;
    }

    /// <summary>The label of the lit row („T7”), or null.</summary>
    // Atrybut: projektant tego nie pokazuje (podświetlony wiersz).
    [Browsable(false)]
    public string? Lit { get; private set; }

    /// <summary>Shows the whole table with the row <paramref name="label"/> („T7”, „W3”) selected, lit and scrolled into view.</summary>
    // Podświetla wiersz odwołania.
    public bool Light(string label)
    {
        // Odwołanie nie może być null.
        ArgumentNullException.ThrowIfNull(label);
        // Cała tablica.
        Filter = string.Empty;
        // Szukany wiersz.
        ListViewItem? row = entryList.Items.Cast<ListViewItem>().FirstOrDefault(item => item.Text == label);
        // Nie ma…
        if (row is null)
        {
            // …nic.
            return false;
        }

        // Zaznaczony…
        row.Selected = true;
        // …z fokusem…
        row.Focused = true;
        // …w kolorze wyróżnienia…
        row.BackColor = Color.FromArgb(64, Palette.HlNew);
        // …widoczny.
        row.EnsureVisible();
        // Zapamiętujemy.
        Lit = label;
        // Jest.
        return true;
    }

    // Wypełnia listę wierszami pasującymi do filtra.
    private void Fill(string filter)
    {
        // Bez odświeżania na czas zmian.
        entryList.BeginUpdate();
        // Czyścimy.
        entryList.Items.Clear();
        // Dla każdego wiersza…
        foreach ((string label, string name, string original, string transform) in _rows)
        {
            // …pasuje do filtra…
            if (filter.Length == 0 || $"{label} {name} {original} {transform}".Contains(filter.Trim(), StringComparison.CurrentCultureIgnoreCase))
            {
                // …dodajemy.
                entryList.Items.Add(new ListViewItem([label, name, original, transform]) { Name = label });
            }
        }

        // Koniec zmian.
        entryList.EndUpdate();
    }

    // Zmiana filtra.
    private void searchBox_TextChanged(object? sender, EventArgs e) => Fill(searchBox.Text);

    // „Zamknij”.
    private void closeButton_Click(object? sender, EventArgs e) => Close();
}
