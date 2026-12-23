using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Checking;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Solving;

/// <summary>
/// The solution panel, the twin of the website's <c>.editor-solution</c> (EditorPage.razor, SolutionView.razor,
/// MasonView.razor): what blocks solving, the tabs Wynik / Krok po kroku / Mason / Równania with the results of
/// <see cref="SolutionState"/>, and the paths, loops and references of the steps highlighted on the canvas while the
/// mouse is over them.
/// </summary>
public sealed class SolutionPanel : Panel, IThemed
{
    private const string Muted = "muted";
    private const string Strong = "strong";
    private const string Problem = "problem";
    private const string Selected = "selected";

    // The tabs touch each other as one segmented bar, in a slightly smaller type, so all five fit in one row; in a narrower
    // panel the type steps down by half a point (FitTabs). The fonts live as long as the program, like the rest of the UI fonts.
    private static readonly Font[] TabFonts = [new(Theme.UiFontFamily, 8.5F), new(Theme.UiFontFamily, 8F), new(Theme.UiFontFamily, 7.5F), new(Theme.UiFontFamily, 7F)];

    private static Font TabFont => TabFonts[0];

    private static readonly (SolutionTab Tab, string Label)[] Tabs =
    [
        (SolutionTab.Result, Ui.SolutionTabResult),
        (SolutionTab.Steps, Ui.SolutionTabSteps),
        (SolutionTab.Mason, Ui.SolutionTabMason),
        (SolutionTab.Equations, Ui.SolutionTabEquations),
        (SolutionTab.Numeric, Ui.SolutionTabNumeric),
    ];

    private readonly EditorState _editor;
    private readonly Func<string, bool> _copy;
    private readonly StepPlayback? _playback;
    private readonly LearningMode? _learning;
    private string _answer = "";
    private AnswerCheck? _answerCheck;
    private string? _answerPair;
    private readonly Panel _scroll;
    private ThemePalette _palette = Theme.Light;
    private StackPanel _content;
    private Diagram? _checkedDiagram;
    private string? _blockedReason;
    private ImmutableArray<Issue> _errors = [];
    private (bool Outdated, string? Blocked) _shown;
    private SumStyle _sumStyle = SumStyle.Signs;

