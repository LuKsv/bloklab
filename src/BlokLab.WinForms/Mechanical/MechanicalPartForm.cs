// Biblioteki: atrybuty projektanta, formatowanie, algebra, wartości bloków i motywy.
using System.ComponentModel;
using System.Globalization;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw okna działu mechanicznego.
namespace BlokLab.WinForms.Mechanical;

/// <summary>
/// The window of a part of a mechanical system (MEC-013): the points of a new mass, spring or damper with its value in
/// kg, N/m or N·s/m, the kind and the point of the input or the output, or a new value of a part. A wrong field gives a
/// message in Polish and „Ustaw” does not close the window.
/// </summary>
// Okno elementu układu mechanicznego (punkty, wartość z jednostką, wejście, wyjście).
public partial class MechanicalPartForm : Form
{
    // Punkty układu (z ścianą 0).
    private readonly IReadOnlyList<string> _points;

    // Sprężyny i tłumiki (dla siły w elemencie).
    private readonly IReadOnlyList<string> _links;

    /// <summary>The window for the designer.</summary>
    // Konstruktor dla projektanta.
    public MechanicalPartForm()
        : this(MechanicalPartKind.Spring, "k1", ["0", "h1"], [], string.Empty, Theme.Light)
    {
    }

    /// <summary>The window of the kind for the part <paramref name="name"/>, with the points and the parts of the system.</summary>
    // Konstruktor: rodzaj, nazwa, punkty, elementy, wartość i motyw.
    public MechanicalPartForm(MechanicalPartKind kind, string name, IReadOnlyList<string> points, IReadOnlyList<string> parts, string value, ThemePalette palette)
    {
        // Argumenty muszą być podane.
        ArgumentNullException.ThrowIfNull(name);
        // Punkty.
        ArgumentNullException.ThrowIfNull(points);
        // Elementy.
        ArgumentNullException.ThrowIfNull(parts);
        // Motyw.
        ArgumentNullException.ThrowIfNull(palette);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Rodzaj.
        Kind = kind;
        // Nazwa elementu.
        PartName = name;
        // Punkty.
        _points = points;
        // Sprężyny i tłumiki.
        _links = [.. parts.Where(part => part.Length > 0 && part[0] is 'k' or 'b')];
        // Ikona.
        Icon = AppIcon.Load();
        // Pytanie.
        promptLabel.Text = kind switch
        {
            // Masa.
            MechanicalPartKind.Mass => string.Format(CultureInfo.CurrentCulture, Ui.MechanicalPartMassPrompt, name),
            // Sprężyna.
            MechanicalPartKind.Spring => string.Format(CultureInfo.CurrentCulture, Ui.MechanicalPartSpringPrompt, name),
            // Tłumik.
            MechanicalPartKind.Damper => string.Format(CultureInfo.CurrentCulture, Ui.MechanicalPartDamperPrompt, name),
            // Wejście.
            MechanicalPartKind.Input => Ui.MechanicalPartInputPrompt,
            // Wyjście.
            MechanicalPartKind.Output => Ui.MechanicalPartOutputPrompt,
            // Nowa wartość.
            _ => string.Format(CultureInfo.CurrentCulture, Ui.MechanicalPartValuePrompt, name),
        };
        // Rodzaje wejścia albo wyjścia.
        kindComboBox.Items.AddRange(kind switch
        {
            // Wejście.
            MechanicalPartKind.Input => [Ui.MechanicalInputDisplacement, Ui.MechanicalInputVelocity, Ui.MechanicalInputForce],
            // Wyjście.
            MechanicalPartKind.Output => [Ui.MechanicalOutputDisplacement, Ui.MechanicalOutputVelocity, Ui.MechanicalOutputAngle, Ui.MechanicalOutputForce],
            // Inne: bez rodzaju.
            _ => Array.Empty<object>(),
        });
        // Rodzaj widoczny dla wejścia i wyjścia.
        (kindLabel.Visible, kindComboBox.Visible) = (kindComboBox.Items.Count > 0, kindComboBox.Items.Count > 0);
        // Pierwszy rodzaj.
        if (kindComboBox.Items.Count > 0)
        {
            // Wybór.
            kindComboBox.SelectedIndex = 0;
        }

        // Pierwszy punkt widoczny poza zmianą wartości.
        (firstLabel.Visible, firstComboBox.Visible) = (kind != MechanicalPartKind.Value, kind != MechanicalPartKind.Value);
        // Podpis pierwszego punktu.
        firstLabel.Text = kind is MechanicalPartKind.Spring or MechanicalPartKind.Damper ? Ui.MechanicalPartFirst : kind == MechanicalPartKind.Output ? Ui.MechanicalPartTarget : Ui.MechanicalPartPoint;
        // Drugi punkt tylko dla sprężyny i tłumika.
        (secondLabel.Visible, secondComboBox.Visible) = (kind is MechanicalPartKind.Spring or MechanicalPartKind.Damper, kind is MechanicalPartKind.Spring or MechanicalPartKind.Damper);
        // Punkty na listach.
        FillPoints();
        // Wartość: podpis z jednostką albo ramię.
        valueLabel.Text = kind == MechanicalPartKind.Output ? Ui.MechanicalPartArm : string.Format(CultureInfo.CurrentCulture, Ui.MechanicalPartValueFormat, UnitOf(name), name);
        // Wartość niewidoczna dla wejścia.
        (valueLabel.Visible, valueTextBox.Visible) = (kind != MechanicalPartKind.Input, kind != MechanicalPartKind.Input);
        // Kolory.
        Theme.Apply(this, palette);
        // Błędy w kolorze ostrzeżenia.
        errorLabel.ForeColor = palette.HlReplaced;
        // Wartość.
        valueTextBox.Text = value;
        // Kursor w pierwszym widocznym polu.
        ActiveControl = kind == MechanicalPartKind.Value ? valueTextBox : kindComboBox.Visible ? kindComboBox : firstComboBox;
    }

