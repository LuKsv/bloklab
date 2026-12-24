// Biblioteka z atrybutami dla projektanta; potem przestrzenie nazw projektu.
using System.ComponentModel;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams.Checking;
using BlokLab.Engine.Diagrams.Generator;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw okien zadań.
namespace BlokLab.WinForms.Pages;

/// <summary>
/// The „Ćwiczenia” window: the student draws a task of the chosen level (<see cref="PracticeSession"/>), types the transfer function Y/U,
/// gets a verdict in Polish, and may look at the key step by step (then the task does not score). It shows how many tasks were solved.
/// </summary>
// Okno ćwiczeń (losowe schematy do rozwiązania); klasa częściowa, dziedziczy po Form.
public sealed partial class PracticeForm : Form
{
    // Panel wyników.
    private StackPanel _results = new();
    // Rysunek zadania.
    private DiagramCanvas? _canvas;

    /// <summary>A window in <paramref name="palette"/> with a session starting at <paramref name="startSeed"/>.</summary>
    // Konstruktor.
    public PracticeForm(ThemePalette palette, int startSeed = 1)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Sesja ćwiczeń z ziarnem.
        Session = new PracticeSession(ProblemLevel.Easy, startSeed);
        // Czcionka okna.
        Font = new Font(Theme.UiFontFamily, 9F);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Ikona.
        Icon = AppIcon.Load();
        // Czcionka nagłówka.
        headingLabel.Font = new Font(Theme.UiFontFamily, 16F, FontStyle.Bold);
        // Czcionka odpowiedzi.
        answerTextBox.Font = new Font(Theme.CodeFontFamily, 10F);
        // Rozmiar etykiety poziomu.
        levelLabel.Size = new Size(levelLabel.PreferredWidth, levelComboBox.Height);
        // Margines jak listy.
        levelLabel.Margin = levelComboBox.Margin;
        // Czcionka podpowiedzi.
        emptyLabel.Font = new Font(Theme.UiFontFamily, 11F);
        // Wyniki.
        resultsPanel.Controls.Add(_results);
        // Poziom łatwy.
        levelComboBox.SelectedIndex = 0;
        // Zmiana poziomu.
        levelComboBox.SelectedIndexChanged += (_, _) => Session.Level = Level;
        // Paleta.
        Palette = palette;
        // Wynik punktowy.
        UpdateScore();
        // Motyw.
        Theme.Apply(this, palette);
    }

    /// <summary>The colours of the window.</summary>
    // Paleta.
    public ThemePalette Palette { get; }

    /// <summary>The session with the counters.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (sesja).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public PracticeSession Session { get; }

    /// <summary>The level chosen in the list.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (poziom).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ProblemLevel Level
    {
        // Odczyt.
        get => (ProblemLevel)Math.Max(0, levelComboBox.SelectedIndex);
        // Zapis.
        set => levelComboBox.SelectedIndex = (int)value;
    }

    /// <summary>The answer typed in the box.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (odpowiedź).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Answer
    {
        // Odczyt.
        get => answerTextBox.Text;
        // Zapis.
        set => answerTextBox.Text = value;
    }

    /// <summary>The „Nowe zadanie” button.</summary>
    // Atrybut: projektant tego nie pokazuje (przycisk „Nowe”).
    [Browsable(false)]
    public Button NewButton => newButton;

    /// <summary>The „Sprawdź” button.</summary>
    // Atrybut: projektant tego nie pokazuje (przycisk „Sprawdź”).
    [Browsable(false)]
    public Button CheckButton => checkButton;

    /// <summary>The „Pokaż klucz” button.</summary>
    // Atrybut: projektant tego nie pokazuje (przycisk „Klucz”).
    [Browsable(false)]
    public Button KeyButton => keyButton;

    /// <summary>The canvas with the diagram of the task (null before the first task).</summary>
    // Atrybut: projektant tego nie pokazuje (rysunek).
    [Browsable(false)]
    public DiagramCanvas? Picture => _canvas;

    /// <summary>The line with the verdict (empty before the first answer).</summary>
    // Atrybut: projektant tego nie pokazuje (werdykt).
    [Browsable(false)]
    public string Verdict => verdictLabel.Text;

    /// <summary>The line with the score, for example „Poprawne: 1 z 3”.</summary>
    // Atrybut: projektant tego nie pokazuje (wynik).
    [Browsable(false)]
    public string Score => scoreLabel.Text;

    /// <summary>Every text shown in the key (for tests and screen readers).</summary>
    // Atrybut: projektant tego nie pokazuje (teksty wyników).
    [Browsable(false)]
    public IEnumerable<string> Texts => Descendants(_results).Select(control => control switch
    {
        MathView { Node: { } node } => BlokLab.Algebra.Display.TextFormatter.Format(node),
        _ => control.Text,
    }).Where(text => !string.IsNullOrEmpty(text));

    /// <summary>The hint shown in the picture area before the first task.</summary>
    // Podpowiedź na pustym oknie.
    internal Label EmptyHint => emptyLabel;

    /// <summary>The label of the level list.</summary>
    // Etykieta poziomu.
    internal Label LevelLabel => levelLabel;

    /// <summary>The list of levels.</summary>
    // Lista poziomów.
    internal ComboBox LevelList => levelComboBox;

    /// <summary>Draws the next task of the chosen level (what „Nowe zadanie” does).</summary>
    // Nowe zadanie.
    public void NewProblem()
    {
        // Poziom.
        Session.Level = Level;
        // Losujemy.
        GeneratedProblem problem = Session.NewProblem();
        // Stan rysunku.
        var state = new EditorState(Ui.EditorTexts);
        // Wczytujemy.
        state.Load(problem.Diagram, Ui.PracticePictureLabel);
        // Stary rysunek.
        DiagramCanvas? old = _canvas;
        // Nowy.
        _canvas = new DiagramCanvas(state) { ReadOnly = true, Dock = DockStyle.Fill, AccessibleName = Ui.PracticePictureLabel };
        // Motyw.
        _canvas.ApplyTheme(Palette);
        // Dodajemy.
        picturePanel.Controls.Add(_canvas);
        // Bez podpowiedzi.
        emptyLabel.Visible = false;
        // Był stary…
        if (old is not null)
        {
            // …usuwamy…
            picturePanel.Controls.Remove(old);
            // …zwalniamy.
            old.Dispose();
        }

        // Czyścimy odpowiedź.
        answerTextBox.Clear();
        // Bez werdyktu.
        verdictLabel.Text = string.Empty;
        // Puste wyniki.
        Show(new StackPanel());
        // Wynik punktowy.
        UpdateScore();
    }

    // Worksheets take seeds far from the ones of the session, so a printed task is not the one on the screen.
    private const int WorksheetSeeds = 100_000;
    // Licznik kart pracy.
    private int _worksheets;

    /// <summary>The „Arkusz do druku” button.</summary>
    // Przycisk karty pracy.
    public Button WorksheetButton => worksheetButton;

    /// <summary>The worksheet of the chosen level (GEN-003): <see cref="Ui.WorksheetTasks"/> new tasks (another set on every call), then the key on a new page.</summary>
    // Karta pracy do druku.
    public Printing.SolutionPrintDocument Worksheet()
    {
        // Losujemy zadania.
        var problems = Printing.WorksheetPrintModel.Draw(Level, Ui.WorksheetTasks, WorksheetSeeds + (_worksheets++ * Printing.WorksheetPrintModel.MaximumTasks));
        // Dokument.
        return new Printing.SolutionPrintDocument(Printing.WorksheetPrintModel.Build(problems), Ui.WorksheetDocumentName);
    }

    /// <summary>Checks the typed answer (what „Sprawdź” does) and shows the verdict.</summary>
    /// <returns>The verdict, or null when there is no task yet.</returns>
    // Sprawdza odpowiedź.
    public AnswerCheck? CheckAnswer()
    {
        // Brak zadania…
        if (Session.Current is null)
        {
            // …komunikat…
            verdictLabel.Text = Ui.PracticeNoTask;
            // …null.
            return null;
        }

        // Czy pokazano klucz.
        bool keyShown = Session.KeyShown;
        // Sprawdzamy.
        AnswerCheck check = Session.Submit(Answer);
        // Werdykt.
        verdictLabel.Text = check.IsCorrect
            ? (keyShown ? Ui.PracticeCorrectKeyShown : Ui.PracticeCorrect)
            : check.Message + (check.Hint is null ? string.Empty : " " + check.Hint);
        // Wynik punktowy.
        UpdateScore();
        // Wynik.
        return check;
    }

    /// <summary>Shows the key step by step (what „Pokaż klucz” does); the task will not score.</summary>
    // Pokazuje klucz.
    public void ShowKey()
    {
        // Brak zadania…
        if (Session.Current is null)
        {
            // …komunikat…
            verdictLabel.Text = Ui.PracticeNoTask;
            // …koniec.
            return;
        }

        // Klucz.
        GeneratedProblem problem = Session.ShowKey();
        // Treść.
        var content = new StackPanel { AccessibleName = Ui.PracticeKeyTitle, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(3))) };
        // Rozwiązanie przez redukcję.
        Solution solution = ReductionSolution.Build(problem.Diagram, problem.InputName, problem.OutputName);
        // Dodajemy.
        SolutionContent.Add(content, solution, WindowsClipboard.SetText, null);
        // Pokazujemy.
        Show(content);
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

    // Klik „Nowe”.
    private void newButton_Click(object? sender, EventArgs e) => NewProblem();

    // Klik „Karta pracy”.
    private void worksheetButton_Click(object? sender, EventArgs e)
    {
        // Dokument.
        using Printing.SolutionPrintDocument document = Worksheet();
        // Podgląd wydruku.
        using var preview = new PrintPreviewDialog { Document = document, UseAntiAlias = true, Width = 900, Height = 1000 };
        // Pokazujemy.
        _ = preview.ShowDialog(this);
    }

    // Klik „Sprawdź”.
    private void checkButton_Click(object? sender, EventArgs e) => CheckAnswer();

    // Klik „Klucz”.
    private void keyButton_Click(object? sender, EventArgs e) => ShowKey();

    // Wynik punktowy.
    private void UpdateScore() => scoreLabel.Text = string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.PracticeScore, Session.Correct, Session.Asked);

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