    /// <summary>A panel showing <paramref name="solutions"/> of <paramref name="editor"/>; <paramref name="copy"/> puts formulas on the clipboard.</summary>
    public SolutionPanel(EditorState editor, SolutionState solutions, Func<string, bool> copy, StepPlayback? playback = null, LearningMode? learning = null)
    {
        _playback = playback;
        _learning = learning;
        _editor = editor ?? throw new ArgumentNullException(nameof(editor));
        Solutions = solutions ?? throw new ArgumentNullException(nameof(solutions));
        _copy = copy ?? throw new ArgumentNullException(nameof(copy));
        AccessibleName = Ui.EditorSolutionLabel;
        AccessibleRole = AccessibleRole.Pane;
        _scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, AccessibleName = Ui.EditorSolutionLabel };
        _content = new StackPanel { AccessibleName = Ui.EditorSolutionLabel };
        _scroll.Controls.Add(_content);
        Controls.Add(_scroll);
        _scroll.Resize += (_, _) => ArrangeContent();
        Solutions.Changed += (_, _) => Rebuild();
        if (_learning is not null)
        {
            _learning.Changed += (_, _) => Rebuild();
        }
        _editor.Changed += OnEditorChanged;
        Rebuild();
    }

    /// <summary>How summing junctions are drawn in the thumbnails of the steps (as on the canvas).</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public SumStyle SumStyle
    {
        get => _sumStyle;
        set
        {
            _sumStyle = value;
            foreach (StepCard card in _content.Controls.OfType<StepCard>())
            {
                card.SumStyle = value;
            }
        }
    }

    /// <summary>The results shown.</summary>
    public SolutionState Solutions { get; }

    /// <summary>The column with the current content (headings, formulas, tabs).</summary>
    public StackPanel Content => _content;

    /// <summary>The tab buttons, in the order Wynik, Krok po kroku, Mason, Równania (empty without results).</summary>
    public IReadOnlyList<Button> TabButtons { get; private set; } = [];

    /// <summary>Every text shown, in order (for tests and screen readers).</summary>
    public IEnumerable<string> Texts => Descendants(_content).Select(control => control switch
    {
        MathView { Node: { } node } => TextFormatter.Format(node),
        ResultCard { Node: { } node } card => $"{card.Title}: {TextFormatter.Format(node)}",
        RichTextView { Content: { } text } => string.Concat(text.Segments.Select(SegmentText)),
        _ => control.Text,
    }).Where(text => !string.IsNullOrEmpty(text));

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        BackColor = palette.Surface;
        ForeColor = palette.Text;
        _scroll.BackColor = palette.Surface;
        Style(_content);
    }

    private void OnEditorChanged(object? sender, EventArgs e)
    {
        // Highlights also change the editor; rebuild only when what the panel says about the diagram changes.
        if (ReferenceEquals(_checkedDiagram, _editor.Diagram))
        {
            return;
        }

        (bool Outdated, string? Blocked) now = State();
        if (_shown == now)
        {
            return;
        }

        // On the Liczbowo tab the numbers follow the diagram by themselves; rebuilding here would take the slider out of the user's hand.
        if (Solutions.Tab == SolutionTab.Numeric && _shown.Blocked == now.Blocked)
        {
            _shown = now;
            return;
        }

        Rebuild();
    }

    private (bool Outdated, string? Blocked) State()
    {
        if (!ReferenceEquals(_checkedDiagram, _editor.Diagram))
        {
            _checkedDiagram = _editor.Diagram;
            _blockedReason = Solutions.BlockedReason(_editor.Diagram);
            _errors = _editor.Diagram.Elements.IsEmpty
                ? []
                : [.. DiagramValidator.Validate(_editor.Diagram).Where(issue => issue.Severity == IssueSeverity.Error)];
        }

        return (Solutions.IsOutdated, _blockedReason);
    }

    private void Rebuild()
    {
        _shown = State();
        var content = new StackPanel { AccessibleName = Ui.EditorSolutionLabel, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(4))) };
        TabButtons = [];
        Add(content, new WrapLabel(Ui.EditorSolutionLabel) { Tag = Strong, Font = new Font(Theme.UiFontFamily, 11F, FontStyle.Bold) });
        if (Solutions.IsOutdated)
        {
            Add(content, new WrapLabel(Ui.EditorSolutionOutdated) { Tag = Muted, AccessibleRole = AccessibleRole.StaticText });
        }

        if (!_editor.Diagram.Elements.IsEmpty && !_errors.IsEmpty)
        {
            Add(content, new WrapLabel(Ui.SolutionIssuesTitle));
            foreach (Issue issue in _errors)
            {
                var link = new LinkLabel { Text = issue.Message, AutoSize = false, AccessibleName = string.Format(Ui.EditorIssueSelect, issue.Message) };
                link.LinkClicked += (_, _) => _editor.SetSelection(issue.ElementIds);
                Add(content, link);
            }
        }

        if (Solutions.Error is string error)
        {
            Add(content, new WrapLabel(error) { Tag = Problem, AccessibleRole = AccessibleRole.Alert, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(2))) });
        }
        else if (Solutions.Transfers.IsEmpty)
        {
            Add(content, new WrapLabel(Ui.EditorSolutionEmpty) { Tag = Muted });
        }
        else
        {
            AddResultBanner(content);
            AddTabs(content);
            switch (Solutions.Tab)
            {
                case SolutionTab.Result:
                    AddResult(content);
                    break;
                case SolutionTab.Steps:
                    foreach (TransferSolutions transfer in Solutions.Transfers)
                    {
                        AddSteps(content, transfer);
                    }

                    break;
                case SolutionTab.Numeric:
                    AddPairButtons(content);
                    if (Solutions.SelectedPair is TransferSolutions numeric)
                    {
                        var section = new NumericSection(_editor, numeric.InputName, numeric.OutputName, _copy) { Decimals = Decimals, Separator = DecimalSeparator };
                        Add(content, section);
                    }

                    break;
                case SolutionTab.Mason:
                    foreach (TransferSolutions transfer in Solutions.Transfers)
                    {
                        if (transfer.Analysis is MasonResult analysis)
                        {
                            AddMason(content, analysis, transfer.Equation, transfer.EquationWithValues);
                        }
                        else
                        {
                            AddSolution(content, transfer.Mason);
                        }
                    }

                    break;
                default:
                    foreach (TransferSolutions transfer in Solutions.Transfers)
                    {
                        Add(content, new WrapLabel(string.Format(Ui.SolutionEquationsPair, Pair(transfer.OutputName, transfer.InputName))) { Tag = Strong });
                        if (transfer.Substitution is Solution substitution)
                        {
                            AddSolution(content, substitution);
                        }

                        Add(content, new WrapLabel(Ui.SolutionCramerSummary) { Tag = Strong });
                        AddSolution(content, transfer.Equations);
                    }

                    break;
            }
        }

        StackPanel old = _content;
        _content = content;
        _scroll.SuspendLayout();
        _scroll.Controls.Add(content);
        _scroll.Controls.Remove(old);
        old.Dispose();
        Style(content);
        ArrangeContent();
        _scroll.ResumeLayout();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        // Before the window is shown every child counts as hidden and the column is laid out empty (the heading cut to a
        // strip); once it can be seen it is laid out again.
        if (Visible)
        {
            ArrangeContent();
        }
    }

    private void ArrangeContent()
    {
        // The full width, also when a vertical scroll bar already takes part of the client area (else the column narrows twice).
        int width = Math.Max(1, _scroll.ClientSize.Width + (_scroll.VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0));
        _content.Arrange(width);
        if (_content.Height > _scroll.ClientSize.Height)
        {
            // A vertical scroll bar appears: give the column the remaining width.
            _content.Arrange(Math.Max(1, width - SystemInformation.VerticalScrollBarWidth));
        }

        _content.Location = new Point(_scroll.AutoScrollPosition.X, _scroll.AutoScrollPosition.Y);
    }

    private void AddTabs(StackPanel content)
    {
        // One row of compact tabs, as a segmented bar (NAP-056); in a narrow panel or with a large text scale the tabs go on to a
        // second row (a scroll bar inside the row would cover the tabs).
        var bar = new FlowLayoutPanel { WrapContents = true, AutoScroll = false, AccessibleName = Ui.SolutionTabsLabel, AccessibleRole = AccessibleRole.PageTabList };
        var buttons = new List<Button>();
        foreach ((SolutionTab tab, string label) in Tabs)
        {
            var button = new Button
            {
                Text = label,
                AutoSize = false,

                // GetPreferredSize then gives the width the text needs, not at least the present width (GrowOnly).
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(0, LogicalToDeviceUnits(28)),
                Padding = new Padding(0),
                Margin = new Padding(0),
                Font = TabFont,
                AccessibleName = label,
                AccessibleRole = AccessibleRole.PageTab,
                Tag = tab == Solutions.Tab ? Selected : null,
            };
            button.Click += (_, _) => Solutions.Show(tab);
            bar.Controls.Add(button);
            buttons.Add(button);
        }

        TabButtons = buttons;
        FitTabs(bar);
        bar.Resize += (_, _) => FitTabs(bar);
        Add(content, bar);
    }

    // Each tab shows its whole text: a flat button needs the text plus its frame and inner margin (8 px at 100 %), and a narrower
    // one cuts the text („Wyni” instead of „Wynik”). When the five do not fit in one row (a scroll bar takes part of the panel),
    // the type of the tabs gets half a point smaller, down to 7 pt, before a tab goes on to the second row.
    private void FitTabs(FlowLayoutPanel bar)
    {
        var buttons = bar.Controls.OfType<Button>().ToList();
        if (buttons.Count == 0)
        {
            return;
        }

        bar.SuspendLayout();
        int[] widths = [];
        foreach (Font font in TabFonts)
        {
            foreach (Button button in buttons)
            {
                button.Font = font;
            }

            // The inner margin is not the same in every size of type, so each tab is measured in the type it would get.
            widths = [.. buttons.Select(button => button.GetPreferredSize(Size.Empty).Width)];
            if (widths.Sum() <= bar.ClientSize.Width)
            {
                break;
            }
        }

        int height = LogicalToDeviceUnits(28);
        for (int i = 0; i < buttons.Count; i++)
        {
            buttons[i].Size = new Size(widths[i], height);
        }

        bar.ResumeLayout();
    }

    // The result on top (UX-026): the transfer function big, copy / PDF / print and the badge of the checks; the Wynik tab shows it itself.
    private void AddResultBanner(StackPanel content)
    {
        ResultBanner = null;
        PdfButton = PrintButton = null;
        TransferSolutions? pair = Solutions.SelectedPair ?? (Solutions.Transfers.IsEmpty ? null : Solutions.Transfers[0]);
        if (Solutions.Tab == SolutionTab.Result || pair?.Equation is not MathNode equation)
        {
            return;
        }

        var banner = new StackPanel { AccessibleName = Ui.SolutionResultTitle, AccessibleRole = AccessibleRole.Grouping };
        banner.Controls.Add(new ResultCard(Ui.SolutionResultSymbolic, _copy) { Node = equation, AccessibleName = string.Format(Ui.SolutionTransferName, Ui.EditorSolutionTransfer, Pair(pair.OutputName, pair.InputName)) });
        var actions = new FlowLayoutPanel { WrapContents = true, AccessibleName = Ui.SolutionResultActions };
        PdfButton = new Button { Text = Ui.SolutionResultPdf, AccessibleName = Ui.SolutionResultPdf, AutoSize = true };
        PdfButton.Click += (_, _) => SavePdfRequested?.Invoke(this, EventArgs.Empty);
        PrintButton = new Button { Text = Ui.SolutionResultPrint, AccessibleName = Ui.SolutionResultPrint, AutoSize = true };
        PrintButton.Click += (_, _) => PrintRequested?.Invoke(this, EventArgs.Empty);
        actions.Controls.AddRange([PdfButton, PrintButton]);
        banner.Controls.Add(actions);
        banner.Controls.Add(new WrapLabel(pair.VerifiedMethods.Length >= 3 ? Ui.SolutionResultVerifiedThree : Ui.SolutionResultVerified) { Tag = Muted, AccessibleName = Ui.SolutionResultVerified });
        ResultBanner = banner;
        Add(content, banner);
    }

    /// <summary>The result shown above the tabs (every tab but Wynik), or null.</summary>
    public StackPanel? ResultBanner { get; private set; }

    /// <summary>The „Zapisz PDF” button of the result banner, or null.</summary>
    public Button? PdfButton { get; private set; }

    /// <summary>The „Drukuj” button of the result banner, or null.</summary>
    public Button? PrintButton { get; private set; }

    /// <summary>The „Zapisz PDF” button of the banner was pressed.</summary>
    public event EventHandler? SavePdfRequested;

    /// <summary>The „Drukuj” button of the banner was pressed.</summary>
    public event EventHandler? PrintRequested;

    private void AddResult(StackPanel content)
    {
        AddPairButtons(content);
        AddResultOfPair(content);
    }

    // The buttons that choose the pair of output and input when there are several.
    private void AddPairButtons(StackPanel content)
    {
        if (Solutions.Transfers.Length > 1)
        {
            var pairs = new FlowLayoutPanel { WrapContents = true, AccessibleName = Ui.SolutionPairLabel };
            for (int i = 0; i < Solutions.Transfers.Length; i++)
            {
                int index = i;
                TransferSolutions transfer = Solutions.Transfers[i];
                string name = Pair(transfer.OutputName, transfer.InputName);
                var button = new Button { Text = name, AccessibleName = name, AutoSize = true, Tag = index == Solutions.PairIndex ? Selected : null };
                button.Click += (_, _) => Solutions.SelectPair(index);
                pairs.Controls.Add(button);
            }

            Add(content, pairs);
        }
    }

    private void AddResultOfPair(StackPanel content)
    {
        if (Solutions.SelectedPair is not TransferSolutions pair)
        {
            return;
        }

        if (pair.Equation is MathNode equation)
        {
            Add(content, new ResultCard(Ui.SolutionResultSymbolic, _copy) { Node = equation, AccessibleName = string.Format(Ui.SolutionTransferName, Ui.EditorSolutionTransfer, Pair(pair.OutputName, pair.InputName)) });
        }
        else
        {
            Add(content, new WrapLabel(Ui.SolutionSingular) { Tag = Problem, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(2))) });
        }

        if (pair.EquationWithValues is MathNode withValues)
        {
            Add(content, new ResultCard(Ui.SolutionResultWithValues, _copy) { Node = withValues });
        }

        foreach (string warning in pair.Mason.Warnings)
        {
            Add(content, new WrapLabel(warning));
        }

        AddStabilityButton(content, pair);
        AddAnswerCheck(content, pair);
        Add(content, new WrapLabel(pair.VerifiedMethods.Length >= 3 ? Ui.SolutionResultVerifiedThree : Ui.SolutionResultVerified) { Tag = Muted, AccessibleName = Ui.SolutionResultVerified });
    }

    // "Zbadaj stabilność": the denominator of the result goes to the stability task (only when there is one to study).
    private void AddStabilityButton(StackPanel content, TransferSolutions pair)
    {
        StabilityButton = null;
        if (pair.StabilityInput is not string input)
        {
            return;
        }

        var button = new Button { Text = Ui.StudyStability, AccessibleName = Ui.StudyStability, AccessibleDescription = Ui.StudyStabilityHint, AutoSize = true };
        button.Click += (_, _) => StabilityRequested?.Invoke(this, new StabilityRequestedEventArgs(input));
        StabilityButton = button;
        Add(content, button);
    }

    /// <summary>The button "Zbadaj stabilność" of the Wynik tab, or null when the result has no denominator in s.</summary>
    public Button? StabilityButton { get; private set; }

    /// <summary>Raised when the student asks to study the stability of the result; carries the characteristic polynomial as text.</summary>
    public event EventHandler<StabilityRequestedEventArgs>? StabilityRequested;

    // "Moja odpowiedź": the student types the transfer function and the program says whether it is equivalent to the result.
    private void AddAnswerCheck(StackPanel content, TransferSolutions pair)
    {
        string key = $"{pair.OutputName}/{pair.InputName}";
        var section = new StackPanel { Gap = 4, AccessibleName = Ui.AnswerLabel };
        section.Controls.Add(new WrapLabel($"{Ui.AnswerLabel} ({key} =)") { Tag = Strong });
        var field = new TextBox { Text = _answer, AccessibleName = Ui.AnswerLabel };
        field.TextChanged += (_, _) => _answer = field.Text;
        section.Controls.Add(field);
        var check = new Button { Text = Ui.AnswerCheck, AccessibleName = Ui.AnswerCheck, AutoSize = true };
        check.Click += (_, _) => CheckAnswer(pair);
        section.Controls.Add(check);
        AnswerField = field;
        AnswerButton = check;
        if (_answerCheck is AnswerCheck result && _answerPair == key)
        {
            section.Controls.Add(new WrapLabel(result.Message) { Tag = result.IsCorrect ? Selected + "ok" : Problem, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(2))), AccessibleRole = AccessibleRole.StaticText });
            if (result.Hint is string hint)
            {
                section.Controls.Add(new WrapLabel(hint) { Tag = Muted });
            }
        }

        Add(content, section);
    }

    /// <summary>The field "Moja odpowiedź" of the Wynik tab, or null.</summary>
    public TextBox? AnswerField { get; private set; }

    /// <summary>The button "Sprawdź odpowiedź" of the Wynik tab, or null.</summary>
    public Button? AnswerButton { get; private set; }

    /// <summary>The verdict on the typed answer for <paramref name="pair"/>; shown under the field.</summary>
    internal void CheckAnswer(TransferSolutions pair)
    {
        _answerPair = $"{pair.OutputName}/{pair.InputName}";
        _answerCheck = Solutions.SolvedDiagram is Diagram solved ? AnswerChecker.Check(solved, pair.InputName, pair.OutputName, _answer) : null;
        Rebuild();
    }

    // StepCards.razor: a card for every step of the transformation of the diagram, then the result and the warnings.
    private void AddSteps(StackPanel content, TransferSolutions transfer)
    {
        if (Solutions.Transfers.Length > 1)
        {
            Add(content, new WrapLabel(string.Format(Ui.SolutionStepsPair, Pair(transfer.OutputName, transfer.InputName))) { Tag = Strong, Font = new Font(Theme.UiFontFamily, 10F, FontStyle.Bold) });
        }

        if (transfer.Reduction is not Solution reduction)
        {
            Add(content, new WrapLabel(transfer.ReductionFailed ? Ui.SolutionStepsCheckFailed : Ui.SolutionStepsSingular) { Tag = Muted });
            return;
        }

        AddLearningToggle(content);
        int visible = _learning?.VisibleCount(reduction) ?? reduction.Steps.Length;
        foreach (SolutionStep step in reduction.Steps.Take(visible))
        {
            var card = new StepCard(step, _copy, _sumStyle);
            card.ShowLargeRequested += (_, _) => _playback?.Start(reduction, reduction.Steps.IndexOf(step));
            card.ReferenceHover += (_, e) => _editor.HighlightReference(e.ElementIds);
            Add(content, card);
        }

        if (_learning is not null && !_learning.IsComplete(reduction))
        {
            // Learning mode: the next step is shown on request and the result stays hidden until the last one.
            var next = new Button { Text = Ui.SolutionRevealNext, AccessibleName = Ui.SolutionRevealNext, AutoSize = true };
            next.Click += (_, _) => _learning.RevealNext(reduction);
            RevealButton = next;
            Add(content, next);
        }
        else
        {
            RevealButton = null;
            Add(content, new WrapLabel(Ui.SolutionResultTitle) { Tag = Strong });
            Add(content, Formula(reduction.Result, block: true));
        }

        foreach (string warning in reduction.Warnings)
        {
            Add(content, new WrapLabel(warning));
        }
    }

    // The tick box of learning mode above the step cards (StepCards.razor).
    private void AddLearningToggle(StackPanel content)
    {
        if (_learning is null)
        {
            return;
        }

        var toggle = new CheckBox { Text = Ui.SolutionLearningMode, AccessibleName = Ui.SolutionLearningMode, Checked = _learning.Enabled, AutoSize = true };
        toggle.CheckedChanged += (_, _) =>
        {
            if (toggle.Checked != _learning.Enabled)
            {
                _learning.Toggle();
            }
        };
        LearningToggle = toggle;
        Add(content, toggle);
    }

    private bool _decimals;
    private char _decimalSeparator = ',';

    /// <summary>Whether the Liczbowo tab starts with decimals instead of fractions (Ustawienia).</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Decimals
    {
        get => _decimals;
        set
        {
            if (_decimals != value)
            {
                _decimals = value;
                Rebuild();
            }
        }
    }

    /// <summary>The decimal separator of the Liczbowo tab (Ustawienia).</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public char DecimalSeparator
    {
        get => _decimalSeparator;
        set
        {
            if (_decimalSeparator != value)
            {
                _decimalSeparator = value;
                Rebuild();
            }
        }
    }

    /// <summary>The tick box „Tryb nauki” of the Krok po kroku tab, or null.</summary>
    public CheckBox? LearningToggle { get; private set; }

    /// <summary>The button „Pokaż następny krok” of the Krok po kroku tab while learning mode hides steps, or null.</summary>
    public Button? RevealButton { get; private set; }

    // MasonView.razor: paths, loops, non-touching sets, Δ, Δₖ and the result; paths and loops light up on the canvas.
    private void AddMason(StackPanel content, MasonResult result, MathNode? equation, MathNode? withValues)
    {
        Dictionary<string, SignalFlowNode> nodes = result.Graph?.Nodes.ToDictionary(node => node.Id, StringComparer.Ordinal) ?? new(StringComparer.Ordinal);
        ImmutableArray<string> IdsOf(ImmutableArray<string> nodeIds) => [.. nodeIds.Select(id => nodes.GetValueOrDefault(id)?.Element?.Id).OfType<string>()];
        string Route(ImmutableArray<string> nodeIds, bool closed)
        {
            string[] names = [.. nodeIds.Select(id => nodes.GetValueOrDefault(id)?.Name ?? id)];
            return string.Join(" → ", closed && names.Length > 0 ? [.. names, names[0]] : names);
        }

        Add(content, new WrapLabel(Pair(result.OutputName, result.InputName)) { Tag = Strong, Font = new Font(Theme.UiFontFamily, 10F, FontStyle.Bold) });
        Add(content, new WrapLabel(Ui.MasonHoverHint) { Tag = Muted });
        Add(content, new WrapLabel(Ui.MasonGeneralFormula));

        Add(content, new WrapLabel(Ui.MasonPathsTitle) { Tag = Strong });
        for (int i = 0; i < result.Paths.Length; i++)
        {
            ForwardPath path = result.Paths[i];
            AddHoverItem(content, Route(path.NodeIds, closed: false), GainEquation(Ui.MasonPathPrefix, i, path.Gain, path.Sign), [IdsOf(path.NodeIds)]);
        }

        Add(content, new WrapLabel(Ui.MasonLoopsTitle) { Tag = Strong });
        if (result.Loops.IsEmpty)
        {
            Add(content, new WrapLabel(Ui.MasonNoLoops));
        }
        else
        {
            for (int i = 0; i < result.Loops.Length; i++)
            {
                SignalFlowLoop loop = result.Loops[i];
                AddHoverItem(content, Route(loop.NodeIds, closed: true), GainEquation(Ui.MasonLoopPrefix, i, loop.Gain, loop.Sign), [IdsOf(loop.NodeIds)]);
            }

            Add(content, new WrapLabel(Ui.MasonNonTouchingTitle) { Tag = Strong });
            if (result.NonTouching.IsEmpty)
            {
                Add(content, new WrapLabel(Ui.MasonNoNonTouching));
            }
            else
            {
                foreach (ImmutableArray<SignalFlowLoop> set in result.NonTouching)
                {
                    string label = string.Join(" · ", set.Select(loop => Label(Ui.MasonLoopPrefix, result.Loops.IndexOf(loop))));
                    AddHoverItem(content, label, SetProduct(set), [.. set.Select(loop => IdsOf(loop.NodeIds))]);
                }
            }
        }

        Add(content, new WrapLabel(Ui.MasonDeltaTitle) { Tag = Strong });
        Add(content, Formula(MathNode.EquationOf(new MathNode.Text(Ui.MasonDeltaSymbol), DisplayBuilder.FromPolynomial(result.Delta.Polynomial)), block: true));
        Add(content, new WrapLabel(Ui.MasonDeltaKTitle) { Tag = Strong });
        for (int i = 0; i < result.DeltaK.Length; i++)
        {
            Add(content, Formula(MathNode.EquationOf(new MathNode.Text(Label(Ui.MasonDeltaSymbol, i)), DisplayBuilder.FromPolynomial(result.DeltaK[i].Polynomial)), block: true));
        }

        Add(content, new WrapLabel(Ui.MasonResultTitle) { Tag = Strong });
        if (equation is not null)
        {
            Add(content, new ResultCard(Ui.MasonResultTitle, _copy) { Node = equation });
            if (withValues is not null)
            {
                Add(content, new ResultCard(Ui.SolutionResultWithValues, _copy) { Node = withValues });
            }
        }
        else
        {
            Add(content, new WrapLabel(Ui.MasonSingular) { Tag = Problem });
        }
    }

    // A path, a loop or a set of loops: its route and gain; while the mouse is over it, it lights up on the canvas.
    private void AddHoverItem(StackPanel content, string route, MathNode gain, ImmutableArray<ImmutableArray<string>> references)
    {
        var item = new StackPanel { Gap = 2, AccessibleRole = AccessibleRole.ListItem, AccessibleName = route, Margin = new Padding(LogicalToDeviceUnits(Theme.Space(3)), 0, 0, 0) };
        var label = new WrapLabel(route) { Tag = Muted };
        MathView formula = Formula(gain, block: false);
        item.Controls.Add(label);
        item.Controls.Add(formula);
        foreach (Control control in new Control[] { item, label, formula })
        {
            control.MouseEnter += (_, _) => _editor.HighlightReferences(references.Select(ids => (IReadOnlyList<string>)ids));
            control.MouseLeave += (_, _) => _editor.HighlightReference([]);
        }

        Add(content, item);
    }

    // SolutionView.razor: title, method, the agreeing methods, numbered steps, the result and warnings.
    private void AddSolution(StackPanel content, Solution solution) =>
        SolutionContent.Add(content, solution, _copy, (_, e) => _editor.HighlightReference(e.ElementIds), fitWidth: true);

    private MathView Formula(MathNode node, bool block) =>
        new(_copy) { Node = node, Block = block, FitWidth = true, AccessibleRole = AccessibleRole.Graphic, AccessibleName = TextFormatter.Format(node) };

    private static void Add(StackPanel content, Control control) => content.Controls.Add(control);

    private static string Label(string prefix, int index) => $"{prefix}{index + 1}";

    private static string Pair(string output, string input) => string.Format(Ui.SolutionPairName, output, input);

    private static MathNode GainEquation(string prefix, int index, Monomial gain, Sign sign) =>
        MathNode.EquationOf(new MathNode.Text(Label(prefix, index)), DisplayBuilder.FromPolynomial(Signed(gain, sign)));

    // A set of k non-touching loops enters Δ with the sign (−1)^k times the loop signs, as in MasonExplainer.
    private static MathNode SetProduct(ImmutableArray<SignalFlowLoop> set)
    {
        Monomial gain = set.Aggregate(Monomial.One, (product, loop) => product * loop.Gain);
        Sign sign = set.Aggregate(set.Length % 2 == 0 ? Sign.Plus : Sign.Minus, (product, loop) => product == loop.Sign ? Sign.Plus : Sign.Minus);
        return DisplayBuilder.FromPolynomial(Signed(gain, sign));
    }

    private static Polynomial Signed(Monomial gain, Sign sign) =>
        Polynomial.FromTerms([(gain, sign == Sign.Plus ? BigRational.One : new BigRational(-1))]);

    private static string SegmentText(RichText.Segment segment) => SolutionContent.SegmentText(segment);

    private static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            if (child is not ResultCard)
            {
                foreach (Control nested in Descendants(child))
                {
                    yield return nested;
                }
            }
        }
    }

    private void Style(Control root) => Style(root, _palette);

    /// <summary>Colours the tagged labels and buttons (muted, strong, selected, problem) under <paramref name="root"/>; also used by sections that rebuild themselves.</summary>
    internal static void Style(Control root, ThemePalette palette)
    {
        Theme.Apply(root, palette);
        foreach (Control control in Descendants(root).Prepend(root))
        {
            switch (control)
            {
                case StackPanel or FlowLayoutPanel:
                    control.BackColor = palette.Surface;
                    break;
                case Button { Tag: Selected } selected:
                    selected.BackColor = palette.Accent;
                    selected.ForeColor = palette.AccentText;
                    selected.FlatAppearance.BorderColor = palette.Accent;
                    selected.FlatAppearance.MouseOverBackColor = palette.Accent;
                    break;
                case Label { Tag: Muted } muted:
                    muted.ForeColor = palette.TextMuted;
                    break;
                case Label { Tag: Selected + "ok" } ok:
                    ok.ForeColor = palette.Text;
                    ok.BackColor = palette.HlNew;
                    break;
                case Label { Tag: Problem } problem:
                    problem.ForeColor = palette.ErrorText;
                    problem.BackColor = palette.ErrorBg;
                    break;
                case LinkLabel:
                    break;
                case Label { Tag: Strong } strong:
                    strong.ForeColor = palette.Text;
                    if (!strong.Font.Bold)
                    {
                        strong.Font = new Font(strong.Font, FontStyle.Bold);
                    }

                    break;
                case Label label:
                    label.ForeColor = palette.Text;
                    break;
                case MathView math:
                    math.ForeColor = palette.Text;
                    break;
                case RichTextView rich:
                    rich.ForeColor = palette.Text;
                    break;
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _editor.Changed -= OnEditorChanged;
        }

        base.Dispose(disposing);
    }
}
