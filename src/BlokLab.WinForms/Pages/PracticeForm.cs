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

namespace BlokLab.WinForms.Pages;

/// <summary>
/// The „Ćwiczenia” window: the student draws a task of the chosen level (<see cref="PracticeSession"/>), types the transfer function Y/U,
/// gets a verdict in Polish, and may look at the key step by step (then the task does not score). It shows how many tasks were solved.
/// </summary>
public sealed partial class PracticeForm : Form
{
    private StackPanel _results = new();
    private DiagramCanvas? _canvas;

    /// <summary>A window in <paramref name="palette"/> with a session starting at <paramref name="startSeed"/>.</summary>
    public PracticeForm(ThemePalette palette, int startSeed = 1)
    {
        ArgumentNullException.ThrowIfNull(palette);
        Session = new PracticeSession(ProblemLevel.Easy, startSeed);
        Font = new Font(Theme.UiFontFamily, 9F);
        InitializeComponent();
        Icon = AppIcon.Load();
        headingLabel.Font = new Font(Theme.UiFontFamily, 16F, FontStyle.Bold);
        answerTextBox.Font = new Font(Theme.CodeFontFamily, 10F);
        levelLabel.Size = new Size(levelLabel.PreferredWidth, levelComboBox.Height);
        levelLabel.Margin = levelComboBox.Margin;
        emptyLabel.Font = new Font(Theme.UiFontFamily, 11F);
        resultsPanel.Controls.Add(_results);
        levelComboBox.SelectedIndex = 0;
        levelComboBox.SelectedIndexChanged += (_, _) => Session.Level = Level;
        Palette = palette;
        UpdateScore();
        Theme.Apply(this, palette);
    }

    /// <summary>The colours of the window.</summary>
    public ThemePalette Palette { get; }

    /// <summary>The session with the counters.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public PracticeSession Session { get; }

    /// <summary>The level chosen in the list.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ProblemLevel Level
    {
        get => (ProblemLevel)Math.Max(0, levelComboBox.SelectedIndex);
        set => levelComboBox.SelectedIndex = (int)value;
    }

    /// <summary>The answer typed in the box.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Answer
    {
        get => answerTextBox.Text;
        set => answerTextBox.Text = value;
    }

    /// <summary>The „Nowe zadanie” button.</summary>
    [Browsable(false)]
    public Button NewButton => newButton;

    /// <summary>The „Sprawdź” button.</summary>
    [Browsable(false)]
    public Button CheckButton => checkButton;

    /// <summary>The „Pokaż klucz” button.</summary>
    [Browsable(false)]
    public Button KeyButton => keyButton;

    /// <summary>The canvas with the diagram of the task (null before the first task).</summary>
    [Browsable(false)]
    public DiagramCanvas? Picture => _canvas;

    /// <summary>The line with the verdict (empty before the first answer).</summary>
    [Browsable(false)]
    public string Verdict => verdictLabel.Text;

    /// <summary>The line with the score, for example „Poprawne: 1 z 3”.</summary>
    [Browsable(false)]
    public string Score => scoreLabel.Text;

    /// <summary>Every text shown in the key (for tests and screen readers).</summary>
    [Browsable(false)]
    public IEnumerable<string> Texts => Descendants(_results).Select(control => control switch
    {
        MathView { Node: { } node } => BlokLab.Algebra.Display.TextFormatter.Format(node),
        _ => control.Text,
    }).Where(text => !string.IsNullOrEmpty(text));

    /// <summary>The hint shown in the picture area before the first task.</summary>
    internal Label EmptyHint => emptyLabel;

    /// <summary>The label of the level list.</summary>
    internal Label LevelLabel => levelLabel;

    /// <summary>The list of levels.</summary>
    internal ComboBox LevelList => levelComboBox;

    /// <summary>Draws the next task of the chosen level (what „Nowe zadanie” does).</summary>
    public void NewProblem()
    {
        Session.Level = Level;
        GeneratedProblem problem = Session.NewProblem();
        var state = new EditorState(Ui.EditorTexts);
        state.Load(problem.Diagram, Ui.PracticePictureLabel);
        DiagramCanvas? old = _canvas;
        _canvas = new DiagramCanvas(state) { ReadOnly = true, Dock = DockStyle.Fill, AccessibleName = Ui.PracticePictureLabel };
        _canvas.ApplyTheme(Palette);
        picturePanel.Controls.Add(_canvas);
        emptyLabel.Visible = false;
        if (old is not null)
        {
            picturePanel.Controls.Remove(old);
            old.Dispose();
        }

        answerTextBox.Clear();
        verdictLabel.Text = string.Empty;
        Show(new StackPanel());
        UpdateScore();
    }

