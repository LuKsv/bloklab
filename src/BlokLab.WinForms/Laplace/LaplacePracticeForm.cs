// Biblioteka z atrybutami dla projektanta; potem generator zadań i motywy.
using System.ComponentModel;
using BlokLab.Engine.Laplace.Generator;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw działu Laplace’a.
namespace BlokLab.WinForms.Laplace;

/// <summary>
/// Zadanie → Ćwiczenia in the Laplace section (LDZ-022): a task from the generator at the chosen level, the box „Twój wynik
/// f(t) = …”, „Sprawdź” (the same function by the transform, exactly; on a mistake the diagnosis of LRR-021) and „Pokaż
/// rozwiązanie”, which asks the section window to solve the task (<see cref="SolutionRequested"/>); the counter of the session.
/// </summary>
// Okno ćwiczeń działu Laplace’a; klasa częściowa, dziedziczy po Form.
public sealed partial class LaplacePracticeForm : Form
{
    // Ile podpowiedzi pokazano przy bieżącym zadaniu.
    private int _hints;

    /// <summary>A window in <paramref name="palette"/> whose tasks start at <paramref name="startSeed"/>.</summary>
    // Konstruktor.
    public LaplacePracticeForm(ThemePalette palette, int startSeed = 1)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Sesja z ziarnem.
        Session = new LaplacePracticeSession(LaplaceTaskLevel.Easy, startSeed);
        // Czcionka okna.
        Font = new Font(Theme.UiFontFamily, 10F);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Ikona.
        Icon = AppIcon.Load();
        // Czcionka nagłówka.
        headingLabel.Font = new Font(Theme.UiFontFamily, 16F, FontStyle.Bold);
        // Czcionka zadania.
        taskLabel.Font = new Font(Theme.CodeFontFamily, 13F);
        // Czcionka odpowiedzi.
        answerTextBox.Font = new Font(Theme.CodeFontFamily, 11F);
        // Czcionka kroku.
        stepTextBox.Font = new Font(Theme.CodeFontFamily, 11F);
        // Poziom łatwy.
        levelComboBox.SelectedIndex = 0;
        // Pierwszy rodzaj kroku.
        stepKindComboBox.SelectedIndex = 0;
        // Zmiana poziomu zmienia następne zadania.
        levelComboBox.SelectedIndexChanged += (_, _) => Session.Level = Level;
        // Paleta.
        Palette = palette;
        // Licznik.
        UpdateScore();
        // Motyw.
        Theme.Apply(this, palette);
    }

    /// <summary>Raised by „Pokaż rozwiązanie” with the text of the task, to be solved in the section window.</summary>
    // Zdarzenie: pokaż rozwiązanie zadania.
    public event EventHandler<string>? SolutionRequested;

    /// <summary>The colours of the window.</summary>
    // Paleta.
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ThemePalette Palette { get; }

    /// <summary>The session with the counters.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (sesja).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public LaplacePracticeSession Session { get; }

    /// <summary>The level chosen in the list.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (poziom).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public LaplaceTaskLevel Level
    {
        // Odczyt.
        get => (LaplaceTaskLevel)Math.Max(0, levelComboBox.SelectedIndex);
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

    /// <summary>The kind of the intermediate result chosen in the list.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (rodzaj kroku).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public LaplaceStepKind StepKind
    {
        // Odczyt.
        get => (LaplaceStepKind)Math.Max(0, stepKindComboBox.SelectedIndex);
        // Zapis.
        set => stepKindComboBox.SelectedIndex = (int)value;
    }

    /// <summary>The intermediate result typed in the step box.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (krok).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Step
    {
        // Odczyt.
        get => stepTextBox.Text;
        // Zapis.
        set => stepTextBox.Text = value;
    }

    /// <summary>The verdict on the step (empty before the first check).</summary>
    // Atrybut: projektant tego nie pokazuje (werdykt kroku).
    [Browsable(false)]
    public string StepVerdict => stepVerdictLabel.Text;

    /// <summary>The hint shown (empty before „Podpowiedź”).</summary>
    // Atrybut: projektant tego nie pokazuje (podpowiedź).
    [Browsable(false)]
    public string Hint => hintLabel.Text;

    /// <summary>The „Podpowiedź” button.</summary>
    // Atrybut: projektant tego nie pokazuje (przycisk podpowiedzi).
    [Browsable(false)]
    public Button HintButton => hintButton;

    /// <summary>The „Sprawdź krok” button.</summary>
    // Atrybut: projektant tego nie pokazuje (przycisk kroku).
    [Browsable(false)]
    public Button CheckStepButton => checkStepButton;

    /// <summary>The text of the task shown.</summary>
    // Atrybut: projektant tego nie pokazuje (zadanie).
    [Browsable(false)]
    public string TaskText => taskLabel.Text;

    /// <summary>The label before the answer box („Twój wynik f(t) =” or „x(t) =”).</summary>
    // Atrybut: projektant tego nie pokazuje (etykieta odpowiedzi).
    [Browsable(false)]
    public string AnswerCaption => answerLabel.Text;

    /// <summary>The verdict with the diagnosis (empty before the first answer).</summary>
    // Atrybut: projektant tego nie pokazuje (werdykt).
    [Browsable(false)]
    public string Verdict => verdictLabel.Text;

    /// <summary>The counter, for example „Poprawne: 1 z 3”.</summary>
    // Atrybut: projektant tego nie pokazuje (licznik).
    [Browsable(false)]
    public string Score => scoreLabel.Text;

    /// <summary>The „Nowe zadanie” button.</summary>
    // Atrybut: projektant tego nie pokazuje (przycisk „Nowe”).
    [Browsable(false)]
    public Button NewButton => newButton;

    /// <summary>The „Sprawdź” button.</summary>
    // Atrybut: projektant tego nie pokazuje (przycisk „Sprawdź”).
    [Browsable(false)]
    public Button CheckButton => checkButton;

    /// <summary>The „Pokaż rozwiązanie” button.</summary>
    // Atrybut: projektant tego nie pokazuje (przycisk rozwiązania).
    [Browsable(false)]
    public Button SolutionButton => solutionButton;

    /// <summary>Starts the next task of the chosen level.</summary>
    // Nowe zadanie.
    public void NewTask()
    {
        // Zadanie z sesji.
        GeneratedLaplaceTask task = Session.NewTask();
        // Treść.
        taskLabel.Text = task.Text;
        // Etykieta odpowiedzi według rodzaju.
        answerLabel.Text = task.Kind == GeneratedTaskKind.Original ? Ui.LaplacePracticeAnswerOriginal : Ui.LaplacePracticeAnswerEquation;
        // Ta sama nazwa dla czytnika ekranu.
        answerTextBox.AccessibleName = answerLabel.Text;
        // Puste pole.
        answerTextBox.Clear();
        // Bez werdyktu.
        verdictLabel.Text = "";
        // Bez podpowiedzi.
        (_hints, hintLabel.Text) = (0, "");
        // Bez kroku.
        stepTextBox.Clear();
        // Bez werdyktu kroku.
        stepVerdictLabel.Text = "";
        // Równanie zaczyna się od X(s), oryginał od rozkładu.
        StepKind = task.Kind == GeneratedTaskKind.Equation ? LaplaceStepKind.Transform : LaplaceStepKind.Decomposition;
        // Licznik.
        UpdateScore();
        // Kursor w polu odpowiedzi.
        answerTextBox.Focus();
    }

    /// <summary>Checks the typed answer and shows the verdict.</summary>
    // Sprawdza odpowiedź.
    public void CheckAnswer()
    {
        // Bez zadania…
        if (Session.Current is null)
        {
            // …podpowiedź.
            verdictLabel.Text = Ui.LaplacePracticeNoTask;
            // Koniec.
            return;
        }

        // Sprawdzenie.
        LaplaceAnswerCheck check = Session.Submit(Answer);
        // Werdykt, z uwagą, gdy rozwiązanie było pokazane.
        verdictLabel.Text = check.Message + (check.IsCorrect && Session.SolutionShown ? Ui.LaplacePracticeSolutionShown : "");
        // Kolor: dobrze, źle.
        verdictLabel.ForeColor = check.IsCorrect ? Palette.Text : Palette.ErrorText;
        // Licznik.
        UpdateScore();
    }

    /// <summary>Checks the intermediate result typed in the step box (LDZ-023): „dobrze” or the difference, not the next step.</summary>
    // Sprawdza krok.
    public void CheckStep()
    {
        // Bez zadania…
        if (Session.Current is not { } task)
        {
            // …podpowiedź.
            stepVerdictLabel.Text = Ui.LaplacePracticeNoTask;
            // Koniec.
            return;
        }

        // Sprawdzenie.
        LaplaceStepCheck check = LaplaceStepChecker.Check(task, StepKind, Step);
        // Werdykt.
        stepVerdictLabel.Text = check.Message;
        // Kolor: dobrze, źle.
        stepVerdictLabel.ForeColor = check.IsCorrect ? Palette.Text : Palette.ErrorText;
    }

    /// <summary>Shows the next level of the hint (1, 2, 3; then the last stays): the rule and its general formula, no result.</summary>
    // Następna podpowiedź.
    public void ShowHint()
    {
        // Bez zadania…
        if (Session.Current is not { } task)
        {
            // …podpowiedź, co zrobić.
            hintLabel.Text = Ui.LaplacePracticeNoTask;
            // Koniec.
            return;
        }

        // Następny poziom (najwyżej ostatni).
        _hints = Math.Min(_hints + 1, LaplaceHints.Levels);
        // Treść z poziomem.
        hintLabel.Text = string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.LaplacePracticeHintText, _hints, LaplaceHints.Levels, LaplaceHints.For(task, _hints));
    }

    /// <summary>Marks the solution as shown and asks the section window to solve the task.</summary>
    // Pokazuje rozwiązanie.
    public void ShowSolution()
    {
        // Bez zadania…
        if (Session.Current is null)
        {
            // …podpowiedź.
            verdictLabel.Text = Ui.LaplacePracticeNoTask;
            // Koniec.
            return;
        }

        // Rozwiązanie pokazane (punkt się nie liczy).
        GeneratedLaplaceTask task = Session.ShowSolution();
        // Okno działu je rozwiązuje.
        SolutionRequested?.Invoke(this, task.Text);
    }

    // Licznik „Poprawne: k z n”.
    private void UpdateScore() => scoreLabel.Text = string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.LaplacePracticeScore, Session.Correct, Session.Asked);

    // Kliknięcie „Nowe zadanie”.
    private void newButton_Click(object? sender, EventArgs e) => NewTask();

    // Kliknięcie „Sprawdź” (także Enter).
    private void checkButton_Click(object? sender, EventArgs e) => CheckAnswer();

    // Kliknięcie „Sprawdź krok”.
    private void checkStepButton_Click(object? sender, EventArgs e) => CheckStep();

    // Kliknięcie „Podpowiedź”.
    private void hintButton_Click(object? sender, EventArgs e) => ShowHint();

    // Kliknięcie „Pokaż rozwiązanie”.
    private void solutionButton_Click(object? sender, EventArgs e) => ShowSolution();
}
