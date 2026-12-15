using System.ComponentModel;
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
        ActiveControl = taskTextBox;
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
        }

        base.Dispose(disposing);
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
