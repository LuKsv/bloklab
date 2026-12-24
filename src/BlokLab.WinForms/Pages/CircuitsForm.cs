// Biblioteki: atrybuty projektanta, wyrażenia regularne; potem przestrzenie nazw projektu.
using System.ComponentModel;
using System.Text.RegularExpressions;
using BlokLab.Engine.Circuits;
using BlokLab.Engine.Solutions;
using BlokLab.Engine.Tasks;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw okien zadań.
namespace BlokLab.WinForms.Pages;

/// <summary>
/// The „Obwody” window: the series arm and the shunt arm of a voltage divider are built with buttons that append R, L or C
/// (in series with + or in parallel with ||) under the next free name, and „Rozwiąż” shows the divider step by step.
/// </summary>
// Okno obwodów (drabinka RLC); klasa częściowa, dziedziczy po Form.
public sealed partial class CircuitsForm : Form
{
    // Wzorzec nazw elementów (R1, L2, C3).
    private static readonly Regex NamePattern = new(@"\b[RLC](\d+)\b", RegexOptions.Compiled);

    // Panel wyników.
    private StackPanel _results = new();

    /// <summary>A window in <paramref name="palette"/>.</summary>
    // Konstruktor.
    public CircuitsForm(ThemePalette palette)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Czcionka okna.
        Font = new Font(Theme.UiFontFamily, 9F);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Ikona.
        Icon = AppIcon.Load();
        // Czcionka nagłówka.
        headingLabel.Font = new Font(Theme.UiFontFamily, 16F, FontStyle.Bold);
        // Czcionka gałęzi szeregowej.
        seriesTextBox.Font = new Font(Theme.CodeFontFamily, 10F);
        // Czcionka gałęzi poprzecznej.
        shuntTextBox.Font = new Font(Theme.CodeFontFamily, 10F);
        // Czcionka wartości.
        valuesTextBox.Font = new Font(Theme.CodeFontFamily, 10F);
        // Wyniki.
        resultsPanel.Controls.Add(_results);
        // Przyciski gałęzi szeregowej.
        AddButtons(seriesButtons, CircuitArm.Series);
        // Przyciski gałęzi poprzecznej.
        AddButtons(shuntButtons, CircuitArm.Shunt);
        // Paleta.
        Palette = palette;
        // Motyw.
        Theme.Apply(this, palette);
    }

    /// <summary>The colours of the window.</summary>
    // Paleta.
    public ThemePalette Palette { get; }

    /// <summary>The text of the series arm.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (gałąź szeregowa).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string SeriesArm
    {
        // Odczyt.
        get => seriesTextBox.Text;
        // Zapis.
        set => seriesTextBox.Text = value;
    }

    /// <summary>The text of the shunt arm.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (gałąź poprzeczna).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string ShuntArm
    {
        // Odczyt.
        get => shuntTextBox.Text;
        // Zapis.
        set => shuntTextBox.Text = value;
    }

    /// <summary>The lines with the values of the elements.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (wartości).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Values
    {
        // Odczyt.
        get => valuesTextBox.Text;
        // Zapis.
        set => valuesTextBox.Text = value;
    }

    /// <summary>The buttons that add an element to the series arm, in the order R+, L+, C+, R||, L||, C||.</summary>
    // Atrybut: projektant tego nie pokazuje (przyciski szeregowe).
    [Browsable(false)]
    public IReadOnlyList<Button> SeriesArmButtons => [.. seriesButtons.Controls.OfType<Button>()];

    /// <summary>The buttons that add an element to the shunt arm, in the same order.</summary>
    // Atrybut: projektant tego nie pokazuje (przyciski poprzeczne).
    [Browsable(false)]
    public IReadOnlyList<Button> ShuntArmButtons => [.. shuntButtons.Controls.OfType<Button>()];

    /// <summary>The „Rozwiąż” button.</summary>
    // Atrybut: projektant tego nie pokazuje (przycisk).
    [Browsable(false)]
    public Button SolveButton => solveButton;

    /// <summary>The result of the last solving, or null before it.</summary>
    // Atrybut: projektant tego nie pokazuje (ostatni wynik).
    [Browsable(false)]
    public TaskResult? LastResult { get; private set; }

    /// <summary>Every text shown in the results (for tests and screen readers).</summary>
    // Atrybut: projektant tego nie pokazuje (teksty wyników).
    [Browsable(false)]
    public IEnumerable<string> Texts => Descendants(_results).Select(control => control switch
    {
        MathView { Node: { } node } => BlokLab.Algebra.Display.TextFormatter.Format(node),
        _ => control.Text,
    }).Where(text => !string.IsNullOrEmpty(text));

    /// <summary>Appends an element of <paramref name="kind"/> (R, L or C) to an arm under the next free name and gives it the value 1.</summary>
    /// <returns>The name given to the element.</returns>
    // Dodaje element do gałęzi; zwraca jego nazwę.
    public string AddElement(CircuitArm arm, char kind, bool parallel)
    {
        // Zły rodzaj…
        if (kind is not ('R' or 'L' or 'C'))
        {
            // …błąd programu.
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Rodzaj elementu to R, L albo C.");
        }

        // Następny wolny numer.
        int number = NamePattern.Matches(SeriesArm + " " + ShuntArm + " " + Values)
            .Where(match => match.Value[0] == kind)
            .Select(match => int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture))
            .DefaultIfEmpty(0)
            .Max() + 1;
        // Nazwa.
        string name = $"{kind}{number}";
        // Pole gałęzi.
        TextBox box = arm == CircuitArm.Series ? seriesTextBox : shuntTextBox;
        // Dopisujemy szeregowo albo równolegle.
        box.Text = string.IsNullOrWhiteSpace(box.Text) ? name : box.Text.TrimEnd() + (parallel ? " || " : " + ") + name;
        // Wartość domyślna 1.
        valuesTextBox.Text = (valuesTextBox.Text.TrimEnd() + Environment.NewLine + $"{name} = 1").TrimStart();
        // Nazwa.
        return name;
    }

    /// <summary>Solves the circuit of the boxes and shows the solution or the Polish message (what „Rozwiąż” does).</summary>
    /// <returns>True when the circuit was solved.</returns>
    // Rozwiązuje obwód.
    public bool Solve()
    {
        // Tekst zadania.
        string text = $"szeregowo: {SeriesArm}\npoprzecznie: {ShuntArm}\n{Values.Replace("\r\n", "\n", StringComparison.Ordinal)}";
        // Rozwiązanie.
        TaskResult result = new CircuitTaskType().Solve(text);
        // Zapamiętujemy.
        LastResult = result;
        // Treść.
        var content = new StackPanel { AccessibleName = Ui.CircuitsHeading, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(3))) };
        // Błąd…
        if (!result.Succeeded)
        {
            // …nagłówek…
            content.Controls.Add(new WrapLabel(Ui.TasksErrorsTitle) { Tag = "problem", AccessibleRole = AccessibleRole.Alert, Font = new Font(Theme.UiFontFamily, 10F, FontStyle.Bold) });
            // …dla każdego błędu…
            foreach (string error in result.Errors)
            {
                // …tekst.
                content.Controls.Add(new WrapLabel("• " + error) { Tag = "problem" });
            }
        }
        // Inaczej…
        else
        {
            // …dla każdego rozwiązania…
            foreach (Solution solution in result.Solutions)
            {
                // …dodajemy.
                SolutionContent.Add(content, solution, WindowsClipboard.SetText, null);
            }
        }

        // Pokazujemy.
        Show(content);
        // Czy się udało.
        return result.Succeeded;
    }

    // Po utworzeniu uchwytu okna…
    protected override void OnHandleCreated(EventArgs e)
    {
        // …metoda bazowa…
        base.OnHandleCreated(e);
        // …motyw.
        Theme.Apply(this, Palette);
    }

    // Zmiana rozmiaru…
    protected override void OnResize(EventArgs e)
    {
        // …metoda bazowa…
        base.OnResize(e);
        // …układ.
        Arrange();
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

    // Klik „Rozwiąż”.
    private void solveButton_Click(object? sender, EventArgs e) => Solve();

    // Dodaje przyciski R, L, C (szeregowo i równolegle).
    private void AddButtons(FlowLayoutPanel panel, CircuitArm arm)
    {
        // Szeregowo i równolegle…
        foreach (bool parallel in new[] { false, true })
        {
            // …dla R, L, C…
            foreach (char kind in "RLC")
            {
                // …nazwa…
                string label = string.Format(System.Globalization.CultureInfo.CurrentCulture, parallel ? Ui.CircuitsAddParallel : Ui.CircuitsAddSeries, kind);
                // …przycisk…
                var button = new Button { Text = (parallel ? "|| " : "+ ") + kind, AccessibleName = label, Size = new Size(64, 34), UseVisualStyleBackColor = true };
                // …klik dodaje…
                button.Click += (_, _) => AddElement(arm, kind, parallel);
                // …do panelu.
                panel.Controls.Add(button);
            }
        }
    }

    // Pokazuje nowe wyniki.
    private void Show(StackPanel content)
    {
        // Stare.
        StackPanel old = _results;
        // Nowe.
        _results = content;
        // Wstrzymujemy układ.
        resultsPanel.SuspendLayout();
        // Dodajemy nowe.
        resultsPanel.Controls.Add(content);
        // Usuwamy stare.
        resultsPanel.Controls.Remove(old);
        // Zwalniamy.
        old.Dispose();
        // Kolory.
        SolutionPanel.Style(content, Palette);
        // Układ.
        Arrange();
        // Wznawiamy.
        resultsPanel.ResumeLayout();
    }

    // Układa wyniki.
    private void Arrange()
    {
        // Szerokość.
        int width = Math.Max(1, resultsPanel.ClientSize.Width);
        // Układamy.
        _results.Arrange(width);
        // Wyższe niż panel…
        if (_results.Height > resultsPanel.ClientSize.Height && _results.Width <= width)
        {
            // …węższe o pasek przewijania.
            _results.Arrange(Math.Max(1, width - SystemInformation.VerticalScrollBarWidth));
        }

        // Położenie z przewinięciem.
        _results.Location = new Point(resultsPanel.AutoScrollPosition.X, resultsPanel.AutoScrollPosition.Y);
    }

    // Wszystkie kontrolki potomne.
    private static IEnumerable<Control> Descendants(Control root)
    {
        // Dla każdego dziecka…
        foreach (Control child in root.Controls)
        {
            // …zwracamy…
            yield return child;
            // …dla każdego potomka…
            foreach (Control nested in Descendants(child))
            {
                // …zwracamy.
                yield return nested;
            }
        }
    }
}
