// Biblioteki: kolekcje niezmienne, atrybuty projektanta, kultura; potem przestrzenie nazw projektu i zdarzenia systemu.
using System.Collections.Immutable;
using System.ComponentModel;
using System.Globalization;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Editing.Equations;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Theming;
using Microsoft.Win32;

// Przestrzeń nazw okna Laplace’a.
namespace BlokLab.WinForms.Laplace;

/// <summary>
/// The window of the section „Transformata Laplace’a”: the user types a linear differential equation of any order, fills
/// in the initial conditions (one field per order, made from the equation as it is typed) and presses Enter; the solution
/// appears on the right step by step as in the classes (<see cref="OdeExplainer"/>). The toolbox above the equation inserts
/// fractions, powers, functions and derivatives like the equation editor of Word; the preview shows how the program reads
/// the equation and which letter is the unknown and which are parameters. The menu „Przykłady” holds the tasks of the set.
/// Built in the Visual Studio form designer (<c>LaplaceForm.Designer.cs</c>); this file holds the behaviour.
/// </summary>
// Okno działu Laplace’a (równania różniczkowe); klasa częściowa, dziedziczy po SectionShell i realizuje ISettingsHost.
public partial class LaplaceForm : SectionShell, Settings.ISettingsHost
{
    // Pola warunków początkowych.
    private readonly List<EquationEditor> _conditionBoxes = [];
    // Magazyn ustawień okna.
    private readonly Settings.LaplaceWindowSettingsStore? _settings;

    /// <summary>The narrowest the task part and the solution part may be (at 96 DPI).</summary>
    // Najmniejsza szerokość każdej części.
    public const int MinimumPartWidth = 360;
    // Panel kroków.
    private StackPanel _results = new();
    // Bieżące zadanie.
    private OdeTask? _task;

    // Odczytana funkcja F(s) zadania „znajdź oryginał” (albo brak).
    private SFunctionTask? _original;
    // Niewiadoma, dla której są pola warunków.
    private string _conditionsUnknown = "";
    // Niewiadoma.
    private string _unknown = "x";
    // Wybrany tryb motywu.
    private ThemeMode? _themeChoice;

    /// <summary>The place for the cursor (and for the selected text) in a template of the toolbox.</summary>
    // Znak pustego miejsca w szablonie.
    public const char Slot = '▯';

    /// <summary>A window in the colours of the system theme (also what the designer creates).</summary>
    // Konstruktor bez parametrów (dla projektanta).
    public LaplaceForm()
        : this(Theme.SystemPrefersDark() ? Theme.Dark : Theme.Light)
    {
    }

    /// <summary>A window in <paramref name="palette"/>.</summary>
    // Konstruktor z paletą.
    public LaplaceForm(ThemePalette palette)
        : this(palette, null)
    {
    }

    /// <summary>A window in <paramref name="palette"/> that remembers its place, size and parts in <paramref name="settings"/>.</summary>
    // Konstruktor z ustawieniami.
    public LaplaceForm(ThemePalette palette, Settings.LaplaceWindowSettingsStore? settings)
        : this(palette, settings, null)
    {
    }

