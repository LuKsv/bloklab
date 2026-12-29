// Biblioteki: kod diagnostyczny, formatowanie, atrybuty projektanta, algebra, wzory, obwody, zapis funkcji czasu i motywy.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw okna działu „Układy elektryczne”.
namespace BlokLab.WinForms.Electrical;

/// <summary>
/// The window of a value of a part (ELE-012): the value of R, L or C with its unit, the forcing of a source as a formula of
/// time, or the initial value of a capacitor or an inductor. The formula is shown below the field as the student types; a
/// wrong text gives a message in Polish and „Ustaw” does not close the window.
/// </summary>
// Okno wartości elementu, wymuszenia albo warunku początkowego.
public partial class PartValueForm : Form
{
    /// <summary>The window for the designer.</summary>
    // Konstruktor dla projektanta.
    public PartValueForm()
        : this(PartValueKind.Value, new ResistorPart("R", 1, 2), string.Empty, Theme.Light)
    {
    }

    /// <summary>The window for the part, with the current text.</summary>
    // Konstruktor: rodzaj, element, tekst i motyw.
    public PartValueForm(PartValueKind kind, CircuitPart part, string text, ThemePalette palette)
    {
        // Element musi być podany.
        ArgumentNullException.ThrowIfNull(part);
        // Motyw musi być podany.
        ArgumentNullException.ThrowIfNull(palette);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Rodzaj.
        Kind = kind;
        // Element.
        Part = part;
        // Ikona.
        Icon = AppIcon.Load();
        // Tytuł i pytanie według rodzaju.
        (Text, promptLabel.Text) = kind switch
        {
            // Wartość.
            PartValueKind.Value => (Ui.ElectricalValueTitle, string.Format(CultureInfo.CurrentCulture, Ui.ElectricalValuePromptFormat, part.Name, PartValueText.UnitOf(part))),
            // Wymuszenie.
            PartValueKind.Forcing => (Ui.ElectricalForcingTitle, string.Format(CultureInfo.CurrentCulture, Ui.ElectricalForcingPromptFormat, part.Name)),
            // Warunek początkowy.
            _ => (Ui.ElectricalInitialTitle, string.Format(CultureInfo.CurrentCulture, Ui.ElectricalInitialPromptFormat, InitialName(part))),
        };
        // Jednostki elementu (tylko przy wartości).
        unitComboBox.Items.AddRange([.. (kind == PartValueKind.Value ? PartValueText.UnitsOf(part) : []).Cast<object>()]);
        // Lista widoczna, gdy są jednostki.
        unitComboBox.Visible = unitComboBox.Items.Count > 0;
        // Podstawowa jednostka.
        if (unitComboBox.Items.Count > 0)
        {
            // Pierwsza.
            unitComboBox.SelectedIndex = 0;
        }

        // Kolory.
        Theme.Apply(this, palette);
        // Błędy w kolorze ostrzeżenia.
        errorLabel.ForeColor = palette.HlReplaced;
        // Tekst (odświeża podgląd).
        valueTextBox.Text = text;
        // Podgląd także dla pustego tekstu.
        _ = TryRead();
        // Kursor w polu.
        ActiveControl = valueTextBox;
    }

    /// <summary>What the window asks for.</summary>
    // Rodzaj.
    [Browsable(false)]
    public PartValueKind Kind { get; }

    /// <summary>The part.</summary>
    // Element.
    [Browsable(false)]
    public CircuitPart Part { get; }

    /// <summary>The text of the field.</summary>
    // Tekst pola.
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string InputText
    {
        // Odczyt.
        get => valueTextBox.Text;
        // Zapis.
        set => valueTextBox.Text = value;
    }

    /// <summary>The value read (for a value or an initial value; null for an empty initial value).</summary>
    // Odczytana wartość.
    [Browsable(false)]
    public RationalFunction? Value { get; private set; }

    /// <summary>The forcing read (null for an empty field).</summary>
    // Odczytane wymuszenie.
    [Browsable(false)]
    public TimeExpr? Forcing { get; private set; }

    /// <summary>The message under the field (empty when the text is right).</summary>
    // Komunikat pod polem.
    [Browsable(false)]
    public string Error => errorLabel.Text;

    /// <summary>The formula of the preview, or null.</summary>
    // Wzór podglądu.
    [Browsable(false)]
    public MathNode? Preview => previewView.Node;

