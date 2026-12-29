// Biblioteki: kolekcje, formatowanie, atrybuty projektanta, algebra, obwody i motywy.
using System.Collections.Immutable;
using System.ComponentModel;
using System.Globalization;
using BlokLab.Algebra;
using BlokLab.Engine.Electrical;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw okna działu „Układy elektryczne”.
namespace BlokLab.WinForms.Electrical;

/// <summary>
/// The window of the values of all the elements, shown by „Rozwiąż”: one row per R, L and C with its unit and a field
/// with its value (a number with a unit, or a symbol). An empty field keeps the symbol of the element. A wrong text gives
/// a message in Polish and „Rozwiąż” does not close the window.
/// </summary>
// Okno wartości wszystkich elementów przed rozwiązaniem.
public partial class CircuitValuesForm : Form
{
    // Pola wartości według nazwy elementu.
    private readonly Dictionary<string, TextBox> _fields = new(StringComparer.Ordinal);
    // Listy jednostek elementów (ELE-021).
    private readonly Dictionary<string, ComboBox> _units = new(StringComparer.Ordinal);
    // Elementy w kolejności wierszy.
    private readonly ImmutableArray<PassivePart> _parts;

    /// <summary>The window for the designer.</summary>
    // Konstruktor dla projektanta.
    public CircuitValuesForm()
        : this([new ResistorPart("R", 1, 2)], Theme.Light)
    {
    }

    /// <summary>The window for the elements, each field with the current value of its element.</summary>
    // Konstruktor: elementy i motyw.
    public CircuitValuesForm(IReadOnlyList<PassivePart> parts, ThemePalette palette)
    {
        // Elementy muszą być podane.
        ArgumentNullException.ThrowIfNull(parts);
        // Motyw musi być podany.
        ArgumentNullException.ThrowIfNull(palette);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Elementy.
        _parts = [.. parts];
        // Ikona.
        Icon = AppIcon.Load();
        // Wiersz dla każdego elementu.
        foreach (PassivePart part in _parts)
        {
            // Podpis: sama nazwa (jednostka w liście obok).
            var label = new Label { Text = part.Name, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 12, 6) };
            // Pole z bieżącą wartością (sam symbol: puste).
            var field = new TextBox { Text = TextOf(part), Dock = DockStyle.Fill, AccessibleName = part.Name, PlaceholderText = part.Name, Margin = new Padding(0, 3, 0, 3) };
            // Wiersz tabeli.
            valuesTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            // Podpis w pierwszej kolumnie.
            valuesTable.Controls.Add(label, 0, valuesTable.RowStyles.Count - 1);
            // Pole w drugiej.
            valuesTable.Controls.Add(field, 1, valuesTable.RowStyles.Count - 1);
            // Lista jednostek: podstawowa na start.
            var unit = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = part.Name + ": " + Ui.ElectricalValueUnit, Width = 80, Margin = new Padding(6, 3, 0, 3) };
            // Jednostki elementu.
            unit.Items.AddRange([.. PartValueText.UnitsOf(part).Cast<object>()]);
            // Pierwsza.
            unit.SelectedIndex = unit.Items.Count > 0 ? 0 : -1;
            // Do tabeli.
            valuesTable.Controls.Add(unit, 2, valuesTable.RowStyles.Count - 1);
            // Zapamiętujemy listę.
            _units[part.Name] = unit;
            // Zapamiętujemy.
            _fields[part.Name] = field;
        }

        // Liczba wierszy.
        valuesTable.RowCount = _parts.Length;
        // Kolory.
        Theme.Apply(this, palette);
        // Błędy w kolorze ostrzeżenia.
        errorLabel.ForeColor = palette.HlReplaced;
        // Kursor w pierwszym polu.
        ActiveControl = _fields.Count > 0 ? _fields[_parts[0].Name] : solveButton;
    }

    /// <summary>The field of the element called <paramref name="name"/>.</summary>
    // Pole wartości elementu.
    public TextBox Field(string name) => _fields[name];

    /// <summary>The unit list of the element <paramref name="name"/>.</summary>
    // Lista jednostek elementu.
    public ComboBox UnitList(string name) => _units[name];

    /// <summary>The names of the elements in the order of the rows.</summary>
    // Nazwy elementów w kolejności.
    [Browsable(false)]
    public IEnumerable<string> Names => _parts.Select(part => part.Name);

    /// <summary>The values read from the fields (an empty field: the symbol of the element), set by a right <see cref="TryRead"/>.</summary>
    // Odczytane wartości.
    [Browsable(false)]
    public ImmutableSortedDictionary<string, RationalFunction> Values { get; private set; } = ImmutableSortedDictionary<string, RationalFunction>.Empty;

    /// <summary>The message under the table (empty when every field is right).</summary>
    // Komunikat błędu.
    [Browsable(false)]
    public string Error => errorLabel.Text;

    /// <summary>The text of the field for the value of <paramref name="part"/>: empty when the value is its own symbol.</summary>
    // Tekst wartości elementu do pola.
    public static string TextOf(PassivePart part)
    {
        // Element musi być podany.
        ArgumentNullException.ThrowIfNull(part);
        // Wartość jako tekst.
        string text = PartValueForm.TextOf(part.Value);
        // Sam symbol: pole puste.
        return text == part.Name ? string.Empty : text;
    }

    /// <summary>Reads every field into <see cref="Values"/>; false with a message for the first wrong one.</summary>
    // Odczytuje wszystkie pola.
    public bool TryRead()
    {
        // Wartości.
        var values = ImmutableSortedDictionary.CreateBuilder<string, RationalFunction>(StringComparer.Ordinal);
        // Każdy element…
        foreach (PassivePart part in _parts)
        {
            // …tekst pola (puste: symbol elementu)…
            string text = _fields[part.Name].Text.Trim() is { Length: > 0 } typed ? PartValueText.WithUnit(typed, _units[part.Name].SelectedItem as string ?? string.Empty) : part.Name;
            // …odczyt…
            if (!PartValueForm.TryRead(PartValueKind.Value, part, text, out RationalFunction? value, out _, out string? error) || value is null)
            {
                // …komunikat z nazwą…
                errorLabel.Text = string.Format(CultureInfo.CurrentCulture, Ui.ElectricalValuesErrorFormat, part.Name, error ?? Ui.ElectricalValueEmpty);
                // …kursor w złym polu.
                _fields[part.Name].Focus();
                // Zły tekst.
                return false;
            }

            // …wartość.
            values[part.Name] = value;
        }

        // Bez błędu.
        errorLabel.Text = string.Empty;
        // Wartości.
        Values = values.ToImmutable();
        // Dobrze.
        return true;
    }

    // „Rozwiąż”: zamyka tylko przy poprawnych wartościach.
    private void solveButton_Click(object? sender, EventArgs e)
    {
        // Poprawne…
        if (TryRead())
        {
            // …zatwierdzamy.
            DialogResult = DialogResult.OK;
        }
    }
}