    // Worksheets take seeds far from the ones of the session, so a printed task is not the one on the screen.
    private const int WorksheetSeeds = 100_000;
    private int _worksheets;

    /// <summary>The „Arkusz do druku” button.</summary>
    public Button WorksheetButton => worksheetButton;

    /// <summary>The worksheet of the chosen level (GEN-003): <see cref="Ui.WorksheetTasks"/> new tasks (another set on every call), then the key on a new page.</summary>
    public Printing.SolutionPrintDocument Worksheet()
    {
        var problems = Printing.WorksheetPrintModel.Draw(Level, Ui.WorksheetTasks, WorksheetSeeds + (_worksheets++ * Printing.WorksheetPrintModel.MaximumTasks));
        return new Printing.SolutionPrintDocument(Printing.WorksheetPrintModel.Build(problems), Ui.WorksheetDocumentName);
    }

    /// <summary>Checks the typed answer (what „Sprawdź” does) and shows the verdict.</summary>
    /// <returns>The verdict, or null when there is no task yet.</returns>
    public AnswerCheck? CheckAnswer()
    {
        if (Session.Current is null)
        {
            verdictLabel.Text = Ui.PracticeNoTask;
            return null;
        }

        bool keyShown = Session.KeyShown;
        AnswerCheck check = Session.Submit(Answer);
        verdictLabel.Text = check.IsCorrect
            ? (keyShown ? Ui.PracticeCorrectKeyShown : Ui.PracticeCorrect)
            : check.Message + (check.Hint is null ? string.Empty : " " + check.Hint);
        UpdateScore();
        return check;
    }

    /// <summary>Shows the key step by step (what „Pokaż klucz” does); the task will not score.</summary>
    public void ShowKey()
    {
        if (Session.Current is null)
        {
            verdictLabel.Text = Ui.PracticeNoTask;
            return;
        }

        GeneratedProblem problem = Session.ShowKey();
        var content = new StackPanel { AccessibleName = Ui.PracticeKeyTitle, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(3))) };
        Solution solution = ReductionSolution.Build(problem.Diagram, problem.InputName, problem.OutputName);
        SolutionContent.Add(content, solution, WindowsClipboard.SetText, null);
        Show(content);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.Apply(this, Palette);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Arrange();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Icon?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void newButton_Click(object? sender, EventArgs e) => NewProblem();

    private void worksheetButton_Click(object? sender, EventArgs e)
    {
        using Printing.SolutionPrintDocument document = Worksheet();
        using var preview = new PrintPreviewDialog { Document = document, UseAntiAlias = true, Width = 900, Height = 1000 };
        _ = preview.ShowDialog(this);
    }

    private void checkButton_Click(object? sender, EventArgs e) => CheckAnswer();

    private void keyButton_Click(object? sender, EventArgs e) => ShowKey();

    private void UpdateScore() => scoreLabel.Text = string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.PracticeScore, Session.Correct, Session.Asked);

    private void Show(StackPanel content)
    {
        StackPanel old = _results;
        _results = content;
        resultsPanel.SuspendLayout();
        resultsPanel.Controls.Add(content);
        resultsPanel.Controls.Remove(old);
        old.Dispose();
        SolutionPanel.Style(content, Palette);
        Arrange();
        resultsPanel.ResumeLayout();
    }

    private void Arrange()
    {
        int width = Math.Max(1, resultsPanel.ClientSize.Width);
        _results.Arrange(width);
        if (_results.Height > resultsPanel.ClientSize.Height && _results.Width <= width)
        {
            _results.Arrange(Math.Max(1, width - SystemInformation.VerticalScrollBarWidth));
        }

        _results.Location = new Point(resultsPanel.AutoScrollPosition.X, resultsPanel.AutoScrollPosition.Y);
    }

    private static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (Control nested in Descendants(child))
            {
                yield return nested;
            }
        }
    }
}
