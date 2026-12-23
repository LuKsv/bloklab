using System.ComponentModel;
using System.Globalization;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Editing.Equations;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Theming;
using Microsoft.Win32;

namespace BlokLab.WinForms.Laplace;

/// <summary>
/// The window of the section „Transformata Laplace’a”: the user types a linear differential equation of any order, fills
/// in the initial conditions (one field per order, made from the equation as it is typed) and presses Enter; the solution
/// appears on the right step by step as in the classes (<see cref="OdeSolver"/>). The toolbox above the equation inserts
/// fractions, powers, functions and derivatives like the equation editor of Word; the preview shows how the program reads
/// the equation and which letter is the unknown and which are parameters. The menu „Przykłady” holds the tasks of the set.
/// Built in the Visual Studio form designer (<c>LaplaceForm.Designer.cs</c>); this file holds the behaviour.
/// </summary>
public partial class LaplaceForm : SectionShell, Settings.ISettingsHost
{
    private readonly List<EquationEditor> _conditionBoxes = [];
    private readonly Settings.LaplaceWindowSettingsStore? _settings;

    /// <summary>The narrowest the task part and the solution part may be (at 96 DPI).</summary>
    public const int MinimumPartWidth = 360;
    private StackPanel _results = new();
    private OdeTask? _task;
    private string _conditionsUnknown = "";
    private string _unknown = "x";
    private ThemeMode? _themeChoice;

    /// <summary>The place for the cursor (and for the selected text) in a template of the toolbox.</summary>
    public const char Slot = '▯';

    /// <summary>A window in the colours of the system theme (also what the designer creates).</summary>
    public LaplaceForm()
        : this(Theme.SystemPrefersDark() ? Theme.Dark : Theme.Light)
    {
    }

    /// <summary>A window in <paramref name="palette"/>.</summary>
    public LaplaceForm(ThemePalette palette)
        : this(palette, null)
    {
    }

    /// <summary>A window in <paramref name="palette"/> that remembers its place, size and parts in <paramref name="settings"/>.</summary>
    public LaplaceForm(ThemePalette palette, Settings.LaplaceWindowSettingsStore? settings)
    {
        ArgumentNullException.ThrowIfNull(palette);
        _settings = settings;
        InitializeComponent();
        Palette = palette;
        Icon = AppIcon.Load();
        previewView.Visible = previewLabel.Visible = false;
        // A formula view names itself after its formula; without one it keeps the name of the bar.
        resultView.AccessibleName = Ui.LaplaceResultBar;
        GreekMenu = BuildGreekMenu();
        ApplyTheme();
        ActiveControl = equationEditor;
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        UpdateSolveState();
        canvasArea.Resize += (_, _) => FitTexts();
        FitTexts();
    }

    /// <summary>The letters of the button „α β …”, in its list.</summary>
    public static IReadOnlyList<char> MoreGreekLetters { get; } = ['ζ', 'β', 'γ', 'δ', 'λ', 'μ', 'φ', 'σ', 'ψ', 'Ω'];

    /// <summary>The list of the button „α β …”: one item for each of <see cref="MoreGreekLetters"/>.</summary>
    [Browsable(false)]
    public ContextMenuStrip GreekMenu { get; }