    /// <summary>
    /// A window like <see cref="LaplaceForm(ThemePalette, Settings.LaplaceWindowSettingsStore?)"/> whose preview waits
    /// <see cref="PreviewDelayMilliseconds"/> after the last key by <paramref name="previewTimer"/> (a Windows Forms timer when null).
    /// </summary>
    // Główny konstruktor (zegar podglądu do testów).
    public LaplaceForm(ThemePalette palette, Settings.LaplaceWindowSettingsStore? settings, IUiTimer? previewTimer)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Odświeżanie podglądu z opóźnieniem po klawiszu.
        _previewRefresh = new DelayedRefresh(PreviewDelayMilliseconds, RefreshEquation, previewTimer ?? new FormsUiTimer());
        // Ustawienia.
        _settings = settings;
        // Kontrolki z projektanta.
        InitializeComponent();
        // Paleta.
        Palette = palette;
        // Ikona.
        Icon = AppIcon.Load();
        // Bez podglądu na starcie.
        previewView.Visible = previewLabel.Visible = false;
        // A formula view names itself after its formula; without one it keeps the name of the bar.
        resultView.AccessibleName = Ui.LaplaceResultBar;
        // Menu liter greckich.
        GreekMenu = BuildGreekMenu();
        // Grupy przykładów z plików wzorcowych (LDZ-016).
        FillExampleGroups();
        // Motyw.
        ApplyTheme();
        // Fokus w edytorze.
        ActiveControl = equationEditor;
        // Zmiana ustawień systemu.
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        // Stan przycisku „Rozwiąż”.
        UpdateSolveState();
        // Napis przełącznika szczegółowości.
        ShowDetail();
        // Zaznaczenia postaci wyniku.
        ShowResultForm();
        // Zmiana rozmiaru: dopasowanie tekstów.
        canvasArea.Resize += (_, _) => FitTexts();
        // Dopasowanie.
        FitTexts();
    }

    /// <summary>The letters of the button „α β …”, in its list.</summary>
    // Dodatkowe litery greckie.
    public static IReadOnlyList<char> MoreGreekLetters { get; } = ['ζ', 'β', 'γ', 'δ', 'λ', 'μ', 'φ', 'σ', 'ψ', 'Ω'];

    /// <summary>The list of the button „α β …”: one item for each of <see cref="MoreGreekLetters"/>.</summary>
    // Atrybut: projektant tego nie pokazuje (menu liter).
    [Browsable(false)]
    public ContextMenuStrip GreekMenu { get; }

    /// <summary>The examples of the menu „Przykłady”: the item and the task it puts into the window.</summary>
    // Atrybut: projektant tego nie pokazuje (przykłady: pozycja menu i zadanie).
    [Browsable(false)]
    public IReadOnlyList<(ToolStripMenuItem Item, string Task)> Examples =>
    [
        (example3MenuItem, Ui.LaplaceExample3Task),
        (example4MenuItem, Ui.LaplaceExample4Task),
        (example5MenuItem, Ui.LaplaceExample5Task),
        (example6MenuItem, Ui.LaplaceExample6Task),
        (exampleForcedMenuItem, Ui.LaplaceExampleForcedTask),
        (exampleThirdMenuItem, Ui.LaplaceExampleThirdTask),
        (exampleRlMenuItem, Ui.LaplaceExampleRlTask),
        (exampleOscillatorMenuItem, Ui.LaplaceExampleOscillatorTask),
        (exampleInertiaMenuItem, Ui.LaplaceExampleInertiaTask),
    ];

    /// <summary>The buttons of the toolbox with what they insert (<see cref="Slot"/> marks the cursor; derivatives use the current unknown).</summary>
    // Atrybut: projektant tego nie pokazuje (narzędzia: przycisk i szablon).
    [Browsable(false)]
    public IReadOnlyList<(Button Button, string Template)> Tools =>
    [
        (fractionButton, "(▯)/(▯)"),
        (powerButton, "^(▯)"),
        (expButton, "e^(▯)"),
        (sinButton, "sin(▯)"),
        (cosButton, "cos(▯)"),
        (sinhButton, "sinh(▯)"),
        (coshButton, "cosh(▯)"),
        (parenthesesButton, "(▯)"),
        (stepButton, "1(t)"),
        (derivativeButton, "d/dt(▯)"),
        (deltaButton, "δ(t)"),
        (timeButton, "t"),
        (sButton, "s"),
        (zeroPlusButton, "0⁺"),
        (sqrtButton, "sqrt(▯)"),
        (firstButton, _unknown + "'"),
        (secondButton, _unknown + "''"),
        (thirdButton, _unknown + "'''"),
        (functionButton, _unknown + "(t)"),
        (omegaButton, "ω"),
        (alphaButton, "α"),
        (tauButton, "τ"),
    ];

    /// <summary>The line under the preview: the unknown and the parameters (empty while the equation is not read).</summary>
    // Atrybut: projektant tego nie pokazuje (zmienne).
    [Browsable(false)]
    public string Variables { get; private set; } = "";

    /// <summary>The colours of the window.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (paleta).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ThemePalette Palette { get; private set; }

    /// <summary>The equation as typed.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (tekst równania).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string EquationText
    {
        // Odczyt.
        get => equationEditor.Text;
        // Zapis…
        set
        {
            // …tekst…
            equationEditor.Text = value;
            // …warunki do pól.
            MoveConditionsToFields();
        }
    }

    /// <summary>The share of the task part in thousandths of the width of both parts.</summary>
    // Atrybut: projektant tego nie pokazuje (udział lewej części).
    [Browsable(false)]
    public int LeftShare
    {
        // Odczyt…
        get
        {
            // …szerokość obu części…
            int both = workspace.Width - workspace.SplitterWidth;
            // …udział w tysięcznych.
            return both <= 0 ? 0 : (int)Math.Round(workspace.SplitterDistance * 1000.0 / both);
        }
    }

    /// <summary>The width of the task part in pixels.</summary>
    // Atrybut: projektant tego nie pokazuje (szerokość lewej).
    [Browsable(false)]
    public int LeftWidth => workspace.SplitterDistance;

    /// <summary>The width of the solution part in pixels.</summary>
    // Atrybut: projektant tego nie pokazuje (szerokość prawej).
    [Browsable(false)]
    public int RightWidth => workspace.Width - workspace.SplitterDistance - workspace.SplitterWidth;

    /// <summary>Puts the splitter at <paramref name="share"/> thousandths of the width, keeping both parts at least <see cref="MinimumPartWidth"/> wide.</summary>
    // Ustawia udział lewej części.
    public void SetLeftShare(int share)
    {
        // Szerokość obu.
        int both = workspace.Width - workspace.SplitterWidth;
        // Najmniejsza szerokość.
        int minimum = LogicalToDeviceUnits(MinimumPartWidth);
        // Żądana.
        int wanted = (int)Math.Round(both * Math.Clamp(share, 0, 1000) / 1000.0);
        // W granicach.
        workspace.SplitterDistance = Math.Max(minimum, Math.Min(wanted, both - minimum));
    }

    /// <summary>What the window would remember now.</summary>
    // Bieżące ustawienia okna.
    public Settings.LaplaceWindowSettings CurrentSettings()
    {
        // Położenie (przy maksymalizacji: zwykłe).
        Rectangle bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        // Rekord ustawień.
        return new Settings.LaplaceWindowSettings(bounds.Left, bounds.Top, bounds.Width, bounds.Height, WindowState == FormWindowState.Maximized, LeftShare, Detail, Notebook, TheoryIntroShown, TheoryIntroLevel);
    }

    /// <summary>Puts the window as <paramref name="saved"/> says; a position off every screen is ignored.</summary>
    // Przywraca ustawienia.
    public void Restore(Settings.LaplaceWindowSettings saved)
    {
        // Ustawienia nie mogą być null.
        ArgumentNullException.ThrowIfNull(saved);
        // Położenie.
        var bounds = new Rectangle(saved.Left, saved.Top, saved.Width, saved.Height);
        // Poprawny rozmiar i na ekranie…
        if (bounds.Width >= MinimumSize.Width && bounds.Height >= MinimumSize.Height
            && Screen.AllScreens.Any(screen => screen.WorkingArea.IntersectsWith(bounds)))
        {
            // …ręczne położenie…
            StartPosition = FormStartPosition.Manual;
            // …ustawiamy.
            Bounds = bounds;
        }

        // Zmaksymalizowane…
        if (saved.Maximized)
        {
            // …maksymalizujemy.
            WindowState = FormWindowState.Maximized;
        }

        // Szczegółowość kroków.
        Detail = saved.Detail;
        // Widok „Zeszyt” albo karty kroków.
        Notebook = saved.Notebook;
        // Wstęp teoretyczny i jego poziom.
        (TheoryIntroLevel, TheoryIntroShown) = (saved.TheoryLevel, saved.TheoryIntro);
        // Zapisany udział…
        if (saved.LeftShare > 0)
        {
            // …ustawiamy.
            SetLeftShare(saved.LeftShare);
        }
    }

    // Wczytanie okna.
    protected override void OnLoad(EventArgs e)
    {
        // Metoda bazowa.
        base.OnLoad(e);
        // Najmniejsza szerokość.
        int minimum = LogicalToDeviceUnits(MinimumPartWidth);
        // Lewa część.
        workspace.Panel1MinSize = minimum;
        // Prawa część.
        workspace.Panel2MinSize = minimum;
        // Zapisane ustawienia…
        if (_settings?.Load() is { } saved)
        {
            // …przywracamy.
            Restore(saved);
        }
    }

    // Przed zamknięciem…
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // …niezapisane zadania: pytanie (Anuluj zostawia okno)…
        e.Cancel = e.Cancel || !ConfirmDiscard();
        // …metoda bazowa…
        base.OnFormClosing(e);
        // …nie anulowano…
        if (!e.Cancel)
        {
            // …okno zamknięte poprawnie: kopia niepotrzebna…
            _autosave?.Clear();
            // …zapisujemy ustawienia.
            _settings?.Save(CurrentSettings());
        }
    }

    /// <summary>True when the heading „Podgląd …” is shown (only together with a preview).</summary>
    // Atrybut: projektant tego nie pokazuje (nagłówek podglądu).
    [Browsable(false)]
    public bool PreviewHeadingShown => previewLabel.Visible;

    /// <summary>The headings and the descriptions of the left part that are shown (they start at one left edge).</summary>
    // Atrybut: projektant tego nie pokazuje (teksty lewej części).
    [Browsable(false)]
    public IEnumerable<Control> LeftTexts => new Control[] { equationLabel, syntaxLabel, previewLabel, variablesLabel, problemLabel, conditionsLabel, conditionsEmptyLabel }.Where(control => control.Visible);

    /// <summary>The button „Rozwiąż (Enter)” at the bottom of the left part (it stays there while the part scrolls).</summary>
    // Atrybut: projektant tego nie pokazuje (przycisk „Rozwiąż”).
    [Browsable(false)]
    public Button SolveButton => solveActionButton;

    /// <summary>The left part with the equation and the conditions; it scrolls when they do not fit.</summary>
    // Atrybut: projektant tego nie pokazuje (obszar zadania).
    [Browsable(false)]
    public Panel TaskArea => canvasArea;

    /// <summary>The field of the equation (drawn like on paper, with fractions and exponents).</summary>
    // Atrybut: projektant tego nie pokazuje (edytor równania).
    [Browsable(false)]
    public EquationEditor EquationBox => equationEditor;

    /// <summary>
    /// The fields of the initial conditions x(0⁺), x′(0⁺), … (as many as the order of the equation): small equation fields
    /// with fractions and parameters drawn as on paper.
    /// </summary>
    // Atrybut: projektant tego nie pokazuje (pola warunków).
    [Browsable(false)]
    public IReadOnlyList<EquationEditor> ConditionBoxes => _conditionBoxes;

    /// <summary>The message about a mistake in the task (empty when there is none).</summary>
    // Atrybut: projektant tego nie pokazuje (komunikat problemu).
    [Browsable(false)]
    public string Problem { get; private set; } = "";

    /// <summary>The text shown in the solution panel while there is no solution.</summary>
    // Atrybut: projektant tego nie pokazuje (napis pustego rozwiązania).
    [Browsable(false)]
    public string SolutionPlaceholder => solutionEmptyLabel.Text;

    /// <summary>The last solution, or null.</summary>
    // Atrybut: projektant tego nie pokazuje (ostatnie rozwiązanie).
    [Browsable(false)]
    public OdeSolution? LastSolution { get; private set; }

    /// <summary>Every text shown in the solution: the pinned result, then the steps (formulas as plain text), for tests and screen readers.</summary>
    // Atrybut: projektant tego nie pokazuje (teksty rozwiązania).
    [Browsable(false)]
    public IEnumerable<string> SolutionTexts => (PinnedResult is { } pinned ? [TextFormatter.Format(pinned)] : Array.Empty<string>()).Concat(StepTexts);

    /// <summary>The texts of the steps alone (without the pinned result).</summary>
    // Atrybut: projektant tego nie pokazuje (teksty kroków).
    [Browsable(false)]
    public IEnumerable<string> StepTexts => Descendants(_results).Select(control => control switch
    {
        Formulas.MathView { Node: { } node } => TextFormatter.Format(node),
        _ => control.Text,
    }).Where(text => !string.IsNullOrEmpty(text));

    /// <summary>What a button of the toolbox does: a fraction with the bar, a raised exponent, or characters with the caret at <see cref="Slot"/>.</summary>
    // Używa narzędzia (przycisku).
    public void UseTool(Button button)
    {
        // Przycisk nie może być null.
        ArgumentNullException.ThrowIfNull(button);
        // Ułamek…
        if (button == fractionButton)
        {
            // …wstawiamy.
            equationEditor.InsertFraction();
        }
        // Potęga…
        else if (button == powerButton)
        {
            // …wstawiamy.
            equationEditor.InsertPower();
        }
        // Exp…
        else if (button == expButton)
        {
            // …litera e…
            equationEditor.InsertTemplate("e", Slot);
            // …i potęga.
            equationEditor.InsertPower();
        }
        // Inne z szablonem…
        else if (Tools.FirstOrDefault(tool => tool.Button == button).Template is { } template)
        {
            // …wstawiamy.
            equationEditor.InsertTemplate(template, Slot);
        }

        // Fokus w edytorze.
        equationEditor.Focus();
    }

    /// <summary>Puts <paramref name="task"/> (equation with conditions after commas) into the window and solves it.</summary>
    /// <returns>True when it was solved.</returns>
    // Pokazuje przykład i go rozwiązuje.
    public bool ShowExample(string task)
    {
        // Zadanie nie może być null.
        ArgumentNullException.ThrowIfNull(task);
        // Tekst.
        EquationText = task;
        // Rozwiązujemy.
        return Solve();
    }

    /// <summary>Reads the equation and the conditions, solves and shows the steps or what is wrong (what Enter does).</summary>
    /// <returns>True when the equation was solved.</returns>
    // Rozwiązuje równanie.
    public bool Solve()
    {
        // Bez starego toku metody klasycznej.
        LastClassical = null;
        // Podgląd z ostatnimi klawiszami.
        _previewRefresh.Flush();
        // Puste miejsce w równaniu…
        if (equationEditor.Document.HasEmptyPlace)
        {
            // …komunikat…
            ShowProblem(Ui.LaplaceEmptyPlace);
            // …porażka.
            return false;
        }

        // Funkcja F(s) (nie równanie)…
        if (!OdeParser.TryParse(equationEditor.Text, out _, out _) && TaskSFunctionParser.TryParse(equationEditor.Text, out SFunctionTask? original, out _))
        {
            // …oryginał.
            return SolveOriginal(original);
        }

        // Układ równań (rozdzielonych średnikami, LDZ-014)…
        if (!OdeParser.TryParse(equationEditor.Text, out _, out _) && OdeParser.TryParseSystem(equationEditor.Text, out OdeSystem? system, out _) && system.Equations.Length > 1)
        {
            // …macierz w s i wzory Cramera.
            return SolveSystem(system);
        }

        // Warunki do pól.
        MoveConditionsToFields();
        // Błąd zapisu…
        if (!OdeParser.TryParse(equationEditor.Text, out OdeTask? task, out ParseError? error))
        {
            // …komunikat z miejscem i propozycją poprawki…
            ShowProblem(TaskDiagnostics.Explain(equationEditor.Text, error));
            // …porażka.
            return false;
        }

        // Pola warunków.
        UpdateConditions(task);
        // Wartości warunków.
        var values = new List<RationalFunction>();
        // Warunki niepodane.
        var notGiven = new List<int>();
        // Dla każdego pola…
        for (int k = 0; k < _conditionBoxes.Count; k++)
        {
            // …puste…
            if (string.IsNullOrWhiteSpace(_conditionBoxes[k].Text))
            {
                // …niepodany…
                notGiven.Add(k);
            }

            // …zły zapis…
            if (!OdeParser.TryParseValue(_conditionBoxes[k].Text, out RationalFunction value, out ParseError? valueError))
            {
                // …komunikat…
                ShowProblem(string.Format(CultureInfo.CurrentCulture, Ui.LaplaceConditionErrorFormat, ConditionName(task.Equation, k), valueError.Message));
                // …fokus…
                _conditionBoxes[k].Focus();
                // …porażka.
                return false;
            }

            // Wartość.
            values.Add(value);
        }

        // Zadanie z warunkami z pól (niepodane: zero).
        OdeTask typed = task with { Conditions = Enumerable.Range(0, values.Count).Where(k => !notGiven.Contains(k)).ToImmutableSortedDictionary(k => k, k => values[k]) };
        // Nie da się rozwiązać (bloki jak na zajęciach, LDZ-012)…
        if (!OdeExplainer.TryExplain(typed, Detail, out OdeSolution? solution, out string? solveError))
        {
            // …komunikat…
            ShowProblem(solveError);
            // …porażka.
            return false;
        }

        // Rozwiązanie z równaniem jak wpisano.
        solution = solution.WithTypedEquation(task.Typed);

        // Metody się nie zgadzają: bez wyniku, komunikat o błędzie programu.
        if (!ShowConsistent(solution.Solution))
        {
            // Porażka.
            return false;
        }

        // Bez komunikatu.
        HideProblem();
        // Zapamiętujemy.
        LastSolution = solution;
        // Bez układu.
        LastSystem = null;
        // Równanie i warunki do wykresu.
        (_plotEquation, _plotConditions) = (task.Equation, values);
        // Rozwiązanie równania ma linię „Sprawdzone” w kroku wyniku, bez odznaki.
        ShowVerified([]);
        // Treść.
        var content = new StackPanel { AccessibleName = Ui.LaplaceSolutionLabel, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(3))) };
        // The result is framed in its step and pinned above the steps, not repeated after them.
        AddSolution(content, solution.Solution, equation: true);
        // Wynik na pasku.
        ShowResultBar(solution.Solution.Result);
        // Kroki.
        ShowResults(content);
        // Pasek stanu.
        statusLabel.Text = Ui.LaplaceStatusSolved;
        // Sukces.
        return true;
    }

    /// <summary>The text of the status bar.</summary>
    // Atrybut: projektant tego nie pokazuje (napis paska stanu).
    [Browsable(false)]
    public string StatusText => statusLabel.Text ?? string.Empty;

    /// <summary>The solution of the last „znajdź oryginał” (F(s) typed instead of an equation, LDZ-006), or null.</summary>
    // Atrybut: projektant tego nie pokazuje (ostatni oryginał).
    [Browsable(false)]
    public Solution? LastOriginal { get; private set; }

    // Rozwiązuje zadanie „znajdź oryginał”.
    private bool SolveOriginal(SFunctionTask original)
    {
        // Nie da się…
        if (!SetTaskSolver.OriginalOf(original, Detail, out Solution? solution, out string? message))
        {
            // …komunikat…
            ShowProblem(message);
            // …porażka.
            return false;
        }

        // Pokazujemy (o ile metody się zgadzają).
        return ShowOriginal(solution);
    }

    /// <summary>The last solved system of equations (LDZ-014); null after another task.</summary>
    // Atrybut: projektant tego nie zapisuje (ostatni układ).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Solution? LastSystem { get; private set; }

    // Oryginały niewiadomych ostatniego układu (do wykresu).
    private ImmutableArray<(string Unknown, Engine.Laplace.Time.TimeExpr Original)> _systemOriginals = [];

    // Rozwiązuje układ równań różniczkowych: kroki z macierzą układu w s, wzory Cramera, wynik każdej niewiadomej.
    private bool SolveSystem(OdeSystem system)
    {
        // Nie da się…
        if (!OdeSystemSolver.TrySolve(system, out Solution? solution, out ImmutableArray<(string Unknown, Engine.Laplace.Time.TimeExpr Original)> originals, out string? message))
        {
            // …komunikat…
            ShowProblem(message);
            // …porażka.
            return false;
        }

        // Metody się nie zgadzają…
        if (!ShowConsistent(solution))
        {
            // …porażka.
            return false;
        }

        // Bez komunikatu.
        HideProblem();
        // Bez równania i oryginału.
        (LastSolution, LastOriginal, _plotEquation) = (null, null, null);
        // Zapamiętujemy układ i oryginały.
        (LastSystem, _systemOriginals) = (solution, originals);
        // Treść.
        var content = new StackPanel { AccessibleName = Ui.LaplaceSolutionLabel, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(3))) };
        // Karty kroków z wynikiem nad nimi.
        AddSolution(content, solution, equation: false);
        // Odznaka sprawdzeń.
        ShowVerified(solution.VerifiedBy);
        // Wynik na pasku.
        ShowResultBar(solution.Result);
        // Kroki.
        ShowResults(content);
        // Pasek stanu.
        statusLabel.Text = Ui.LaplaceStatusSolved;
        // Sukces.
        return true;
    }

    // Pokazuje rozwiązanie „znajdź oryginał” albo, gdy metody się nie zgadzają, komunikat o błędzie programu.
    internal bool ShowOriginal(Solution solution)
    {
        // Metody się nie zgadzają…
        if (!ShowConsistent(solution))
        {
            // …bez oryginału…
            LastOriginal = null;
            // …porażka.
            return false;
        }

        // Bez komunikatu.
        HideProblem();
        // Bez rozwiązania równania.
        LastSolution = null;
        // Zapamiętujemy.
        LastOriginal = solution;
        // Bez układu.
        LastSystem = null;
        // Treść.
        var content = new StackPanel { AccessibleName = Ui.LaplaceSolutionLabel, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(3))) };
        // Karty kroków (pomocnicze zwinięte) z wynikiem przypiętym nad nimi.
        AddSolution(content, solution, equation: false);
        // Odznaka sprawdzeń pod wynikiem.
        ShowVerified(solution.VerifiedBy);
        // Wynik na pasku.
        ShowResultBar(solution.Result);
        // Kroki.
        ShowResults(content);
        // Pasek stanu.
        statusLabel.Text = Ui.LaplaceStatusSolved;
        // Sukces.
        return true;
    }

    /// <summary>Colours the window in <paramref name="palette"/>.</summary>
    // Ustawia paletę.
    public void ApplyPalette(ThemePalette palette)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Zapamiętujemy.
        Palette = palette;
        // Motyw.
        ApplyTheme();
    }

    /// <summary>
    /// The chosen theme; null keeps the palette given to the window. Setting it recolours the window at once, and with
    /// „Systemowy” the window follows Windows when its theme (or high contrast) changes.
    /// </summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ThemeMode? ThemeChoice
    {
        // Odczyt.
        get => _themeChoice;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _themeChoice = value;
            // …jest tryb…
            if (value is { } mode)
            {
                // …paleta.
                ApplyPalette(Theme.Resolve(mode, SystemPrefersDark()));
            }
        }
    }

    // Tryb motywu (jawna implementacja interfejsu).
    ThemeMode Settings.ISettingsHost.ThemeMode
    {
        // Odczyt.
        get => _themeChoice ?? ThemeMode.System;
        // Zapis.
        set => ThemeChoice = value;
    }

    // Dział tego okna (jawna implementacja interfejsu).
    Start.StartSection Settings.ISettingsHost.Section => Start.StartSection.Laplace;

    /// <summary>The id of the section opened at the start without the choice screen (Ustawienia, the start screen's box), or null.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? AlwaysSection { get; set; }

    /// <summary>Puts the settings of the window back to their defaults: the system theme, the choice screen at the start.</summary>
    // Przywraca ustawienia domyślne.
    public void ResetSettings()
    {
        // Motyw systemowy.
        ThemeChoice = ThemeMode.System;
        // Bez stałego działu.
        AlwaysSection = null;
    }

    /// <summary>Opens the settings window (Plik → Ustawienia); the changes apply at once.</summary>
    // Pokazuje okno ustawień.
    public void ShowSettings()
    {
        // Okno.
        using var window = new Settings.SettingsForm(this);
        // Modalnie.
        window.ShowDialog(this);
    }

    // Menu „Ustawienia”.
    private void settingsMenuItem_Click(object? sender, EventArgs e) => ShowSettings();

    /// <summary>Whether Windows prefers dark apps now (replaced in tests).</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Func<bool> SystemPrefersDark { get; set; } = Theme.SystemPrefersDark;

    /// <summary>The system theme has changed: a window that follows it takes the new palette.</summary>
    // Podąża za motywem systemu.
    internal void FollowSystemTheme()
    {
        // Tryb systemowy albo wysoki kontrast…
        if (!IsDisposed && _themeChoice is { } mode && (mode == ThemeMode.System || SystemInformation.HighContrast || Palette.HighContrast))
        {
            // …paleta.
            ApplyPalette(Theme.Resolve(mode, SystemPrefersDark()));
        }
    }

    // Zmiana ustawień systemu.
    private void OnUserPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        // Zmiana wyglądu…
        if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Accessibility or UserPreferenceCategory.Color && IsHandleCreated && !IsDisposed)
        {
            // …motyw (w wątku okna).
            BeginInvoke(FollowSystemTheme);
        }
    }

    // Po utworzeniu uchwytu okna…
    protected override void OnHandleCreated(EventArgs e)
    {
        // …metoda bazowa…
        base.OnHandleCreated(e);
        // …motyw.
        ApplyTheme();
    }

    // The common colours, then the tagged labels (muted hints, the problem in red) of the three parts.
    private void ApplyTheme()
    {
        // Motyw okna.
        Theme.Apply(this, Palette);
        // Kolory obszaru zadania.
        SolutionPanel.Style(canvasArea, Palette);
        // Tło paska.
        solveBar.BackColor = canvasArea.BackColor;
        // Kolory prawej części.
        SolutionPanel.Style(workspace.Panel2, Palette);
        // The menu of more Greek letters is not a child of the window.
        Theme.Apply(GreekMenu, Palette);
    }

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne…
        if (disposing)
        {
            // …przestajemy słuchać systemu…
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            // …zegar podglądu…
            _previewRefresh.Dispose();
            // …zegar autozapisu…
            _autosaveTimer?.Dispose();
            // …ikona…
            Icon?.Dispose();
            // …podpowiedzi…
            toolTip.Dispose();
            // …menu liter.
            GreekMenu.Dispose();
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }

    /// <summary>How long the preview waits after the last key (LDZ-004).</summary>
    // Opóźnienie podglądu w milisekundach.
    public const int PreviewDelayMilliseconds = 150;

    // Odświeżanie podglądu z opóźnieniem.
    private readonly DelayedRefresh _previewRefresh;

    /// <summary>True while the preview waits for the end of typing.</summary>
    // Atrybut: projektant tego nie pokazuje (czeka podgląd).
    [Browsable(false)]
    public bool PreviewPending => _previewRefresh.Pending;

    // The preview and the fields of the conditions follow the equation: 150 ms after the last key, at once for any other change.
    private void equationEditor_TextChanged(object? sender, EventArgs e)
    {
        // Zmiana zadań (gwiazdka w tytule).
        MarkChanged();
        // Zmiana z klawiatury…
        if (equationEditor.ChangingFromKeyboard)
        {
            // …czekamy na koniec pisania.
            _previewRefresh.Request();
        }
        // Inna zmiana…
        else
        {
            // …od razu.
            _previewRefresh.RunNow();
        }
    }

    // Odświeża podgląd, warunki i przycisk „Rozwiąż”.
    private void RefreshEquation()
    {
        // Stan równania.
        ShowEquationState();
        // Kolejność części.
        KeepTaskOrder();
        // Stan przycisku „Rozwiąż”.
        UpdateSolveState();
    }

    // Parts that are shown again can move in the list of the task area; they are put back in the order of the designer
    // (the last docks at the top), so the heading „Podgląd” always stays above the preview.
    private void KeepTaskOrder()
    {
        // Kolejność z projektanta.
        Control[] order = [conditionsPanel, conditionsLabel, problemLabel, variablesLabel, previewView, previewLabel, syntaxLabel, equationEditor, toolboxPanel, equationLabel];
        // Dla każdej części…
        for (int i = 0; i < order.Length; i++)
        {
            // …inne miejsce…
            if (canvasArea.Controls.GetChildIndex(order[i]) != i)
            {
                // …przestawiamy.
                canvasArea.Controls.SetChildIndex(order[i], i);
            }
        }
    }

    /// <summary>The parts of the task from the top down, as they are laid out (for tests).</summary>
    // Atrybut: projektant tego nie pokazuje (części zadania od góry).
    [Browsable(false)]
    public IEnumerable<Control> TaskPartsFromTop => canvasArea.Controls.Cast<Control>().Where(control => control.Visible).OrderBy(control => control.Top);

    /// <summary>True when „Rozwiąż” can be pressed: the equation is typed, has no empty places and is read without a mistake.</summary>
    // Atrybut: projektant tego nie pokazuje (czy można rozwiązać).
    [Browsable(false)]
    public bool CanSolve => solveActionButton.Enabled;

    /// <summary>Why „Rozwiąż” is grey, or what it does when it is not (its hint).</summary>
    // Atrybut: projektant tego nie pokazuje (podpowiedź przycisku).
    [Browsable(false)]
    public string SolveHint => solveMenuItem.ToolTipText ?? "";

    // The descriptions of the left part are as high as their wrapped text, so no line is cut off.
    private void FitTexts()
    {
        // Dla każdego opisu…
        foreach (Label label in new[] { syntaxLabel, conditionsEmptyLabel })
        {
            // …dostępna szerokość…
            int width = Math.Max(1, canvasArea.ClientSize.Width - canvasArea.Padding.Horizontal - label.Padding.Horizontal - label.Margin.Horizontal);
            // The label measures itself as it draws (its own wrapping and padding).
            label.Height = label.GetPreferredSize(new Size(width + label.Padding.Horizontal, 0)).Height + LogicalToDeviceUnits(2);
            // …napis pustych warunków…
            if (label == conditionsEmptyLabel)
            {
                // …pełna szerokość.
                label.Width = width;
            }
        }
    }

    // The button and the menu item follow the equation: grey with the reason in the hint.
    private void UpdateSolveState()
    {
        // Powód blokady (albo brak).
        string? why = string.IsNullOrWhiteSpace(equationEditor.Text) ? Ui.LaplaceSolveWhyEmpty
            : equationEditor.Document.HasEmptyPlace ? Ui.LaplaceSolveWhyPlace
            : _task is null && _original is null ? Ui.LaplaceSolveWhyError
            : null;
        // Podpowiedź.
        string hint = why ?? Ui.LaplaceSolveReady;
        // Włączone, gdy nie ma powodu.
        solveActionButton.Enabled = solveMenuItem.Enabled = why is null;
        // Podpowiedź menu.
        solveMenuItem.ToolTipText = hint;
        // Podpowiedź przycisku.
        toolTip.SetToolTip(solveActionButton, hint);
        // Opis dla czytników ekranu.
        solveActionButton.AccessibleDescription = hint;
    }

    // Pokazuje stan równania.
    private void ShowEquationState()
    {
        // Funkcję F(s) ustawia tylko jej gałąź.
        _original = null;
        // Puste równanie…
        if (string.IsNullOrWhiteSpace(equationEditor.Text))
        {
            // …bez zadania…
            _task = null;
            // …bez podglądu…
            previewView.Visible = previewLabel.Visible = false;
            // …bez podglądu układu…
            HideSystemPreview();
            // …bez zmiennych…
            variablesLabel.Visible = false;
            // …pusty napis…
            Variables = "";
            // …bez problemu…
            HideProblem();
            // …bez warunków…
            UpdateConditions(null);
            // …pasek stanu…
            statusLabel.Text = Ui.LaplaceStatusReady;
            // …koniec.
            return;
        }

        // Puste miejsce…
        if (equationEditor.Document.HasEmptyPlace)
        {
            // …bez zadania…
            _task = null;
            // …bez podglądu…
            previewView.Visible = previewLabel.Visible = false;
            // …bez podglądu układu…
            HideSystemPreview();
            // …bez zmiennych…
            variablesLabel.Visible = false;
            // …komunikat.
            ShowProblem(Ui.LaplaceEmptyPlace);
        }
        // Poprawny zapis…
        else if (OdeParser.TryParse(equationEditor.Text, out OdeTask? task, out ParseError? error))
        {
            // …bez problemu…
            HideProblem();
            // …podgląd…
            ShowPreview(task.Equation.ToMathNode());
            // …zmienne…
            ShowVariables(task.Equation);
            // …warunki…
            UpdateConditions(task);
            // …rząd na pasku.
            statusLabel.Text = string.Format(CultureInfo.CurrentCulture, Ui.LaplaceStatusOrderFormat, task.Equation.Order);
        }
        // Układ równań (w liniach albo po średnikach, LDZ-036)…
        else if (OdeParser.TryParseSystem(equationEditor.Text, out OdeSystem? system, out _) && system.Equations.Length > 1)
        {
            // …bez równania…
            _task = null;
            // …bez problemu…
            HideProblem();
            // …równania jedno pod drugim…
            ShowSystemPreview(system);
            // …bez zmiennych…
            variablesLabel.Visible = false;
            // …pusty napis…
            Variables = "";
            // …bez warunków jednego równania…
            UpdateConditions(null);
            // …pasek stanu.
            statusLabel.Text = string.Format(CultureInfo.CurrentCulture, Ui.LaplaceStatusSystemFormat, system.Equations.Length);
        }
        // Funkcja F(s): zadanie „znajdź oryginał”…
        else if (TaskSFunctionParser.TryParse(equationEditor.Text, out SFunctionTask? original, out _))
        {
            // …bez równania…
            _task = null;
            // …funkcja…
            _original = original;
            // …bez problemu…
            HideProblem();
            // …podgląd F(s)…
            ShowPreview(PreviewOf(original));
            // …bez zmiennych…
            variablesLabel.Visible = false;
            // …pusty napis…
            Variables = "";
            // …bez warunków…
            UpdateConditions(null);
            // …pasek stanu.
            statusLabel.Text = Ui.LaplaceStatusOriginal;
        }
        // Błąd zapisu…
        else
        {
            // …bez zadania…
            _task = null;
            // …komunikat z miejscem i propozycją poprawki.
            ShowProblem(TaskDiagnostics.Explain(equationEditor.Text, error));
        }
    }

    // Podgląd funkcji F(s) z opóźnieniem e^(−as), gdy jest.
    private static MathNode PreviewOf(SFunctionTask original)
    {
        // Nazwa F(s).
        MathNode name = new MathNode.Text((original.Name.Length == 0 ? "F" : original.Name) + "(s)");
        // Ułamek.
        MathNode value = DisplayBuilder.FromRational(original.Function);
        // Z opóźnieniem…
        if (!original.Delay.IsZero)
        {
            // …czynnik e^(−as).
            value = MathNode.ProductOf(value, new MathNode.Text("e^(−" + original.Delay.ToString() + "s)"));
        }

        // Równanie F(s) = ….
        return MathNode.EquationOf(name, value);
    }

    // Enter in the equation or in a field solves; Escape goes back to the equation.
    private void field_KeyDown(object? sender, KeyEventArgs e)
    {
        // Enter (Shift+Enter w równaniu to nowa linia)…
        if (e.KeyCode == Keys.Enter && !(e.Shift && sender == equationEditor))
        {
            // …obsłużony…
            e.Handled = true;
            // …bez znaku…
            e.SuppressKeyPress = true;
            // …rozwiązujemy.
            Solve();
        }
        // Escape poza równaniem…
        else if (e.KeyCode == Keys.Escape && sender != equationEditor)
        {
            // …obsłużony…
            e.Handled = true;
            // …fokus w równaniu.
            equationEditor.Focus();
        }
    }

    // Klik „Rozwiąż”.
    private void solve_Click(object? sender, EventArgs e) => Solve();

    // Kopiowanie nieudane: komunikat.
    private void equationEditor_CopyFailed(object? sender, EventArgs e) => statusLabel.Text = Ui.CopyFailedWindows;

    // Klik w komunikat: miejsce błędu.
    private void problemLabel_Click(object? sender, EventArgs e) => equationEditor.GoToError();

    // Klik w przykład.
    private void exampleMenuItem_Click(object? sender, EventArgs e)
    {
        // Dla każdego przykładu…
        foreach ((ToolStripMenuItem item, string task) in Examples)
        {
            // …kliknięty…
            if (ReferenceEquals(item, sender))
            {
                // …pokazujemy.
                ShowExample(task);
            }
        }
    }

    // Buduje menu liter greckich.
    private ContextMenuStrip BuildGreekMenu()
    {
        // Menu.
        var menu = new ContextMenuStrip();
        // Dla każdej litery…
        foreach (char letter in MoreGreekLetters)
        {
            // …nazwa…
            string name = GreekLetters.All.First(entry => entry.Letter == letter).Name;
            // …pozycja…
            var item = new ToolStripMenuItem(string.Format(CultureInfo.CurrentCulture, Ui.LaplaceToolGreekLetterFormat, letter, name)) { Tag = letter, AccessibleName = letter.ToString() };
            // …klik…
            item.Click += (_, _) =>
            {
                // …wstawia literę…
                equationEditor.InsertTemplate(letter.ToString(), Slot);
                // …fokus…
                equationEditor.Focus();
            };
            // …dodajemy.
            menu.Items.Add(item);
        }

        // Menu.
        return menu;
    }

    // Klik „Greckie”: menu pod przyciskiem.
    private void greekButton_Click(object? sender, EventArgs e) => GreekMenu.Show(greekButton, new Point(0, greekButton.Height));

    // Klik narzędzia.
    private void toolButton_Click(object? sender, EventArgs e)
    {
        // Przycisk…
        if (sender is Button button)
        {
            // …używamy.
            UseTool(button);
        }
    }

    // „Niewiadoma: i(t). Parametry (stałe): E, L, R.”
    private void ShowVariables(LinearOde equation)
    {
        // Niewiadoma.
        _unknown = equation.Unknown;
        // Napis: bez parametrów albo z nimi.
        variablesLabel.Text = equation.Parameters.IsEmpty
            ? string.Format(CultureInfo.CurrentCulture, Ui.LaplaceVariablesNoParametersFormat, equation.Unknown)
            : string.Format(CultureInfo.CurrentCulture, Ui.LaplaceVariablesFormat, equation.Unknown, string.Join(", ", equation.Parameters));
        // Dla każdego parametru podobnego do funkcji…
        foreach (string name in equation.FunctionLikeParameters)
        {
            // „y traktuję jako stałą…”: a second small letter is more often a mistaken unknown than a parameter.
            variablesLabel.Text += " " + string.Format(CultureInfo.CurrentCulture, Ui.LaplaceFunctionLikeParameterFormat, name);
        }

        // Widoczne.
        variablesLabel.Visible = true;
        // Zapamiętujemy.
        Variables = variablesLabel.Text;
    }

    // Zmiana rozmiaru wyników: układ.
    private void resultsPanel_Resize(object? sender, EventArgs e) => ArrangeResults();

    // Menu „Zmień dział”.
    private void changeSectionMenuItem_Click(object? sender, EventArgs e) => ChangeSection();

    // Menu „Zakończ”.
    private void exitMenuItem_Click(object? sender, EventArgs e) => Close();

    // Edycja → Cofnij/Ponów: in a field of a condition its own undo, otherwise the history of the equation.
    private void undoMenuItem_Click(object? sender, EventArgs e)
    {
        // Pole warunku…
        if (ActiveControl is TextBoxBase box)
        {
            // …cofamy…
            box.Undo();
            // …koniec.
            return;
        }

        // Cofamy w edytorze.
        (ActiveControl as EquationEditor ?? equationEditor).Undo();
    }

    // Menu „Ponów”.
    private void redoMenuItem_Click(object? sender, EventArgs e)
    {
        // Nie pole warunku…
        if (ActiveControl is not TextBoxBase)
        {
            // …ponawiamy.
            (ActiveControl as EquationEditor ?? equationEditor).Redo();
        }
    }

    // The equation field that has the caret: a field of a condition or the equation itself.
    private EquationEditor ActiveField => ActiveControlDeep() as EquationEditor ?? equationEditor;

    // Najgłębsza aktywna kontrolka.
    private Control? ActiveControlDeep()
    {
        // Aktywna.
        Control? active = ActiveControl;
        // Kontener z aktywną…
        while (active is ContainerControl inner && inner.ActiveControl is { } deeper)
        {
            // …schodzimy.
            active = deeper;
        }

        // Wynik.
        return active;
    }

    // Wytnij.
    private void cutMenuItem_Click(object? sender, EventArgs e) => ActiveField.Cut();

    // Kopiuj.
    private void copyMenuItem_Click(object? sender, EventArgs e) => ActiveField.Copy();

    // Wklej.
    private void pasteMenuItem_Click(object? sender, EventArgs e) => ActiveField.Paste();

    // Zaznacz wszystko.
    private void selectAllMenuItem_Click(object? sender, EventArgs e)
    {
        // Pole.
        EquationEditor field = ActiveField;
        // Zaznaczamy.
        field.Document.SelectAll();
        // Odświeżamy.
        field.Invalidate();
    }

    // Kopiuj wynik.
    private void copyResultMenuItem_Click(object? sender, EventArgs e) => CopyResult();

    /// <summary>The result pinned above the steps (null while nothing is solved).</summary>
    // Atrybut: projektant tego nie pokazuje (przypięty wynik).
    [Browsable(false)]
    public MathNode? PinnedResult { get; private set; }

    /// <summary>The text of the badge under the result („✓ Sprawdzone 3 metodami”), empty when there is none.</summary>
    // Atrybut: projektant tego nie pokazuje (odznaka).
    [Browsable(false)]
    public string VerifiedBadgeText => _verifiedShown ? verifiedBadge.Text : string.Empty;

    /// <summary>The methods of the badge, one per line (its tooltip).</summary>
    // Atrybut: projektant tego nie pokazuje (lista metod).
    [Browsable(false)]
    public string VerifiedList { get; private set; } = string.Empty;

    // Czy odznaka jest pokazana.
    private bool _verifiedShown;

    // Pokazuje odznakę z listą metod (pusta lista ją chowa).
    private void ShowVerified(IReadOnlyList<string> methods)
    {
        // Są metody?
        _verifiedShown = methods.Count > 0;
        // Tekst odznaki.
        verifiedBadge.Text = _verifiedShown ? VerifiedBadge.Text(methods.Count) : string.Empty;
        // Lista metod.
        VerifiedList = VerifiedBadge.List(methods);
        // Lista w podpowiedzi.
        toolTip.SetToolTip(verifiedBadge, VerifiedList);
        // Opis dla czytników ekranu.
        verifiedBadge.AccessibleDescription = VerifiedList;
        // Widoczna, gdy są metody.
        verifiedBadge.Visible = _verifiedShown;
    }

    // Sprawdza zgodność metod; przy niezgodności chowa wynik i kroki i pokazuje komunikat.
    private bool ShowConsistent(Solution solution)
    {
        // Zgodne: nic do zrobienia.
        if (VerifiedBadge.IsConsistent(solution))
        {
            // Można pokazać.
            return true;
        }

        // Bez rozwiązania równania ani układu.
        (LastSolution, LastSystem) = (null, null);
        // Bez odznaki.
        ShowVerified([]);
        // Bez wyniku.
        ShowResultBar(null);
        // Bez kroków.
        ShowResults(new StackPanel { AccessibleName = Ui.LaplaceSolutionLabel });
        // Komunikat o błędzie programu.
        ShowProblem(Ui.SolutionInconsistent);
        // Nie pokazujemy.
        return false;
    }

    // Pokazuje pasek wyniku.
    private void ShowResultBar(MathNode? result)
    {
        // Wynik bez zmienionej postaci.
        _rawResult = result;
        // Zapamiętujemy w wybranej postaci.
        PinnedResult = result is null ? null : ResultForm.Apply(result);
        // Wzór.
        resultView.Node = PinnedResult;
        // Nazwa dla czytników ekranu.
        resultView.AccessibleName ??= Ui.LaplaceResultBar;
        // Opis.
        resultView.AccessibleDescription = PinnedResult is null ? null : TextFormatter.Format(PinnedResult);
        // Jest wynik…
        if (result is not null)
        {
            // …wysokość paska.
            resultBar.Height = Math.Max(LogicalToDeviceUnits(48), resultView.GetPreferredSize(Size.Empty).Height + resultBar.Padding.Vertical)
                + (_verifiedShown ? verifiedBadge.GetPreferredSize(Size.Empty).Height : 0);
        }

        // Widoczny, gdy jest.
        resultBar.Visible = result is not null;
    }

    /// <summary>Copies the result „x(t) = …” as text (Plik → Kopiuj wynik); says so when nothing is solved.</summary>
    /// <returns>True when it was copied.</returns>
    // Kopiuje wynik.
    public bool CopyResult()
    {
        // Brak rozwiązania…
        if (LastSolution is null)
        {
            // …komunikat…
            statusLabel.Text = Ui.LaplaceNothingToCopy;
            // …fałsz.
            return false;
        }

        // Kopiujemy tekst.
        bool copied = CopyToClipboard(TextFormatter.Format(PinnedResult ?? LastSolution.Solution.Result));
        // Komunikat.
        statusLabel.Text = copied ? Ui.Copied : Ui.CopyFailedWindows;
        // Czy się udało.
        return copied;
    }

    /// <summary>Copies text to the clipboard (false when it is busy); tests replace the Windows clipboard.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (funkcja kopiowania).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Func<string, bool> CopyToClipboard { get; set; } = WindowsClipboard.SetText;

    /// <summary>
    /// The keys of the window for the window „Skróty klawiszowe” (Pomoc → Skróty klawiszowe, F1); the keys of the equation
    /// field are described there too.
    /// </summary>
    // Atrybut: projektant tego nie pokazuje (skróty).
    [Browsable(false)]
    public BlokLab.Editing.ShortcutRegistry Shortcuts { get; } = LaplaceShortcuts.Create();

    // Okno skrótów.
    private Help.ShortcutHelpForm? _shortcutHelp;


    // Menu „Skróty”.
    private void shortcutsMenuItem_Click(object? sender, EventArgs e) => ShowShortcutHelp();

    // Menu „Tablica transformat” (F2).
    private void tableMenuItem_Click(object? sender, EventArgs e) => ShowTable(null);

    // Teoria z menu.
    private void theoryMenuItem_Click(object? sender, EventArgs e) => ShowTheory(null);

    // Wykres z menu.
    private void plotMenuItem_Click(object? sender, EventArgs e) => ShowPlot();

    // Metoda klasyczna z menu.
    private void classicalMenuItem_Click(object? sender, EventArgs e) => SolveClassical();

    // Zadania wczytanego zestawu (LDZ-015).
    private List<SetTask> _set = [];

    // Stan każdego zadania: null jeszcze nie, true rozwiązane, false błąd.
    private List<bool?> _setStates = [];

    // Czy lista jest właśnie odświeżana (bez otwierania zadania).
    private bool _refreshingSet;

    /// <summary>The tasks of the loaded set (LDZ-015); empty without a set.</summary>
    // Atrybut: projektant tego nie zapisuje (zadania zestawu).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<SetTask> SetTasks => _set;

    /// <summary>The state of every task of the set: null not yet solved, true solved, false an error.</summary>
    // Atrybut: projektant tego nie zapisuje (stany zadań).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<bool?> SetStates => _setStates;

    /// <summary>The list of the set on the left.</summary>
    // Atrybut: projektant tego nie zapisuje (lista zestawu).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ListBox SetList => setList;

    /// <summary>Splits a pasted set into its tasks, shows them on the left and opens the first; false (with a message) without at least two numbered tasks.</summary>
    // Wczytuje zestaw zadań.
    public bool LoadSet(string text)
    {
        // Tekst nie może być null.
        ArgumentNullException.ThrowIfNull(text);
        // Zadania.
        IReadOnlyList<SetTask> tasks = TaskSetParser.Split(text);
        // Mniej niż dwa…
        if (tasks.Count < 2)
        {
            // …komunikat…
            statusLabel.Text = Ui.LaplaceSetNone;
            // …porażka.
            return false;
        }

        // Wklejone zadania nie mają oczekiwanych wyników.
        _setExpected = [];
        // Bez oznaczeń niepewnych zadań ze zdjęcia.
        _uncertainTasks = [];
        // Na liście (wpisuje program).
        Loading(() => ShowSet(tasks));
        // Wklejenie to zmiana zadań (samo zadanie jeszcze bez zmian).
        _document.Change();
        // Tytuł z gwiazdką.
        UpdateTitle();
        // Sukces.
        return true;
    }

    // Shows the tasks of a set on the left and opens the first.
    private void ShowSet(IReadOnlyList<SetTask> tasks)
    {
        // Bez otwartego zadania.
        _openSetIndex = -1;
        // Zadania i stany.
        (_set, _setStates) = ([.. tasks], [.. tasks.Select(_ => (bool?)null)]);
        // Lista od nowa.
        _refreshingSet = true;
        // Czyścimy…
        setList.Items.Clear();
        // …i wpisujemy.
        setList.Items.AddRange([.. Enumerable.Range(0, _set.Count).Select(ItemText)]);
        // Koniec odświeżania.
        _refreshingSet = false;
        // Lewa część widoczna.
        body.Panel1Collapsed = false;
        // Pierwsze zadanie (otwiera je).
        setList.SelectedIndex = 0;
    }

    /// <summary>Solves every task of the set in turn, marks its state and goes back to the first; returns how many were solved.</summary>
    // Rozwiązuje wszystkie zadania zestawu.
    public int SolveAll()
    {
        // Każde zadanie…
        for (int i = 0; i < _set.Count; i++)
        {
            // …otwarte i rozwiązane.
            OpenSetTask(i);
        }

        // Rozwiązane.
        int solved = _setStates.Count(state => state == true);
        // Pierwsze zadanie już wybrane…
        if (setList.SelectedIndex == 0)
        {
            // …pokazujemy je jeszcze raz.
            OpenSetTask(0);
        }
        // Inne albo żadne…
        else if (_set.Count > 0)
        {
            // …wybór pierwszego (otwiera je).
            setList.SelectedIndex = 0;
        }

        // Pasek stanu.
        statusLabel.Text = string.Format(CultureInfo.CurrentCulture, Ui.LaplaceSetSolvedFormat, solved, _set.Count);
        // Wynik.
        return solved;
    }

    // Otwiera zadanie zestawu: tekst do pola, rozwiązanie, stan w liście.
    private void OpenSetTask(int index)
    {
        // Zmiany poprzedniego zadania do zestawu.
        StoreOpenTask();
        // Otwierane zadanie (jego numer trafia do nagłówka zeszytu).
        _openSetIndex = index;
        // Tekst zadania i rozwiązanie wpisuje program.
        Loading(() =>
        {
            // Tekst zadania.
            EquationText = _set[index].Text;
            // Rozwiązanie i stan.
            _setStates[index] = Solve();
        });
        // Otwarte, jeszcze bez zmian.
        (_openSetIndex, _openTaskEdited) = (index, false);
        // Odświeżenie pozycji bez otwierania.
        _refreshingSet = true;
        // Nowy napis.
        setList.Items[index] = ItemText(index);
        // Koniec odświeżania.
        _refreshingSet = false;
    }

    // Napis pozycji: numer, rodzaj, stan.
    private string ItemText(int index) =>
        string.Format(CultureInfo.CurrentCulture, Ui.LaplaceSetItemFormat, _set[index].Number, KindName(_set[index].Classification.Kind), _setStates[index] switch
        {
            // Rozwiązane.
            true => Ui.LaplaceSetSolved,
            // Błąd.
            false => Ui.LaplaceSetError,
            // Jeszcze nie.
            null => Ui.LaplaceSetWaiting,
        }) + (_uncertainTasks.Contains(_set[index].Number) ? Ui.LaplaceSetUncertain : "");

    // Nazwa rodzaju zadania po polsku.
    private static string KindName(Engine.Laplace.LaplaceTaskKind? kind) => kind switch
    {
        // Oryginał.
        Engine.Laplace.LaplaceTaskKind.Inverse => Ui.LaplaceKindInverse,
        // Transformata.
        Engine.Laplace.LaplaceTaskKind.Forward => Ui.LaplaceKindForward,
        // Równanie.
        Engine.Laplace.LaplaceTaskKind.DifferentialEquation => Ui.LaplaceKindEquation,
        // Układ.
        Engine.Laplace.LaplaceTaskKind.EquationSystem => Ui.LaplaceKindSystem,
        // Inne.
        _ => Ui.LaplaceKindOther,
    };

    // Wybór w liście otwiera zadanie (także strzałkami).
    private void setList_SelectedIndexChanged(object? sender, EventArgs e)
    {
        // Odświeżanie albo brak wyboru…
        if (_refreshingSet || setList.SelectedIndex < 0)
        {
            // …nic.
            return;
        }

        // Otwieramy.
        OpenSetTask(setList.SelectedIndex);
    }

    // „Wklej zestaw zadań”: tekst ze schowka.
    private void pasteSetMenuItem_Click(object? sender, EventArgs e) => LoadSet(WindowsClipboard.GetText() ?? "");

    /// <summary>The solution by the classical method shown last (LRR-011), or null.</summary>
    // Atrybut: projektant tego nie pokazuje (tok metody klasycznej).
    [Browsable(false)]
    public Solution? LastClassical { get; private set; }

    /// <summary>
    /// Solves the equation as <see cref="Solve"/> does and shows the classical method step by step instead (Shift+F5, LRR-011),
    /// for comparing the methods; false when the task is wrong or the classical method does not cover it.
    /// </summary>
    // Rozwiązanie metodą klasyczną.
    public bool SolveClassical()
    {
        // Bez poprzedniego toku.
        LastClassical = null;
        // Najpierw zwykłe rozwiązanie (sprawdza zapis i warunki)…
        if (!Solve() || LastSolution is null || _plotEquation is null)
        {
            // …nie wyszło.
            return false;
        }

        // Tok metody klasycznej…
        if (!OdeClassical.TryExplain(_plotEquation, _plotConditions, out Solution? classical, out string? error))
        {
            // …nie obejmuje: komunikat w pasku stanu.
            statusLabel.Text = string.Format(CultureInfo.CurrentCulture, Ui.LaplaceClassicalNotAvailableFormat, error);
            // Porażka.
            return false;
        }

        // Zapamiętujemy.
        LastClassical = classical;
        // Treść.
        var content = new StackPanel { AccessibleName = Ui.LaplaceSolutionLabel, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(3))) };
        // Karty kroków.
        AddSolution(content, classical, equation: false);
        // Odznaka sprawdzeń.
        ShowVerified(classical.VerifiedBy);
        // Wynik na pasku.
        ShowResultBar(classical.Result);
        // Kroki.
        ShowResults(content);
        // Pasek stanu.
        statusLabel.Text = Ui.LaplaceStatusClassical;
        // Sukces.
        return true;
    }

    // Równanie i warunki ostatniego rozwiązania (do wykresu).
    private LinearOde? _plotEquation;

    // Warunki ostatniego rozwiązania.
    private IReadOnlyList<RationalFunction> _plotConditions = [];

    /// <summary>
    /// Opens the window „Wykres rozwiązania” (F4, LDZ-011) for the last solved equation; null (with a message in the status bar)
    /// when no equation is solved.
    /// </summary>
    // Pokazuje wykres rozwiązania.
    public SolutionPlotForm? ShowPlot()
    {
        // Układ z oryginałami…
        if (LastSolution is null && LastSystem is not null && !_systemOriginals.IsEmpty)
        {
            // …wszystkie niewiadome na jednym wykresie…
            var lines = new SolutionPlotForm(Palette, _systemOriginals);
            // …niemodalne, nad tym oknem…
            lines.Show(this);
            // …okno.
            return lines;
        }

        // Bez rozwiązanego równania…
        if (LastSolution is null || _plotEquation is null)
        {
            // …komunikat…
            statusLabel.Text = Ui.SolutionPlotNothing;
            // …bez okna.
            return null;
        }

        // Nowe okno wykresu.
        var plot = new SolutionPlotForm(Palette, _plotEquation, _plotConditions, LastSolution);
        // Niemodalne, nad tym oknem.
        plot.Show(this);
        // Okno.
        return plot;
    }

    // Otwarte okno teorii.
    private TheoryForm? _theory;

    /// <summary>Opens the non-modal window „Teoria transformaty Laplace’a” (F3, LDZ-034); with <paramref name="section"/> that chapter.</summary>
    // Pokazuje teorię.
    public TheoryForm ShowTheory(string? section)
    {
        // Okno zamknięte albo jeszcze nie ma…
        if (_theory is not { IsDisposed: false })
        {
            // …nowe…
            _theory = new TheoryForm(Palette);
            // …przycisk tablicy otwiera okno tablicy…
            _theory.TableRequested += (_, _) => ShowTable(null);
            // …niemodalne, nad tym oknem.
            _theory.Show(this);
        }

        // Jest rozdział…
        if (section is not null)
        {
            // …otwieramy go.
            _theory.Open(section);
        }

        // Na wierzch.
        _theory.Activate();
        // Okno.
        return _theory;
    }

    // Otwarta tablica transformat.
    private TransformTableForm? _table;

    /// <summary>Opens the non-modal window „Tablica transformat” (F2, LDZ-009); with <paramref name="label"/> („T7”) that row is lit.</summary>
    // Pokazuje tablicę transformat.
    public TransformTableForm ShowTable(string? label)
    {
        // Okno zamknięte albo jeszcze nie ma…
        if (_table is not { IsDisposed: false })
        {
            // …nowe…
            _table = new TransformTableForm(Palette);
            // …niemodalne, nad tym oknem.
            _table.Show(this);
        }

        // Jest odwołanie…
        if (label is not null)
        {
            // …podświetlamy wiersz.
            _table.Light(label);
        }

        // Na wierzch.
        _table.Activate();
        // Okno.
        return _table;
    }

    /// <summary>Opens the window „Skróty klawiszowe” with <see cref="Shortcuts"/> (F1); a second F1 closes it.</summary>
    /// <returns>The window, or null when it was closed.</returns>
    // Pokazuje albo zamyka okno skrótów.
    public Help.ShortcutHelpForm? ShowShortcutHelp()
    {
        // Otwarte…
        if (_shortcutHelp is { IsDisposed: false } open)
        {
            // …zamykamy…
            open.Close();
            // …zapominamy…
            _shortcutHelp = null;
            // …null.
            return null;
        }

        // Okno.
        var window = new Help.ShortcutHelpForm(Shortcuts, Palette);
        // Zapamiętujemy.
        _shortcutHelp = window;
        // Pokazujemy.
        window.Show(this);
        // Okno.
        return window;
    }

    // Menu „Zgłoś problem”.
    private void reportProblemMenuItem_Click(object? sender, EventArgs e)
    {
        // Okno zgłoszenia.
        using var form = new Diagnostics.ProblemReportForm(Palette);
        // Anulowano…
        if (form.ShowDialog(this) != DialogResult.OK)
        {
            // …koniec.
            return;
        }

        // Okno zapisu.
        using var dialog = new SaveFileDialog { Filter = Ui.ReportFileFilter, FileName = Ui.ReportFileName };
        // Anulowano…
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            // …koniec.
            return;
        }

        // The task goes with the report instead of a diagram, when the user agrees to send it.
        string? task = form.IncludeDiagram ? equationEditor.Text : null;
        // Zapisujemy.
        bool saved = Diagnostics.ProblemReport.Save(dialog.FileName, form.Description, Diagnostics.ErrorLog.ForCurrentUser(), task);
        // Komunikat.
        _ = MessageBox.Show(this, saved ? string.Format(CultureInfo.CurrentCulture, Ui.ReportSaved, dialog.FileName) : Ui.ReportFailed, Ui.ReportTitle);
    }

    // Menu „Wyczyść”.
    private void clearMenuItem_Click(object? sender, EventArgs e)
    {
        // Puste równanie.
        equationEditor.Text = "";
        // Fokus.
        equationEditor.Focus();
    }

    // Menu „O dziale”.
    private void aboutMenuItem_Click(object? sender, EventArgs e) => MessageBox.Show(this, Ui.LaplaceAboutText, Ui.SectionLaplace);

    // Menu „O projekcie”.
    private void projectMenuItem_Click(object? sender, EventArgs e)
    {
        // Okno.
        using var window = new Help.AboutForm(Palette);
        // Modalnie.
        window.ShowDialog(this);
    }

    // Pokazuje podgląd.
    private void ShowPreview(MathNode node)
    {
        // Bez podglądu układu.
        HideSystemPreview();
        // Wzór.
        previewView.Node = node;
        // Opis.
        previewView.AccessibleDescription = TextFormatter.Format(node);
        // Wysokość.
        previewView.Height = Math.Max(LogicalToDeviceUnits(32), previewView.GetPreferredSize(Size.Empty).Height);
        // Widoczny.
        previewView.Visible = previewLabel.Visible = true;
    }

    /// <summary>The equations of a system shown in the preview, one under another (empty for one equation).</summary>
    // Atrybut: projektant tego nie pokazuje (podgląd układu).
    [Browsable(false)]
    public IReadOnlyList<MathNode> SystemPreview => [.. systemPreviewPanel.Controls.OfType<Formulas.MathView>().Select(view => view.Node).OfType<MathNode>()];

    // Podgląd układu: każde równanie w osobnej linii.
    private void ShowSystemPreview(OdeSystem system)
    {
        // Bez podglądu jednego wzoru.
        previewView.Visible = false;
        // Stare wzory precz.
        HideSystemPreview();
        // Każde równanie…
        foreach (MathNode equation in OdeSystemSolver.EquationsOf(system))
        {
            // …wzór w osobnej linii…
            var view = new Formulas.MathView { Node = equation, Block = true, AccessibleRole = AccessibleRole.Graphic };
            // …w kolorach motywu.
            view.ApplyTheme(Palette);
            // Do kolumny.
            systemPreviewPanel.Controls.Add(view);
        }

        // Wysokość według wzorów.
        systemPreviewPanel.Height = systemPreviewPanel.Arrange(Math.Max(1, systemPreviewPanel.Width));
        // Widoczny z podpisem.
        systemPreviewPanel.Visible = previewLabel.Visible = true;
    }

    // Chowa podgląd układu i zwalnia jego wzory.
    private void HideSystemPreview()
    {
        // Każdy wzór (kopia listy, bo zwolnienie go usuwa)…
        foreach (Control view in systemPreviewPanel.Controls.Cast<Control>().ToList())
        {
            // …zwalniamy.
            view.Dispose();
        }

        // Niewidoczny.
        systemPreviewPanel.Visible = false;
    }

    // A message about the equation itself marks its place there (position in the text), and a click on it goes there.
    // Pokazuje problem zapisu: opis z propozycją poprawki i miejsce w tekście.
    private void ShowProblem(TaskProblem problem) => ShowProblem(problem.Text, problem.Start);

    // Pokazuje komunikat (z miejscem, gdy jest).
    private void ShowProblem(string message, int? position = null)
    {
        // Miejsce błędu.
        equationEditor.ShowErrorAt(position);
        // Kursor: ręka, gdy jest miejsce.
        problemLabel.Cursor = position is null ? Cursors.Default : Cursors.Hand;
        // Zapamiętujemy.
        Problem = message;
        // Tekst.
        problemLabel.Text = message;
        // Wysokość.
        problemLabel.Height = problemLabel.GetPreferredSize(new Size(Math.Max(1, canvasArea.ClientSize.Width - canvasArea.Padding.Horizontal), 0)).Height + problemLabel.Padding.Vertical;
        // Widoczny.
        problemLabel.Visible = true;
        // Pasek stanu.
        statusLabel.Text = Ui.LaplaceStatusProblem;
    }

    // Ukrywa komunikat.
    private void HideProblem()
    {
        // Bez miejsca błędu.
        equationEditor.ShowErrorAt(null);
        // Puste.
        Problem = "";
        // Pusty tekst.
        problemLabel.Text = "";
        // Niewidoczny.
        problemLabel.Visible = false;
    }

    // One field per order: x(0⁺), x′(0⁺), …; the values already typed stay, conditions typed after commas fill the fields.
    private void UpdateConditions(OdeTask? task)
    {
        // Rząd.
        int order = task?.Equation.Order ?? 0;
        // Niewiadoma.
        string unknown = task?.Equation.Unknown ?? "";
        // Inny rząd albo niewiadoma…
        if (order != _conditionBoxes.Count || unknown != _conditionsUnknown)
        {
            // …zachowane wartości…
            List<string> kept = [.. _conditionBoxes.Select(box => box.Text)];
            // …wstrzymujemy układ…
            conditionsPanel.SuspendLayout();
            // …dla każdego wiersza…
            foreach (Control row in conditionsPanel.Controls.Cast<Control>().Where(c => c != conditionsEmptyLabel).ToList())
            {
                // …usuwamy…
                conditionsPanel.Controls.Remove(row);
                // …zwalniamy.
                row.Dispose();
            }

            // Czyścimy listę.
            _conditionBoxes.Clear();
            // Dla każdego rzędu…
            for (int k = 0; k < order; k++)
            {
                // …nazwa…
                string name = ConditionName(task!.Equation, k);
                // …etykieta…
                var label = new Label
                {
                    // …tekst…
                    Text = name,
                    // …nazwa dla czytników ekranu…
                    AccessibleName = name,
                    // …rozmiar ręczny…
                    AutoSize = false,
                    // …położenie…
                    Bounds = new Rectangle(0, 0, LogicalToDeviceUnits(100), LogicalToDeviceUnits(32)),
                    // …wyrównanie…
                    TextAlign = ContentAlignment.MiddleRight,
                    // …czcionka…
                    Font = new Font("Segoe UI", 12F),
                };
                // …pole…
                var box = new EquationEditor
                {
                    // …nazwa dla czytników ekranu…
                    AccessibleName = name,
                    // …opis…
                    AccessibleDescription = Ui.LaplaceConditionHint,
                    // …podpowiedź…
                    Placeholder = Ui.LaplaceConditionDefault,
                    // …położenie…
                    Location = new Point(LogicalToDeviceUnits(106), 0),
                    // …szerokość…
                    Width = LogicalToDeviceUnits(160),
                    // …czcionka…
                    Font = new Font("Segoe UI", 14F),
                };
                // …zachowana wartość…
                box.Text = k < kept.Count ? kept[k] : "";
                // …klawisze…
                box.KeyDown += field_KeyDown;
                // …zmiana wartości to zmiana zadań…
                box.TextChanged += (_, _) => MarkChanged();
                // …kopiowanie nieudane…
                box.CopyFailed += equationEditor_CopyFailed;
                // …wysokość etykiety…
                label.Height = box.Height;
                // …wiersz…
                var row = new Panel { AccessibleName = name, Size = new Size(LogicalToDeviceUnits(270), box.Height + LogicalToDeviceUnits(2)), Margin = new Padding(0, 2, 0, 2) };
                // …etykieta…
                row.Controls.Add(label);
                // …pole…
                row.Controls.Add(box);
                // …do panelu…
                conditionsPanel.Controls.Add(row);
                // …zapamiętujemy.
                _conditionBoxes.Add(box);
            }

            // Napis pustych warunków.
            conditionsEmptyLabel.Visible = order == 0;
            // Zapamiętujemy niewiadomą.
            _conditionsUnknown = unknown;
            // Wznawiamy.
            conditionsPanel.ResumeLayout();
            // Motyw.
            ApplyTheme();
        }

        // Zadanie.
        _task = task;
    }

    /// <summary>
    /// Conditions typed after a comma in the equation go into their fields and leave the equation, so that every value is
    /// in one place and the fields are what is solved (Ctrl+Z brings the text back). Done when the text is put in, when
    /// the equation field is left and before solving.
    /// </summary>
    /// <returns>True when something was moved.</returns>
    // Przenosi warunki z równania do pól.
    public bool MoveConditionsToFields()
    {
        // Brak warunków, puste miejsce albo błąd…
        if (equationEditor.Document.ConditionsStart() is not { } start
            || equationEditor.Document.HasEmptyPlace
            || !OdeParser.TryParse(equationEditor.Text, out OdeTask? task, out _)
            || task.Conditions.IsEmpty)
        {
            // …fałsz.
            return false;
        }

        // Pola.
        UpdateConditions(task);
        // Przeniesione.
        var moved = new List<string>();
        // Dla każdego warunku…
        foreach ((int k, RationalFunction value) in task.Conditions)
        {
            // …tekst…
            string text = TextFormatter.Format(ParamValue.Signed(value));
            // …do pola…
            _conditionBoxes[k].Text = text;
            // …zapamiętujemy…
            moved.Add(ConditionName(task.Equation, k) + " " + text);
            // …błysk.
            Flash(_conditionBoxes[k]);
        }

        // Tekst przed usunięciem.
        string before = equationEditor.Text;
        // Usuwamy z równania.
        equationEditor.Document.RemoveEndFrom(start);
        // Definicje sygnałów wejściowych (u = …, LRR-014) to nie warunki: wracają do równania tak, jak je wpisano.
        string[] inputs = [.. InputDefinitions(before[Math.Min(equationEditor.Text.Length, before.Length)..], task.Equation.Inputs.Select(input => input.Name))];
        // Są…
        if (inputs.Length > 0)
        {
            // …dopisane po przecinku.
            equationEditor.Document.TypeText(", " + string.Join(", ", inputs));
        }

        // Pasek stanu.
        statusLabel.Text = string.Format(CultureInfo.CurrentCulture, Ui.LaplaceStatusConditionsMovedFormat, string.Join("; ", moved));
        // Sukces.
        return true;
    }

    // Części końca równania (po przecinkach i średnikach poza nawiasami), które definiują sygnał wejściowy: „u = …”, „u(t) = …”.
    private static IEnumerable<string> InputDefinitions(string tail, IEnumerable<string> names)
    {
        // Nazwy sygnałów.
        string[] known = [.. names];
        // Głębokość nawiasów.
        int depth = 0;
        // Początek bieżącej części.
        int from = 0;
        // Każdy znak i koniec tekstu…
        for (int i = 0; i <= tail.Length; i++)
        {
            // …znak (na końcu: separator)…
            char c = i < tail.Length ? tail[i] : ',';
            // …głębokość nawiasów…
            depth += c == '(' ? 1 : c == ')' ? -1 : 0;
            // …separator poza nawiasami…
            if (depth == 0 && c is ',' or ';' or '\n')
            {
                // …zamyka część…
                string part = tail[from..i].Trim();
                // …definicja sygnału (nazwa, potem „(t)” albo od razu „=”)…
                if (known.Any(name => part.StartsWith(name, StringComparison.Ordinal) && part[name.Length..].TrimStart() is var rest && (rest.StartsWith('=') || rest.StartsWith("(t)", StringComparison.Ordinal))))
                {
                    // …zostaje.
                    yield return part;
                }

                // Następna część.
                from = i + 1;
            }
        }
    }

    // A filled field lights up in the accent colour for a moment, so the eye follows the value that moved.
    private static void Flash(EquationEditor box)
    {
        // Zapalone.
        box.IsLit = true;
        // Zegar.
        var timer = new System.Windows.Forms.Timer { Interval = 700 };
        // Po czasie…
        timer.Tick += (_, _) =>
        {
            // …zwalniamy…
            timer.Dispose();
            // …pole istnieje…
            if (!box.IsDisposed)
            {
                // …gasimy.
                box.IsLit = false;
            }
        };
        // Start.
        timer.Start();
    }

    // Wyjście z równania: warunki do pól.
    private void equationEditor_Leave(object? sender, EventArgs e) => MoveConditionsToFields();

    // x(0⁺) =, x′(0⁺) =, x⁽⁴⁾(0⁺) =.
    private static string ConditionName(LinearOde equation, int order)
    {
        // Kreski pochodnej.
        string marks = order switch
        {
            // Bez.
            0 => "",
            // Jedna.
            1 => "′",
            // Dwie.
            2 => "″",
            // Trzy.
            3 => "‴",
            // Więcej: liczba w nawiasie.
            _ => "⁽" + string.Concat(order.ToString(CultureInfo.InvariantCulture).Select(d => "⁰¹²³⁴⁵⁶⁷⁸⁹"[d - '0'])) + "⁾",
        };
        // Nazwa.
        return string.Format(CultureInfo.CurrentCulture, Ui.LaplaceConditionFormat, equation.Unknown + marks);
    }

    // Pokazuje wyniki.
    private void ShowResults(StackPanel content)
    {
        // Stare.
        StackPanel old = _results;
        // Nowe.
        _results = content;
        // Wstrzymujemy układ.
        resultsPanel.SuspendLayout();
        // Czyścimy.
        resultsPanel.Controls.Clear();
        // Dodajemy.
        resultsPanel.Controls.Add(content);
        // Zwalniamy.
        old.Dispose();
        // Motyw.
        ApplyTheme();
        // Układ.
        ArrangeResults();
        // Wznawiamy.
        resultsPanel.ResumeLayout();
        // Na górę.
        resultsPanel.AutoScrollPosition = Point.Empty;
    }

    // Układa wyniki.
    private void ArrangeResults()
    {
        // Brak…
        if (!resultsPanel.Controls.Contains(_results))
        {
            // …koniec.
            return;
        }

        // Szerokość.
        int width = Math.Max(1, resultsPanel.ClientSize.Width);
        // Układamy.
        _results.Arrange(width);
        // Wyższe niż panel…
        if (_results.Height > resultsPanel.ClientSize.Height && _results.Width <= width)
        {
            // …węższe o pasek.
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