    /// <summary>Reads a text of the kind for the part: the value or the forcing, or a message in Polish.</summary>
    // Odczyt tekstu danego rodzaju.
    public static bool TryRead(PartValueKind kind, CircuitPart part, string text, out RationalFunction? value, out TimeExpr? forcing, [NotNullWhen(false)] out string? error)
    {
        // Argumenty muszą być podane.
        ArgumentNullException.ThrowIfNull(part);
        // Tekst musi być podany.
        ArgumentNullException.ThrowIfNull(text);
        // Bez wyników na start.
        (value, forcing, error) = (null, null, null);
        // Bez odstępów.
        string trimmed = text.Trim();
        // Według rodzaju.
        switch (kind)
        {
            // Wartość elementu.
            case PartValueKind.Value:
                // Puste: zostaje symbol (wartość nieobowiązkowa).
                if (trimmed.Length == 0)
                {
                    // Bez wartości.
                    return true;
                }

                // Wartość z jednostką.
                return PartValueText.TryParse(trimmed, part, out value, out error);
            // Wymuszenie.
            case PartValueKind.Forcing:
                // Puste: bez wymuszenia.
                if (trimmed.Length == 0)
                {
                    // Dobrze.
                    return true;
                }

                // Wzór funkcji czasu.
                if (TimeExprParser.TryParse(trimmed, out TimeExpr? function, out ParseError? problem))
                {
                    // Wymuszenie.
                    forcing = function;
                    // Dobrze.
                    return true;
                }

                // Komunikat.
                error = string.Format(CultureInfo.CurrentCulture, Ui.ElectricalForcingErrorFormat, trimmed, problem.Message);
                // Źle.
                return false;
            // Warunek początkowy.
            default:
                // Puste: zero.
                if (trimmed.Length == 0)
                {
                    // Dobrze.
                    return true;
                }

                // Odczyt może się nie udać.
                try
                {
                    // Wartość.
                    value = BlockValues.Parse(trimmed);
                    // Dobrze.
                    return true;
                }
                // Zła wartość.
                catch (Exception exception) when (exception is ArgumentException or FormatException or DivideByZeroException)
                {
                    // Komunikat.
                    error = string.Format(CultureInfo.CurrentCulture, Ui.ElectricalInitialErrorFormat, trimmed);
                    // Źle.
                    return false;
                }
        }
    }

    /// <summary>The text shown in the field for the current value (empty for none).</summary>
    // Tekst pola dla bieżącej wartości.
    public static string TextOf(RationalFunction? value) => value is null ? string.Empty : TextFormatter.Format(CircuitTransfer.Display(value));

    /// <summary>The unit chosen in the list (empty when the element has none).</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (jednostka).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Unit
    {
        // Odczyt.
        get => unitComboBox.SelectedItem as string ?? string.Empty;
        // Zapis: pozycja z listy.
        set => unitComboBox.SelectedItem = value;
    }

    /// <summary>The units of the list.</summary>
    // Atrybut: projektant tego nie pokazuje (jednostki).
    [Browsable(false)]
    public IEnumerable<string> Units => unitComboBox.Items.Cast<string>();

    /// <summary>Reads the field: sets <see cref="Value"/> or <see cref="Forcing"/>, the preview and the message; true when right.</summary>
    // Odczytuje pole i odświeża podgląd.
    public bool TryRead()
    {
        // Odczyt.
        bool right = TryRead(Kind, Part, Kind == PartValueKind.Value ? PartValueText.WithUnit(InputText, Unit) : InputText, out RationalFunction? value, out TimeExpr? forcing, out string? error);
        // Wyniki.
        (Value, Forcing) = (value, forcing);
        // Komunikat: przy pustej wartości zostaje symbol.
        errorLabel.Text = error ?? (InputText.Trim().Length == 0 ? (Kind == PartValueKind.Value ? string.Format(CultureInfo.CurrentCulture, Ui.ElectricalValueSymbolFormat, Part.Name) : Ui.ElectricalValueEmpty) : string.Empty);
        // Podgląd: wymuszenie, wartość albo nic.
        previewView.Node = forcing?.ToMathNode() ?? (value is null ? null : CircuitTransfer.Display(value));
        // Wynik.
        return right;
    }

    // Nazwa wielkości warunku: u_C albo i_L.
    private static string InitialName(CircuitPart part) => (part is InductorPart ? "i_" : "u_") + part.Name;

    // Zmiana tekstu: podgląd.
    private void valueTextBox_TextChanged(object? sender, EventArgs e) => TryRead();

    // „Ustaw”: zamyka tylko przy dobrym tekście.
    private void okButton_Click(object? sender, EventArgs e)
    {
        // Dobry tekst.
        if (TryRead())
        {
            // Wynik okna.
            DialogResult = DialogResult.OK;
            // Zamykamy.
            Close();
        }
    }
}