    /// <summary>The examples of the menu „Przykłady”: the item and the task it puts into the window.</summary>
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
        (firstButton, _unknown + "'"),
        (secondButton, _unknown + "''"),
        (thirdButton, _unknown + "'''"),
        (functionButton, _unknown + "(t)"),
        (omegaButton, "ω"),
        (alphaButton, "α"),
        (tauButton, "τ"),
    ];

    /// <summary>The line under the preview: the unknown and the parameters (empty while the equation is not read).</summary>
    [Browsable(false)]
    public string Variables { get; private set; } = "";

    /// <summary>The colours of the window.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ThemePalette Palette { get; private set; }

    /// <summary>The equation as typed.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string EquationText
    {
        get => equationEditor.Text;
        set
        {
            equationEditor.Text = value;
            MoveConditionsToFields();
        }
    }

    /// <summary>The share of the task part in thousandths of the width of both parts.</summary>
    [Browsable(false)]
    public int LeftShare
    {
        get
        {
            int both = workspace.Width - workspace.SplitterWidth;
            return both <= 0 ? 0 : (int)Math.Round(workspace.SplitterDistance * 1000.0 / both);
        }
    }

    /// <summary>The width of the task part in pixels.</summary>
    [Browsable(false)]
    public int LeftWidth => workspace.SplitterDistance;

    /// <summary>The width of the solution part in pixels.</summary>
    [Browsable(false)]
    public int RightWidth => workspace.Width - workspace.SplitterDistance - workspace.SplitterWidth;

    /// <summary>Puts the splitter at <paramref name="share"/> thousandths of the width, keeping both parts at least <see cref="MinimumPartWidth"/> wide.</summary>
    public void SetLeftShare(int share)
    {
        int both = workspace.Width - workspace.SplitterWidth;
        int minimum = LogicalToDeviceUnits(MinimumPartWidth);
        int wanted = (int)Math.Round(both * Math.Clamp(share, 0, 1000) / 1000.0);
        workspace.SplitterDistance = Math.Max(minimum, Math.Min(wanted, both - minimum));
    }

    /// <summary>What the window would remember now.</summary>
    public Settings.LaplaceWindowSettings CurrentSettings()
    {
        Rectangle bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        return new Settings.LaplaceWindowSettings(bounds.Left, bounds.Top, bounds.Width, bounds.Height, WindowState == FormWindowState.Maximized, LeftShare);
    }

    /// <summary>Puts the window as <paramref name="saved"/> says; a position off every screen is ignored.</summary>
    public void Restore(Settings.LaplaceWindowSettings saved)
    {
        ArgumentNullException.ThrowIfNull(saved);
        var bounds = new Rectangle(saved.Left, saved.Top, saved.Width, saved.Height);
        if (bounds.Width >= MinimumSize.Width && bounds.Height >= MinimumSize.Height
            && Screen.AllScreens.Any(screen => screen.WorkingArea.IntersectsWith(bounds)))
        {
            StartPosition = FormStartPosition.Manual;
            Bounds = bounds;
        }

        if (saved.Maximized)
        {
            WindowState = FormWindowState.Maximized;
        }

        if (saved.LeftShare > 0)
        {
            SetLeftShare(saved.LeftShare);
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        int minimum = LogicalToDeviceUnits(MinimumPartWidth);
        workspace.Panel1MinSize = minimum;
        workspace.Panel2MinSize = minimum;
        if (_settings?.Load() is { } saved)
        {
            Restore(saved);
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (!e.Cancel)
        {
            _settings?.Save(CurrentSettings());
        }
    }

    /// <summary>True when the heading „Podgląd …” is shown (only together with a preview).</summary>
    [Browsable(false)]
    public bool PreviewHeadingShown => previewLabel.Visible;

    /// <summary>The headings and the descriptions of the left part that are shown (they start at one left edge).</summary>
    [Browsable(false)]
    public IEnumerable<Control> LeftTexts => new Control[] { equationLabel, syntaxLabel, previewLabel, variablesLabel, problemLabel, conditionsLabel, conditionsEmptyLabel }.Where(control => control.Visible);

    /// <summary>The button „Rozwiąż (Enter)” at the bottom of the left part (it stays there while the part scrolls).</summary>
    [Browsable(false)]
    public Button SolveButton => solveActionButton;

    /// <summary>The left part with the equation and the conditions; it scrolls when they do not fit.</summary>
    [Browsable(false)]
    public Panel TaskArea => canvasArea;

    /// <summary>The field of the equation (drawn like on paper, with fractions and exponents).</summary>
    [Browsable(false)]
    public EquationEditor EquationBox => equationEditor;

    /// <summary>
    /// The fields of the initial conditions x(0⁺), x′(0⁺), … (as many as the order of the equation): small equation fields
    /// with fractions and parameters drawn as on paper.
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<EquationEditor> ConditionBoxes => _conditionBoxes;

    /// <summary>The message about a mistake in the task (empty when there is none).</summary>
    [Browsable(false)]
    public string Problem { get; private set; } = "";

    /// <summary>The text shown in the solution panel while there is no solution.</summary>
    [Browsable(false)]
    public string SolutionPlaceholder => solutionEmptyLabel.Text;

    /// <summary>The last solution, or null.</summary>
    [Browsable(false)]
    public OdeSolution? LastSolution { get; private set; }

    /// <summary>Every text shown in the solution: the pinned result, then the steps (formulas as plain text), for tests and screen readers.</summary>
    [Browsable(false)]
    public IEnumerable<string> SolutionTexts => (PinnedResult is { } pinned ? [TextFormatter.Format(pinned)] : Array.Empty<string>()).Concat(StepTexts);

    /// <summary>The texts of the steps alone (without the pinned result).</summary>
    [Browsable(false)]
    public IEnumerable<string> StepTexts => Descendants(_results).Select(control => control switch
    {
        Formulas.MathView { Node: { } node } => TextFormatter.Format(node),
        _ => control.Text,
    }).Where(text => !string.IsNullOrEmpty(text));

    /// <summary>What a button of the toolbox does: a fraction with the bar, a raised exponent, or characters with the caret at <see cref="Slot"/>.</summary>
    public void UseTool(Button button)
    {
        ArgumentNullException.ThrowIfNull(button);
        if (button == fractionButton)
        {
            equationEditor.InsertFraction();
        }
        else if (button == powerButton)
        {
            equationEditor.InsertPower();
        }
        else if (button == expButton)
        {
            equationEditor.InsertTemplate("e", Slot);
            equationEditor.InsertPower();
        }
        else if (Tools.FirstOrDefault(tool => tool.Button == button).Template is { } template)
        {
            equationEditor.InsertTemplate(template, Slot);
        }

        equationEditor.Focus();
    }

    /// <summary>Puts <paramref name="task"/> (equation with conditions after commas) into the window and solves it.</summary>
    /// <returns>True when it was solved.</returns>
    public bool ShowExample(string task)
    {
        ArgumentNullException.ThrowIfNull(task);
        EquationText = task;
        return Solve();
    }

    /// <summary>Reads the equation and the conditions, solves and shows the steps or what is wrong (what Enter does).</summary>
    /// <returns>True when the equation was solved.</returns>
    public bool Solve()
    {
        if (equationEditor.Document.HasEmptyPlace)
        {
            ShowProblem(Ui.LaplaceEmptyPlace);
            return false;
        }

        MoveConditionsToFields();
        if (!OdeParser.TryParse(equationEditor.Text, out OdeTask? task, out ParseError? error))
        {
            ShowProblem(error.Message, error.Position);
            return false;
        }

        UpdateConditions(task);
        var values = new List<RationalFunction>();
        var notGiven = new List<int>();
        for (int k = 0; k < _conditionBoxes.Count; k++)
        {
            if (string.IsNullOrWhiteSpace(_conditionBoxes[k].Text))
            {
                notGiven.Add(k);
            }

            if (!OdeParser.TryParseValue(_conditionBoxes[k].Text, out RationalFunction value, out ParseError? valueError))
            {
                ShowProblem(string.Format(CultureInfo.CurrentCulture, Ui.LaplaceConditionErrorFormat, ConditionName(task.Equation, k), valueError.Message));
                _conditionBoxes[k].Focus();
                return false;
            }

            values.Add(value);
        }

        if (!OdeSolver.TrySolve(task.Equation, values, notGiven, out OdeSolution? solution, out string? solveError))
        {
            ShowProblem(solveError);
            return false;
        }

        solution = solution.WithTypedEquation(task.Typed);

        HideProblem();
        LastSolution = solution;
        var content = new StackPanel { AccessibleName = Ui.LaplaceSolutionLabel, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(3))) };
        // The result is framed in its step and pinned above the steps, not repeated after them.
        SolutionContent.Add(content, solution.Solution, WindowsClipboard.SetText, null, resultAtTheEnd: false);
        ShowResultBar(solution.Solution.Result);
        ShowResults(content);
        statusLabel.Text = Ui.LaplaceStatusSolved;
        return true;
    }

    /// <summary>Colours the window in <paramref name="palette"/>.</summary>
    public void ApplyPalette(ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        Palette = palette;
        ApplyTheme();
    }

    /// <summary>
    /// The chosen theme; null keeps the palette given to the window. Setting it recolours the window at once, and with
    /// „Systemowy” the window follows Windows when its theme (or high contrast) changes.
    /// </summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ThemeMode? ThemeChoice
    {
        get => _themeChoice;
        set
        {
            _themeChoice = value;
            if (value is { } mode)
            {
                ApplyPalette(Theme.Resolve(mode, SystemPrefersDark()));
            }
        }
    }

    ThemeMode Settings.ISettingsHost.ThemeMode
    {
        get => _themeChoice ?? ThemeMode.System;
        set => ThemeChoice = value;
    }

    Start.StartSection Settings.ISettingsHost.Section => Start.StartSection.Laplace;

    /// <summary>The id of the section opened at the start without the choice screen (Ustawienia, the start screen's box), or null.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? AlwaysSection { get; set; }

    /// <summary>Puts the settings of the window back to their defaults: the system theme, the choice screen at the start.</summary>
    public void ResetSettings()
    {
        ThemeChoice = ThemeMode.System;
        AlwaysSection = null;
    }

    /// <summary>Opens the settings window (Plik → Ustawienia); the changes apply at once.</summary>
    public void ShowSettings()
    {
        using var window = new Settings.SettingsForm(this);
        window.ShowDialog(this);
    }

    private void settingsMenuItem_Click(object? sender, EventArgs e) => ShowSettings();

    /// <summary>Whether Windows prefers dark apps now (replaced in tests).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Func<bool> SystemPrefersDark { get; set; } = Theme.SystemPrefersDark;

    /// <summary>The system theme has changed: a window that follows it takes the new palette.</summary>
    internal void FollowSystemTheme()
    {
        if (!IsDisposed && _themeChoice is { } mode && (mode == ThemeMode.System || SystemInformation.HighContrast || Palette.HighContrast))
        {
            ApplyPalette(Theme.Resolve(mode, SystemPrefersDark()));
        }
    }

    private void OnUserPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Accessibility or UserPreferenceCategory.Color && IsHandleCreated && !IsDisposed)
        {
            BeginInvoke(FollowSystemTheme);
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyTheme();
    }

    // The common colours, then the tagged labels (muted hints, the problem in red) of the three parts.
    private void ApplyTheme()
    {
        Theme.Apply(this, Palette);
        SolutionPanel.Style(canvasArea, Palette);
        solveBar.BackColor = canvasArea.BackColor;
        SolutionPanel.Style(workspace.Panel2, Palette);
        // The menu of more Greek letters is not a child of the window.
        Theme.Apply(GreekMenu, Palette);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            Icon?.Dispose();
            toolTip.Dispose();
            GreekMenu.Dispose();
        }

        base.Dispose(disposing);
    }

    // The preview and the fields of the conditions follow the equation as it is typed.
    private void equationEditor_TextChanged(object? sender, EventArgs e)
    {
        ShowEquationState();
        KeepTaskOrder();
        UpdateSolveState();
    }

    // Parts that are shown again can move in the list of the task area; they are put back in the order of the designer
    // (the last docks at the top), so the heading „Podgląd” always stays above the preview.
    private void KeepTaskOrder()
    {
        Control[] order = [conditionsPanel, conditionsLabel, problemLabel, variablesLabel, previewView, previewLabel, syntaxLabel, equationEditor, toolboxPanel, equationLabel];
        for (int i = 0; i < order.Length; i++)
        {
            if (canvasArea.Controls.GetChildIndex(order[i]) != i)
            {
                canvasArea.Controls.SetChildIndex(order[i], i);
            }
        }
    }

    /// <summary>The parts of the task from the top down, as they are laid out (for tests).</summary>
    [Browsable(false)]
    public IEnumerable<Control> TaskPartsFromTop => canvasArea.Controls.Cast<Control>().Where(control => control.Visible).OrderBy(control => control.Top);

    /// <summary>True when „Rozwiąż” can be pressed: the equation is typed, has no empty places and is read without a mistake.</summary>
    [Browsable(false)]
    public bool CanSolve => solveActionButton.Enabled;

    /// <summary>Why „Rozwiąż” is grey, or what it does when it is not (its hint).</summary>
    [Browsable(false)]
    public string SolveHint => solveMenuItem.ToolTipText ?? "";

    // The descriptions of the left part are as high as their wrapped text, so no line is cut off.
    private void FitTexts()
    {
        foreach (Label label in new[] { syntaxLabel, conditionsEmptyLabel })
        {
            int width = Math.Max(1, canvasArea.ClientSize.Width - canvasArea.Padding.Horizontal - label.Padding.Horizontal - label.Margin.Horizontal);
            // The label measures itself as it draws (its own wrapping and padding).
            label.Height = label.GetPreferredSize(new Size(width + label.Padding.Horizontal, 0)).Height + LogicalToDeviceUnits(2);
            if (label == conditionsEmptyLabel)
            {
                label.Width = width;
            }
        }
    }

    // The button and the menu item follow the equation: grey with the reason in the hint.
    private void UpdateSolveState()
    {
        string? why = string.IsNullOrWhiteSpace(equationEditor.Text) ? Ui.LaplaceSolveWhyEmpty
            : equationEditor.Document.HasEmptyPlace ? Ui.LaplaceSolveWhyPlace
            : _task is null ? Ui.LaplaceSolveWhyError
            : null;
        string hint = why ?? Ui.LaplaceSolveReady;
        solveActionButton.Enabled = solveMenuItem.Enabled = why is null;
        solveMenuItem.ToolTipText = hint;
        toolTip.SetToolTip(solveActionButton, hint);
        solveActionButton.AccessibleDescription = hint;
    }

    private void ShowEquationState()
    {
        if (string.IsNullOrWhiteSpace(equationEditor.Text))
        {
            _task = null;
            previewView.Visible = previewLabel.Visible = false;
            variablesLabel.Visible = false;
            Variables = "";
            HideProblem();
            UpdateConditions(null);
            statusLabel.Text = Ui.LaplaceStatusReady;
            return;
        }

        if (equationEditor.Document.HasEmptyPlace)
        {
            _task = null;
            previewView.Visible = previewLabel.Visible = false;
            variablesLabel.Visible = false;
            ShowProblem(Ui.LaplaceEmptyPlace);
        }
        else if (OdeParser.TryParse(equationEditor.Text, out OdeTask? task, out ParseError? error))
        {
            HideProblem();
            ShowPreview(task.Equation.ToMathNode());
            ShowVariables(task.Equation);
            UpdateConditions(task);
            statusLabel.Text = string.Format(CultureInfo.CurrentCulture, Ui.LaplaceStatusOrderFormat, task.Equation.Order);
        }
        else
        {
            _task = null;
            ShowProblem(error.Message, error.Position);
        }
    }

    // Enter in the equation or in a field solves; Escape goes back to the equation.
    private void field_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            Solve();
        }
        else if (e.KeyCode == Keys.Escape && sender != equationEditor)
        {
            e.Handled = true;
            equationEditor.Focus();
        }
    }

    private void solve_Click(object? sender, EventArgs e) => Solve();

    private void equationEditor_CopyFailed(object? sender, EventArgs e) => statusLabel.Text = Ui.CopyFailedWindows;

    private void problemLabel_Click(object? sender, EventArgs e) => equationEditor.GoToError();

    private void exampleMenuItem_Click(object? sender, EventArgs e)
    {
        foreach ((ToolStripMenuItem item, string task) in Examples)
        {
            if (ReferenceEquals(item, sender))
            {
                ShowExample(task);
            }
        }
    }

    private ContextMenuStrip BuildGreekMenu()
    {
        var menu = new ContextMenuStrip();
        foreach (char letter in MoreGreekLetters)
        {
            string name = GreekLetters.All.First(entry => entry.Letter == letter).Name;
            var item = new ToolStripMenuItem(string.Format(CultureInfo.CurrentCulture, Ui.LaplaceToolGreekLetterFormat, letter, name)) { Tag = letter, AccessibleName = letter.ToString() };
            item.Click += (_, _) =>
            {
                equationEditor.InsertTemplate(letter.ToString(), Slot);
                equationEditor.Focus();
            };
            menu.Items.Add(item);
        }

        return menu;
    }

    private void greekButton_Click(object? sender, EventArgs e) => GreekMenu.Show(greekButton, new Point(0, greekButton.Height));

    private void toolButton_Click(object? sender, EventArgs e)
    {
        if (sender is Button button)
        {
            UseTool(button);
        }
    }

    // „Niewiadoma: i(t). Parametry (stałe): E, L, R.”
    private void ShowVariables(LinearOde equation)
    {
        _unknown = equation.Unknown;
        variablesLabel.Text = equation.Parameters.IsEmpty
            ? string.Format(CultureInfo.CurrentCulture, Ui.LaplaceVariablesNoParametersFormat, equation.Unknown)
            : string.Format(CultureInfo.CurrentCulture, Ui.LaplaceVariablesFormat, equation.Unknown, string.Join(", ", equation.Parameters));
        foreach (string name in equation.FunctionLikeParameters)
        {
            // „y traktuję jako stałą…”: a second small letter is more often a mistaken unknown than a parameter.
            variablesLabel.Text += " " + string.Format(CultureInfo.CurrentCulture, Ui.LaplaceFunctionLikeParameterFormat, name);
        }

        variablesLabel.Visible = true;
        Variables = variablesLabel.Text;
    }

    private void resultsPanel_Resize(object? sender, EventArgs e) => ArrangeResults();

    private void changeSectionMenuItem_Click(object? sender, EventArgs e) => ChangeSection();

    private void exitMenuItem_Click(object? sender, EventArgs e) => Close();

    // Edycja → Cofnij/Ponów: in a field of a condition its own undo, otherwise the history of the equation.
    private void undoMenuItem_Click(object? sender, EventArgs e)
    {
        if (ActiveControl is TextBoxBase box)
        {
            box.Undo();
            return;
        }

        (ActiveControl as EquationEditor ?? equationEditor).Undo();
    }

    private void redoMenuItem_Click(object? sender, EventArgs e)
    {
        if (ActiveControl is not TextBoxBase)
        {
            (ActiveControl as EquationEditor ?? equationEditor).Redo();
        }
    }

    // The equation field that has the caret: a field of a condition or the equation itself.
    private EquationEditor ActiveField => ActiveControlDeep() as EquationEditor ?? equationEditor;

    private Control? ActiveControlDeep()
    {
        Control? active = ActiveControl;
        while (active is ContainerControl inner && inner.ActiveControl is { } deeper)
        {
            active = deeper;
        }

        return active;
    }

    private void cutMenuItem_Click(object? sender, EventArgs e) => ActiveField.Cut();

    private void copyMenuItem_Click(object? sender, EventArgs e) => ActiveField.Copy();

    private void pasteMenuItem_Click(object? sender, EventArgs e) => ActiveField.Paste();

    private void selectAllMenuItem_Click(object? sender, EventArgs e)
    {
        EquationEditor field = ActiveField;
        field.Document.SelectAll();
        field.Invalidate();
    }

    private void copyResultMenuItem_Click(object? sender, EventArgs e) => CopyResult();

    /// <summary>The result pinned above the steps (null while nothing is solved).</summary>
    [Browsable(false)]
    public MathNode? PinnedResult { get; private set; }

    private void ShowResultBar(MathNode? result)
    {
        PinnedResult = result;
        resultView.Node = result;
        resultView.AccessibleName ??= Ui.LaplaceResultBar;
        resultView.AccessibleDescription = result is null ? null : TextFormatter.Format(result);
        if (result is not null)
        {
            resultBar.Height = Math.Max(LogicalToDeviceUnits(48), resultView.GetPreferredSize(Size.Empty).Height + resultBar.Padding.Vertical);
        }

        resultBar.Visible = result is not null;
    }

    /// <summary>Copies the result „x(t) = …” as text (Plik → Kopiuj wynik); says so when nothing is solved.</summary>
    /// <returns>True when it was copied.</returns>
    public bool CopyResult()
    {
        if (LastSolution is null)
        {
            statusLabel.Text = Ui.LaplaceNothingToCopy;
            return false;
        }

        bool copied = CopyToClipboard(TextFormatter.Format(LastSolution.Solution.Result));
        statusLabel.Text = copied ? Ui.Copied : Ui.CopyFailedWindows;
        return copied;
    }

    /// <summary>Copies text to the clipboard (false when it is busy); tests replace the Windows clipboard.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Func<string, bool> CopyToClipboard { get; set; } = WindowsClipboard.SetText;

    /// <summary>
    /// The keys of the window for the window „Skróty klawiszowe” (Pomoc → Skróty klawiszowe, F1); the keys of the equation
    /// field are described there too.
    /// </summary>
    [Browsable(false)]
    public BlokLab.Editing.ShortcutRegistry Shortcuts { get; } = LaplaceShortcuts.Create();

    private Help.ShortcutHelpForm? _shortcutHelp;


    private void shortcutsMenuItem_Click(object? sender, EventArgs e) => ShowShortcutHelp();

    /// <summary>Opens the window „Skróty klawiszowe” with <see cref="Shortcuts"/> (F1); a second F1 closes it.</summary>
    /// <returns>The window, or null when it was closed.</returns>
    public Help.ShortcutHelpForm? ShowShortcutHelp()
    {
        if (_shortcutHelp is { IsDisposed: false } open)
        {
            open.Close();
            _shortcutHelp = null;
            return null;
        }

        var window = new Help.ShortcutHelpForm(Shortcuts, Palette);
        _shortcutHelp = window;
        window.Show(this);
        return window;
    }

    private void reportProblemMenuItem_Click(object? sender, EventArgs e)
    {
        using var form = new Diagnostics.ProblemReportForm(Palette);
        if (form.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        using var dialog = new SaveFileDialog { Filter = Ui.ReportFileFilter, FileName = Ui.ReportFileName };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        // The task goes with the report instead of a diagram, when the user agrees to send it.
        string? task = form.IncludeDiagram ? equationEditor.Text : null;
        bool saved = Diagnostics.ProblemReport.Save(dialog.FileName, form.Description, Diagnostics.ErrorLog.ForCurrentUser(), task);
        _ = MessageBox.Show(this, saved ? string.Format(CultureInfo.CurrentCulture, Ui.ReportSaved, dialog.FileName) : Ui.ReportFailed, Ui.ReportTitle);
    }

    private void clearMenuItem_Click(object? sender, EventArgs e)
    {
        equationEditor.Text = "";
        equationEditor.Focus();
    }

    private void aboutMenuItem_Click(object? sender, EventArgs e) => MessageBox.Show(this, Ui.LaplaceAboutText, Ui.SectionLaplace);

    private void projectMenuItem_Click(object? sender, EventArgs e)
    {
        using var window = new Help.AboutForm(Palette);
        window.ShowDialog(this);
    }

    private void ShowPreview(MathNode node)
    {
        previewView.Node = node;
        previewView.AccessibleDescription = TextFormatter.Format(node);
        previewView.Height = Math.Max(LogicalToDeviceUnits(32), previewView.GetPreferredSize(Size.Empty).Height);
        previewView.Visible = previewLabel.Visible = true;
    }

    // A message about the equation itself marks its place there (position in the text), and a click on it goes there.
    private void ShowProblem(string message, int? position = null)
    {
        equationEditor.ShowErrorAt(position);
        problemLabel.Cursor = position is null ? Cursors.Default : Cursors.Hand;
        Problem = message;
        problemLabel.Text = message;
        problemLabel.Height = problemLabel.GetPreferredSize(new Size(Math.Max(1, canvasArea.ClientSize.Width - canvasArea.Padding.Horizontal), 0)).Height + problemLabel.Padding.Vertical;
        problemLabel.Visible = true;
        statusLabel.Text = Ui.LaplaceStatusProblem;
    }

    private void HideProblem()
    {
        equationEditor.ShowErrorAt(null);
        Problem = "";
        problemLabel.Text = "";
        problemLabel.Visible = false;
    }

    // One field per order: x(0⁺), x′(0⁺), …; the values already typed stay, conditions typed after commas fill the fields.
    private void UpdateConditions(OdeTask? task)
    {
        int order = task?.Equation.Order ?? 0;
        string unknown = task?.Equation.Unknown ?? "";
        if (order != _conditionBoxes.Count || unknown != _conditionsUnknown)
        {
            List<string> kept = [.. _conditionBoxes.Select(box => box.Text)];
            conditionsPanel.SuspendLayout();
            foreach (Control row in conditionsPanel.Controls.Cast<Control>().Where(c => c != conditionsEmptyLabel).ToList())
            {
                conditionsPanel.Controls.Remove(row);
                row.Dispose();
            }

            _conditionBoxes.Clear();
            for (int k = 0; k < order; k++)
            {
                string name = ConditionName(task!.Equation, k);
                var label = new Label
                {
                    Text = name,
                    AccessibleName = name,
                    AutoSize = false,
                    Bounds = new Rectangle(0, 0, LogicalToDeviceUnits(100), LogicalToDeviceUnits(32)),
                    TextAlign = ContentAlignment.MiddleRight,
                    Font = new Font("Segoe UI", 12F),
                };
                var box = new EquationEditor
                {
                    AccessibleName = name,
                    AccessibleDescription = Ui.LaplaceConditionHint,
                    Placeholder = Ui.LaplaceConditionDefault,
                    Location = new Point(LogicalToDeviceUnits(106), 0),
                    Width = LogicalToDeviceUnits(160),
                    Font = new Font("Segoe UI", 14F),
                };
                box.Text = k < kept.Count ? kept[k] : "";
                box.KeyDown += field_KeyDown;
                box.CopyFailed += equationEditor_CopyFailed;
                label.Height = box.Height;
                var row = new Panel { AccessibleName = name, Size = new Size(LogicalToDeviceUnits(270), box.Height + LogicalToDeviceUnits(2)), Margin = new Padding(0, 2, 0, 2) };
                row.Controls.Add(label);
                row.Controls.Add(box);
                conditionsPanel.Controls.Add(row);
                _conditionBoxes.Add(box);
            }

            conditionsEmptyLabel.Visible = order == 0;
            _conditionsUnknown = unknown;
            conditionsPanel.ResumeLayout();
            ApplyTheme();
        }

        _task = task;
    }

    /// <summary>
    /// Conditions typed after a comma in the equation go into their fields and leave the equation, so that every value is
    /// in one place and the fields are what is solved (Ctrl+Z brings the text back). Done when the text is put in, when
    /// the equation field is left and before solving.
    /// </summary>
    /// <returns>True when something was moved.</returns>
    public bool MoveConditionsToFields()
    {
        if (equationEditor.Document.ConditionsStart() is not { } start
            || equationEditor.Document.HasEmptyPlace
            || !OdeParser.TryParse(equationEditor.Text, out OdeTask? task, out _)
            || task.Conditions.IsEmpty)
        {
            return false;
        }

        UpdateConditions(task);
        var moved = new List<string>();
        foreach ((int k, RationalFunction value) in task.Conditions)
        {
            string text = TextFormatter.Format(ParamValue.Signed(value));
            _conditionBoxes[k].Text = text;
            moved.Add(ConditionName(task.Equation, k) + " " + text);
            Flash(_conditionBoxes[k]);
        }

        equationEditor.Document.RemoveEndFrom(start);
        statusLabel.Text = string.Format(CultureInfo.CurrentCulture, Ui.LaplaceStatusConditionsMovedFormat, string.Join("; ", moved));
        return true;
    }

    // A filled field lights up in the accent colour for a moment, so the eye follows the value that moved.
    private static void Flash(EquationEditor box)
    {
        box.IsLit = true;
        var timer = new System.Windows.Forms.Timer { Interval = 700 };
        timer.Tick += (_, _) =>
        {
            timer.Dispose();
            if (!box.IsDisposed)
            {
                box.IsLit = false;
            }
        };
        timer.Start();
    }

    private void equationEditor_Leave(object? sender, EventArgs e) => MoveConditionsToFields();

    // x(0⁺) =, x′(0⁺) =, x⁽⁴⁾(0⁺) =.
    private static string ConditionName(LinearOde equation, int order)
    {
        string marks = order switch
        {
            0 => "",
            1 => "′",
            2 => "″",
            3 => "‴",
            _ => "⁽" + string.Concat(order.ToString(CultureInfo.InvariantCulture).Select(d => "⁰¹²³⁴⁵⁶⁷⁸⁹"[d - '0'])) + "⁾",
        };
        return string.Format(CultureInfo.CurrentCulture, Ui.LaplaceConditionFormat, equation.Unknown + marks);
    }

    private void ShowResults(StackPanel content)
    {
        StackPanel old = _results;
        _results = content;
        resultsPanel.SuspendLayout();
        resultsPanel.Controls.Clear();
        resultsPanel.Controls.Add(content);
        old.Dispose();
        ApplyTheme();
        ArrangeResults();
        resultsPanel.ResumeLayout();
        resultsPanel.AutoScrollPosition = Point.Empty;
    }

    private void ArrangeResults()
    {
        if (!resultsPanel.Controls.Contains(_results))
        {
            return;
        }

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
