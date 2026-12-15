using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Diagnostics;

/// <summary>
/// The „Zgłoś problem” window (UX-047): a description, a box „dołącz schemat” and „Zapisz plik”. Built in the Visual Studio form
/// designer (<c>ProblemReportForm.Designer.cs</c>).
/// </summary>
public partial class ProblemReportForm : Form
{
    /// <summary>A window; <paramref name="palette"/> is the colours of the program (the system theme when null).</summary>
    public ProblemReportForm(ThemePalette? palette = null)
    {
        InitializeComponent();
        Icon = AppIcon.Load();
        Theme.Apply(this, palette ?? (Theme.SystemPrefersDark() ? Theme.Dark : Theme.Light));
    }

    /// <summary>What the user wrote.</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string Description { get => descriptionBox.Text; set => descriptionBox.Text = value; }

    /// <summary>Whether the user agreed to attach the diagram (off by default).</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool IncludeDiagram { get => diagramCheckBox.Checked; set => diagramCheckBox.Checked = value; }
}
