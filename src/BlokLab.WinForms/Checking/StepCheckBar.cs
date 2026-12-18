using BlokLab.Algebra.Display;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Checking;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Checking;

/// <summary>
/// The strip above the canvas (the twin of the website's <c>.version-bar</c>, docs/UX.md §4): tabs of the versions of the
/// document, "Mój krok" (a copy to transform by hand), "Podpowiedź" (the next step level by level) and "Sprawdź" (is my
/// step equivalent to the previous version), with the hint and the diagnosis of the mistake under it. It only shows and
/// forwards to <see cref="StepCheckState"/>.
/// </summary>
public sealed class StepCheckBar : Panel, IThemed
{
    private const string Muted = "muted";
    private const string Good = "good";
    private const string Bad = "bad";

    private readonly EditorState _editor;
    private readonly StepCheckState _check;
    private readonly FlowLayoutPanel _row;
    private readonly FlowLayoutPanel _tabs;
    private readonly Button _myStep;
    private readonly Button _hint;
    private readonly Button _verify;
    private readonly ToolTip _tips = new();
    private StackPanel _feedback;
    private ThemePalette _palette = Theme.Light;
    private (int Active, string Names) _shownTabs = (-1, "");
    private bool _arranging;

    /// <summary>A strip for the versions of <paramref name="editor"/>, driven by <paramref name="check"/>.</summary>
    public StepCheckBar(EditorState editor, StepCheckState check)
    {
        _editor = editor ?? throw new ArgumentNullException(nameof(editor));
        _check = check ?? throw new ArgumentNullException(nameof(check));
        AccessibleName = Ui.VersionBarLabel;
        AccessibleRole = AccessibleRole.Pane;
        _tabs = new FlowLayoutPanel { AutoSize = true, WrapContents = true, AccessibleName = Ui.VersionTabsLabel, AccessibleRole = AccessibleRole.PageTabList, Margin = Padding.Empty };
        _myStep = new Button { Text = Ui.VersionMyStep, AccessibleName = Ui.VersionMyStep, AutoSize = true };
        _hint = new Button { Text = Ui.HintButton, AccessibleName = Ui.HintButton, AutoSize = true };
        _verify = new Button { Text = Ui.VersionCheck, AccessibleName = Ui.VersionCheck, AutoSize = true };
        _row = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Margin = Padding.Empty, AccessibleName = Ui.VersionBarLabel };
        _row.Controls.AddRange([_tabs, _myStep, _hint, _verify]);
        // Without a hint or a verdict the column is hidden: an empty one would lie over the buttons (its default 200 × 100).
        _feedback = new StackPanel { AccessibleName = Ui.VersionBarLabel, Visible = false };
        Controls.Add(_row);
        Controls.Add(_feedback);
        _tips.SetToolTip(_myStep, Ui.VersionMyStepHint);
        _tips.SetToolTip(_hint, Ui.HintButtonHint);
        _tips.SetToolTip(_verify, Ui.VersionCheckHint);

