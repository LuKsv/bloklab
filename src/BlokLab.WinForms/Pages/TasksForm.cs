// Biblioteka z atrybutami dla projektanta; potem przestrzenie nazw projektu.
using System.ComponentModel;
using BlokLab.Engine.Solutions;
using BlokLab.Engine.Tasks;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw okien zadań.
namespace BlokLab.WinForms.Pages;

/// <summary>
/// The „Zadania” window: tiles of the task types from <see cref="TaskTypeRegistry"/> (the last used one first), the box for the
/// data of the task, „Rozwiąż” and the solution step by step. A mistake in the data is shown in Polish, never as an exception.
/// </summary>
// Okno zadań (różne typy przez interfejs ITaskType); klasa częściowa, dziedziczy po Form.
public sealed partial class TasksForm : Form
{
    // Rejestr typów zadań.
    private readonly TaskTypeRegistry _registry;
    // Kafelki.
    private readonly List<TileButton> _tiles = [];
    // Panel wyników.
    private StackPanel _results = new();
    // Wybrany typ.
    private ITaskType _selected;

    /// <summary>The identifier of the type used last in this run of the program (null before the first use).</summary>
    // Ostatnio użyty typ.
    public static string? RecentTypeId { get; private set; }

    /// <summary>A window in <paramref name="palette"/> with the types of <paramref name="registry"/> (the default registry when null).</summary>
    // Konstruktor.
    public TasksForm(ThemePalette palette, TaskTypeRegistry? registry = null)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Rejestr (domyślny, gdy brak).
        _registry = registry ?? TaskTypeRegistry.Default;
        // Czcionka okna.
        Font = new Font(Theme.UiFontFamily, 9F);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Ikona.
        Icon = AppIcon.Load();
        // Czcionka nagłówka.
        headingLabel.Font = new Font(Theme.UiFontFamily, 16F, FontStyle.Bold);
        // Czcionka pola.
        inputTextBox.Font = new Font(Theme.CodeFontFamily, 10F);
        // Wyniki.
        resultsPanel.Controls.Add(_results);
        // Dla każdego typu…
        foreach (ITaskType type in Ordered())
        {
            // …kafelek…
            var tile = new TileButton
            {
                // …nazwa…
                Text = type.Name,
                // …nazwa dla czytników ekranu…
                AccessibleName = type.Name,
                // …typ…
                Tag = type,
                // …rozmiar…
                Size = new Size(150, 52),
                // …margines…
                Margin = new Padding(0, 0, 8, 8),
                // …płaski…
                FlatStyle = FlatStyle.Flat,
                // …styl systemu…
                UseVisualStyleBackColor = true,
            };
            // …klik wybiera…
            tile.Click += (_, _) => Select(type);
            // …dodajemy…
            tilesPanel.Controls.Add(tile);
            // …zapamiętujemy.
            _tiles.Add(tile);
        }

        // Paleta.
        Palette = palette;
        // Pierwszy typ.
        _selected = Ordered().First();
        // Wybieramy.
        Select(_selected);
        // Motyw.
        Theme.Apply(this, palette);
    }

    /// <summary>The colours of the window.</summary>
    // Paleta.
    public ThemePalette Palette { get; }

    /// <summary>The chosen type.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (wybrany typ).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ITaskType SelectedType => _selected;

    /// <summary>The box of the data of the task.</summary>
    // Pole danych (do testów).
    internal TextBox InputBox => inputTextBox;

    /// <summary>The data of the task typed in the box.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (dane).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Input
    {
        // Odczyt.
        get => inputTextBox.Text;
        // Zapis.
        set => inputTextBox.Text = value;
    }

    /// <summary>The tiles in the order shown.</summary>
    // Atrybut: projektant tego nie pokazuje (kafelki).
    [Browsable(false)]
    public IReadOnlyList<TileButton> Tiles => _tiles;

    /// <summary>The „Rozwiąż” button.</summary>
    // Atrybut: projektant tego nie pokazuje (przycisk „Rozwiąż”).
    [Browsable(false)]
    public Button SolveButton => solveButton;

    /// <summary>The „Wstaw przykład” button.</summary>
    // Atrybut: projektant tego nie pokazuje (przycisk „Przykład”).
    [Browsable(false)]
    public Button ExampleButton => exampleButton;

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

    /// <summary>Chooses a type: shows its description and puts its example into the box when the box is empty or holds another type's example.</summary>
    // Wybiera typ zadania.
    public void Select(ITaskType type)
    {
        // Typ nie może być null.
        ArgumentNullException.ThrowIfNull(type);
        // Pole puste albo z przykładem: można zastąpić.
        bool replaceable = string.IsNullOrWhiteSpace(inputTextBox.Text) || _registry.Types.Any(other => Normalize(other.Example) == Normalize(inputTextBox.Text));
        // Zapamiętujemy.
        _selected = type;
        // Opis.
        descriptionLabel.Text = type.Description;
        // Dla każdego kafelka…
        foreach (TileButton tile in _tiles)
        {
            // …wybrany…
            bool chosen = ReferenceEquals(tile.Tag, type);
            // …pogrubiony…
            tile.Font = new Font(Font, chosen ? FontStyle.Bold : FontStyle.Regular);
            // …opis dla czytników ekranu.
            tile.AccessibleDescription = chosen ? "wybrany" : null;
        }

        // Można zastąpić…
        if (replaceable)
        {
            // …wpisujemy przykład.
            inputTextBox.Text = type.Example.Replace("\n", Environment.NewLine, StringComparison.Ordinal);
        }
    }

    /// <summary>Chooses <paramref name="type"/>, puts <paramref name="input"/> into the box and solves it (the „Zbadaj stabilność” button of the solution panel).</summary>
    /// <returns>True when the task was solved.</returns>
    // Rozwiązuje zadanie danego typu.
    public bool Study(ITaskType type, string input)
    {
        // Typ nie może być null.
        ArgumentNullException.ThrowIfNull(type);
        // Dane nie mogą być null.
        ArgumentNullException.ThrowIfNull(input);
        // Wybieramy.
        Select(type);
        // Dane.
        Input = input;
        // Rozwiązujemy.
        return Solve();
    }

    /// <summary>Solves the data of the box with the chosen type and shows the solutions or the errors (what „Rozwiąż” does).</summary>
    /// <returns>True when the task was solved.</returns>
    // Rozwiązuje zadanie (polimorfizm: każdy typ rozwiązuje po swojemu).
    public bool Solve()
    {
        // Ostatnio użyty.
        RecentTypeId = _selected.Id;
        // Rozwiązanie.
        TaskResult result = _selected.Solve(Input.Replace("\r\n", "\n", StringComparison.Ordinal));
        // Zapamiętujemy.
        LastResult = result;
        // Treść.
        var content = new StackPanel { AccessibleName = Ui.TasksHeading, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(3))) };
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

    // Klik „Przykład”.
    private void exampleButton_Click(object? sender, EventArgs e) =>
        inputTextBox.Text = _selected.Example.Replace("\n", Environment.NewLine, StringComparison.Ordinal);

    // Typy: ostatnio użyty pierwszy.
    private IEnumerable<ITaskType> Ordered() =>
        _registry.Types.OrderBy(type => type.Id == RecentTypeId ? 0 : 1);

    // Tekst bez różnic końców linii.
    private static string Normalize(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();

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