    /// <summary>What the window asks for.</summary>
    // Rodzaj okna.
    [Browsable(false)]
    public MechanicalPartKind Kind { get; }

    /// <summary>The name of the part (new or changed).</summary>
    // Nazwa elementu.
    [Browsable(false)]
    public string PartName { get; }

    /// <summary>The number of the kind of the input or the output chosen.</summary>
    // Numer rodzaju.
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int KindIndex
    {
        // Odczyt.
        get => kindComboBox.SelectedIndex;
        // Zapis.
        set => kindComboBox.SelectedIndex = value;
    }

    /// <summary>The first point (or the part of a force).</summary>
    // Pierwszy punkt.
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string First
    {
        // Odczyt.
        get => firstComboBox.Text.Trim();
        // Zapis.
        set => firstComboBox.Text = value;
    }

    /// <summary>The second point.</summary>
    // Drugi punkt.
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Second
    {
        // Odczyt.
        get => secondComboBox.Text.Trim();
        // Zapis.
        set => secondComboBox.Text = value;
    }

    /// <summary>The text of the value (or of the arm).</summary>
    // Tekst wartości.
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string ValueText
    {
        // Odczyt.
        get => valueTextBox.Text.Trim();
        // Zapis.
        set => valueTextBox.Text = value;
    }

    /// <summary>The points offered in the first list.</summary>
    // Punkty pierwszej listy.
    [Browsable(false)]
    public IEnumerable<string> FirstChoices => firstComboBox.Items.Cast<string>();

    /// <summary>The message under the fields (empty when they are right).</summary>
    // Komunikat pod polami.
    [Browsable(false)]
    public string Error => errorLabel.Text;

    /// <summary>The notation of the input or the output („F(h)”, „φ(y, l)”…), after <see cref="TryRead"/>.</summary>
    // Zapis wejścia albo wyjścia.
    [Browsable(false)]
    public string Notation { get; private set; } = string.Empty;

    /// <summary>The unit of the value of a part by the first letter of its name: kg, N/m or N·s/m.</summary>
    // Jednostka wartości elementu.
    public static string UnitOf(string name) => name.StartsWith('m') ? Ui.MechanicalUnitMass : name.StartsWith('b') ? Ui.MechanicalUnitDamper : Ui.MechanicalUnitSpring;

    /// <summary>Checks the fields: sets <see cref="Notation"/> and the message; true when they are right.</summary>
    // Sprawdza pola.
    public bool TryRead()
    {
        // Komunikat.
        string? error = Check();
        // Pokazujemy.
        errorLabel.Text = error ?? string.Empty;
        // Wynik.
        return error is null;
    }