        _myStep.Click += (_, _) => _check.AddVersion();
        _hint.Click += (_, _) => _check.ShowHint();
        _verify.Click += (_, _) => _check.Check();
        _check.Changed += (_, _) => Rebuild();
        _editor.Changed += (_, _) => RefreshTabs();
        RefreshTabs();
        Rebuild();
    }

    /// <summary>The buttons of the versions, in tab order.</summary>
    public IReadOnlyList<Button> TabButtons => [.. _tabs.Controls.OfType<Button>()];

    /// <summary>The "Mój krok" button.</summary>
    public Button MyStepButton => _myStep;

    /// <summary>The "Podpowiedź" button.</summary>
    public Button HintButton => _hint;

    /// <summary>The "Sprawdź" button.</summary>
    public Button CheckButton => _verify;

    /// <summary>The column with the hint and the verdict.</summary>
    public StackPanel Feedback => _feedback;

    /// <summary>Every line of the hint and of the verdict, in order (for tests and screen readers).</summary>
    public IEnumerable<string> Texts => _feedback.Controls.Cast<Control>().Select(control => control switch
    {
        MathView { Node: { } node } => TextFormatter.Format(node),
        RichTextView { Content: { } text } => string.Concat(text.Segments.Select(SegmentText)),
        _ => control.Text,
    }).Where(text => !string.IsNullOrEmpty(text));

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        BackColor = palette.Surface;
        ForeColor = palette.Text;
        foreach (Control child in Controls)
        {
            Theme.Apply(child, palette);
        }

        StyleTabs();
        StyleFeedback();
    }

    private void RefreshTabs()
    {
        // Highlights also change the editor; the tabs are rebuilt only when the versions or the active one change.
        (int Active, string Names) shown = (_editor.ActiveVersion, string.Join('\u001f', _editor.VersionNames));
        _verify.Enabled = _check.CanCheck;
        if (shown == _shownTabs)
        {
            return;
        }

        _shownTabs = shown;
        foreach (Control old in _tabs.Controls.Cast<Control>().ToArray())
        {
            _tabs.Controls.Remove(old);
            old.Dispose();
        }

        for (int i = 0; i < _editor.VersionNames.Length; i++)
        {
            int index = i;
            string name = _editor.VersionNames[i];
            var tab = new Button { Text = name, AccessibleName = name, AccessibleRole = AccessibleRole.PageTab, AutoSize = true, Tag = index };
            tab.Click += (_, _) => _check.SelectVersion(index);
            _tabs.Controls.Add(tab);
        }

        StyleTabs();
        ArrangeContent();
    }

    private void Rebuild()
    {
        var feedback = new StackPanel { AccessibleName = Ui.VersionBarLabel, Gap = 4, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(2))) };
        if (_check.HintLevel > 0)
        {
            AddHint(feedback);
        }

        if (_check.Error is string error)
        {
            feedback.Controls.Add(new WrapLabel(error) { Tag = Bad, AccessibleRole = AccessibleRole.Alert, Padding = new Padding(LogicalToDeviceUnits(4)) });
        }
        else if (_check.Diagnosis is StepDiagnosis diagnosis)
        {
            feedback.Controls.Add(new WrapLabel(string.Format(diagnosis.IsCorrect ? Ui.StepCheckOk : Ui.StepCheckBad, diagnosis.Message))
            {
                Tag = diagnosis.IsCorrect ? Good : Bad,
                AccessibleRole = AccessibleRole.StaticText,
                Padding = new Padding(LogicalToDeviceUnits(4)),
            });
            if (diagnosis.Hint is string hint)
            {
                feedback.Controls.Add(new WrapLabel(hint) { Tag = Muted });
            }
        }

        StackPanel old = _feedback;
        _feedback = feedback;
        feedback.Visible = feedback.Controls.Count > 0;
        Controls.Add(feedback);
        Controls.Remove(old);
        old.Dispose();
        StyleFeedback();
        ArrangeContent();
    }

    // Level 1 the rule, level 2 also the elements, level 3 the explanation and the formulas of the whole step.
    private void AddHint(StackPanel feedback)
    {
        if (_check.HintStep is not Engine.Diagrams.Reduction.ReductionStep step)
        {
            feedback.Controls.Add(new WrapLabel(Ui.HintNothingToDo) { Tag = Muted });
            return;
        }

        feedback.Controls.Add(new WrapLabel(string.Format(Ui.HintRule, step.Title)) { Tag = Good, Padding = new Padding(LogicalToDeviceUnits(4)) });
        if (_check.HintLevel >= 2)
        {
            string names = string.Join(", ", step.ElementIds.Select(id => step.Before.Diagram.Elements.FirstOrDefault(element => element.Id == id)?.Name ?? id));
            feedback.Controls.Add(new WrapLabel(string.Format(Ui.HintElements, names)));
        }

        if (_check.HintLevel >= 3)
        {
            feedback.Controls.Add(new RichTextView { Content = step.Description, AccessibleName = string.Concat(step.Description.Segments.Select(SegmentText)) });
            foreach (MathNode formula in step.Formulas)
            {
                feedback.Controls.Add(new MathView(WindowsClipboard.SetText) { Node = formula, Block = true, AccessibleRole = AccessibleRole.Graphic, AccessibleName = TextFormatter.Format(formula) });
            }
        }
    }

    private void StyleTabs()
    {
        foreach (Button tab in _tabs.Controls.OfType<Button>())
        {
            bool active = tab.Tag is int index && index == _editor.ActiveVersion;
            tab.BackColor = active ? _palette.Accent : _palette.Surface;
            tab.ForeColor = active ? _palette.AccentText : _palette.Text;
            tab.FlatAppearance.BorderColor = active ? _palette.Accent : _palette.Border;
            tab.FlatAppearance.MouseOverBackColor = active ? _palette.Accent : _palette.Surface;
        }

        _row.BackColor = _palette.Surface;
        _tabs.BackColor = _palette.Surface;
    }

    private void StyleFeedback()
    {
        _feedback.BackColor = _palette.Surface;
        foreach (Control control in _feedback.Controls)
        {
            control.ForeColor = _palette.Text;
            switch (control.Tag as string)
            {
                case Good:
                    control.BackColor = _palette.HlNew;
                    break;
                case Bad:
                    control.ForeColor = _palette.ErrorText;
                    control.BackColor = _palette.ErrorBg;
                    break;
                case Muted:
                    control.ForeColor = _palette.TextMuted;
                    break;
            }
        }
    }

    private void ArrangeContent()
    {
        if (_arranging || !IsHandleCreated && ClientSize.Width <= 0)
        {
            return;
        }

        _arranging = true;
        try
        {
            int width = Math.Max(1, ClientSize.Width);
            _row.MaximumSize = new Size(width, 0);
            Size rowSize = _row.GetPreferredSize(new Size(width, 0));
            _row.SetBounds(0, 0, width, rowSize.Height);
            int y = rowSize.Height;
            _feedback.Visible = _feedback.Controls.Count > 0;
            if (_feedback.Visible)
            {
                int height = _feedback.Arrange(width);
                _feedback.SetBounds(0, y, width, height);
                y += height;
            }

            if (Height != y)
            {
                Height = y;
            }
        }
        finally
        {
            _arranging = false;
        }
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        ArrangeContent();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tips.Dispose();
        }

        base.Dispose(disposing);
    }

    private static string SegmentText(RichText.Segment segment) => segment switch
    {
        RichText.TextSegment text => text.Text,
        RichText.StrongSegment strong => strong.Text,
        RichText.ReferenceSegment reference => reference.Label,
        RichText.MathSegment math => TextFormatter.Format(math.Node),
        _ => "",
    };
}
