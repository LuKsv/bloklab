using System.ComponentModel;
using BlokLab.Engine.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Laplace;

/// <summary>
/// The window of the section „Transformata Laplace’a” (LDZ-002): the common frame <see cref="SectionShell"/> with the kinds of
/// tasks on the left, the task and its preview in the middle and the solution on the right. Built in the Visual Studio form
/// designer (<c>LaplaceForm.Designer.cs</c>); this file holds the behaviour. The solving comes in the next steps of the plan.
/// </summary>
public partial class LaplaceForm : SectionShell
{
    /// <summary>A window in the colours of the system theme (also what the designer creates).</summary>
    public LaplaceForm()
        : this(Theme.SystemPrefersDark() ? Theme.Dark : Theme.Light)
    {
    }

    /// <summary>A window in <paramref name="palette"/>.</summary>
    public LaplaceForm(ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        InitializeComponent();
        Palette = palette;
        Icon = AppIcon.Load();
        Theme.Apply(this, palette);
        SetUpKinds();
        ActiveControl = taskTextBox;
    }

    /// <summary>The kinds of tasks that already have an engine; the others are greyed out with the hint „wkrótce”.</summary>
    public static IReadOnlySet<LaplaceTaskKind> AvailableKinds { get; } =
        new HashSet<LaplaceTaskKind> { LaplaceTaskKind.Inverse, LaplaceTaskKind.LimitValues };

    /// <summary>The buttons of the kinds of tasks in the order of the panel (Alt+1…6).</summary>
    [Browsable(false)]
    public IReadOnlyList<LaplaceKindButton> KindButtons =>
        [inverseKindButton, forwardKindButton, equationKindButton, systemKindButton, convolutionKindButton, limitsKindButton];

    /// <summary>The template of a task of <paramref name="kind"/>; „…” marks the places to fill in.</summary>
    public static string TemplateOf(LaplaceTaskKind kind) => kind switch
    {
        LaplaceTaskKind.Inverse => Ui.LaplaceTemplateInverse,
        LaplaceTaskKind.Forward => Ui.LaplaceTemplateForward,
        LaplaceTaskKind.DifferentialEquation => Ui.LaplaceTemplateEquation,
        LaplaceTaskKind.EquationSystem => Ui.LaplaceTemplateSystem,
        LaplaceTaskKind.Convolution => Ui.LaplaceTemplateConvolution,
        LaplaceTaskKind.LimitValues => Ui.LaplaceTemplateLimits,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    /// <summary>
    /// Puts the template of <paramref name="kind"/> into the task box and selects its first place to fill in, so typing
    /// replaces it. A kind without an engine does nothing.
    /// </summary>
    /// <returns>True when the template was inserted.</returns>
    public bool ChooseKind(LaplaceTaskKind kind)
    {
        if (!AvailableKinds.Contains(kind))
        {
            return false;
        }

        string template = TemplateOf(kind);
        taskTextBox.Text = template;
        int place = template.IndexOf(Ui.LaplaceTemplatePlaceholder, StringComparison.Ordinal);
        taskTextBox.Focus();
        taskTextBox.Select(Math.Max(0, place), place < 0 ? 0 : Ui.LaplaceTemplatePlaceholder.Length);
        return true;
    }

    /// <summary>Handles the shortcuts Alt+1…6 of the kinds of tasks; true when <paramref name="keyData"/> is one of them.</summary>
    internal bool PressKey(Keys keyData)
    {
        int digit = (int)(keyData & Keys.KeyCode) - (int)Keys.D1;
        if ((keyData & Keys.Modifiers) != Keys.Alt || digit < 0 || digit >= KindButtons.Count)
        {
            return false;
        }

        ChooseKind(KindButtons[digit].Kind);
        return true;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData) => PressKey(keyData) || base.ProcessCmdKey(ref msg, keyData);

    private void SetUpKinds()
    {
        for (int i = 0; i < KindButtons.Count; i++)
        {
            LaplaceKindButton button = KindButtons[i];
            bool available = AvailableKinds.Contains(button.Kind);
            button.Enabled = available;
            string name = available ? button.Text : string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.LaplaceKindSoonFormat, button.Text);
            button.AccessibleDescription = available
                ? string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.LaplaceKindShortcutFormat, button.Text, i + 1)
                : Ui.LaplaceKindSoonHint;
            kindToolTip.SetToolTip(button, available ? button.AccessibleDescription : name);
        }
    }

    /// <summary>The colours of the window.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ThemePalette Palette { get; private set; }

    /// <summary>The text of the task as the user typed it.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string TaskText { get => taskTextBox.Text; set => taskTextBox.Text = value; }

    /// <summary>The box of the task.</summary>
    [Browsable(false)]
    public TextBox TaskBox => taskTextBox;

    /// <summary>The place of the preview of the task (filled in LDZ-004).</summary>
    [Browsable(false)]
    public Panel PreviewArea => previewPanel;

    /// <summary>The text shown in the solution panel while there is no solution.</summary>
    [Browsable(false)]
    public string SolutionPlaceholder => solutionEmptyLabel.Text;

    /// <summary>Colours the window in <paramref name="palette"/>.</summary>
    public void ApplyPalette(ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        Palette = palette;
        Theme.Apply(this, palette);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.Apply(this, Palette);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Icon?.Dispose();
            kindToolTip.Dispose();
        }

        base.Dispose(disposing);
    }

    private void kindButton_Click(object? sender, EventArgs e)
    {
        if (sender is LaplaceKindButton button)
        {
            ChooseKind(button.Kind);
        }
    }

    private void changeSectionMenuItem_Click(object? sender, EventArgs e) => ChangeSection();

    private void exitMenuItem_Click(object? sender, EventArgs e) => Close();

    private void clearMenuItem_Click(object? sender, EventArgs e)
    {
        taskTextBox.Clear();
        taskTextBox.Focus();
    }

    private void aboutMenuItem_Click(object? sender, EventArgs e) => MessageBox.Show(this, Ui.LaplaceAboutText, Ui.SectionLaplace);
}