    // Komunikat błędu albo null.
    private string? Check()
    {
        // Zapis pusty na start.
        Notation = string.Empty;
        // Zmiana wartości: tylko wartość.
        if (Kind == MechanicalPartKind.Value)
        {
            // Wartość.
            return ValueError(ValueText);
        }

        // Siła w elemencie: nazwa elementu.
        if (Kind == MechanicalPartKind.Output && KindIndex == 3)
        {
            // Element z listy.
            if (!_links.Contains(First, StringComparer.Ordinal))
            {
                // Komunikat.
                return First.Length == 0 ? Ui.MechanicalPartNoPoint : string.Format(CultureInfo.CurrentCulture, Ui.MechanicalPartNoTargetFormat, First);
            }

            // Zapis.
            Notation = "F(" + First + ")";
            // Dobrze.
            return null;
        }

        // Pierwszy punkt.
        if (PointError(First) is { } first)
        {
            // Komunikat.
            return first;
        }

        // Według rodzaju.
        switch (Kind)
        {
            // Sprężyna i tłumik: drugi punkt i wartość.
            case MechanicalPartKind.Spring or MechanicalPartKind.Damper:
                // Drugi punkt.
                if (PointError(Second) is { } second)
                {
                    // Komunikat.
                    return second;
                }

                // Różne końce.
                if (First == Second)
                {
                    // Komunikat.
                    return Ui.MechanicalPartSamePoints;
                }

                // Wartość.
                return ValueError(ValueText);
            // Masa: wartość.
            case MechanicalPartKind.Mass:
                // Wartość.
                return ValueError(ValueText);
            // Wejście: x, v(p) albo F(p).
            case MechanicalPartKind.Input:
                // Zapis.
                Notation = KindIndex switch { 1 => "v(" + First + ")", 2 => "F(" + First + ")", _ => First };
                // Dobrze.
                return null;
            // Wyjście: y, v(p) albo φ(p, ramię).
            default:
                // Kąt wymaga ramienia.
                if (KindIndex == 2)
                {
                    // Brak ramienia.
                    if (ValueText.Length == 0)
                    {
                        // Komunikat.
                        return Ui.MechanicalPartNoArm;
                    }

                    // Zła wartość ramienia.
                    if (ValueError(ValueText) is { } arm)
                    {
                        // Komunikat.
                        return arm;
                    }
                }

                // Zapis.
                Notation = KindIndex switch { 1 => "v(" + First + ")", 2 => "φ(" + First + ", " + ValueText + ")", _ => First };
                // Dobrze.
                return null;
        }
    }

    // Komunikat dla złego punktu albo null.
    private string? PointError(string point)
    {
        // Brak punktu.
        if (point.Length == 0)
        {
            // Komunikat.
            return Ui.MechanicalPartNoPoint;
        }

        // Ściana tylko dla sprężyny i tłumika.
        if (point == "0")
        {
            // Dozwolone końce elementu.
            return Kind is MechanicalPartKind.Spring or MechanicalPartKind.Damper ? null : string.Format(CultureInfo.CurrentCulture, Ui.MechanicalPartBadPointFormat, point);
        }

        // Nazwa punktu jak symbol (h1, x, y).
        return Symbol.TryCreate(point, out _, out _) && !point.Contains(' ', StringComparison.Ordinal) ? null : string.Format(CultureInfo.CurrentCulture, Ui.MechanicalPartBadPointFormat, point);
    }

    // Komunikat dla złej wartości albo null (puste pole jest dobre).
    private static string? ValueError(string value)
    {
        // Puste: symbol z nazwy.
        if (value.Length == 0)
        {
            // Dobrze.
            return null;
        }

        // Odczyt może się nie udać.
        try
        {
            // Wzór.
            _ = BlockValues.Parse(value);
            // Dobrze.
            return null;
        }
        // Zły wzór.
        catch (Exception exception) when (exception is ArgumentException or FormatException or DivideByZeroException)
        {
            // Komunikat.
            return string.Format(CultureInfo.CurrentCulture, Ui.MechanicalPartBadValueFormat, value);
        }
    }

    // Wypełnia listy punktów według rodzaju.
    private void FillPoints()
    {
        // Poprzedni tekst.
        string first = firstComboBox.Text;
        // Punkty bez ściany dla masy, wejścia i wyjścia; elementy dla siły.
        IEnumerable<string> choices = Kind == MechanicalPartKind.Output && KindIndex == 3 ? _links : Kind is MechanicalPartKind.Spring or MechanicalPartKind.Damper ? _points : _points.Where(point => point != "0");
        // Czyścimy.
        firstComboBox.Items.Clear();
        // Nowe pozycje.
        firstComboBox.Items.AddRange([.. choices.Cast<object>()]);
        // Tekst zostaje.
        firstComboBox.Text = first;
        // Drugi punkt: wszystkie punkty.
        if (secondComboBox.Items.Count == 0)
        {
            // Pozycje.
            secondComboBox.Items.AddRange([.. _points.Cast<object>()]);
        }
    }

    // Zmiana pola: nowe listy i komunikat znika.
    private void field_Changed(object? sender, EventArgs e)
    {
        // Zmiana rodzaju: nowe listy.
        if (sender == kindComboBox && _points is not null)
        {
            // Listy.
            FillPoints();
        }

        // Komunikat znika do następnego sprawdzenia.
        errorLabel.Text = string.Empty;
    }

    // „Ustaw”: zamyka tylko przy dobrych polach.
    private void okButton_Click(object? sender, EventArgs e)
    {
        // Dobre pola.
        if (TryRead())
        {
            // Wynik okna.
            DialogResult = DialogResult.OK;
            // Zamykamy.
            Close();
        }
    }
}
