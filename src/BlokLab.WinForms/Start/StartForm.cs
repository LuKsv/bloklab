using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Start;

/// <summary>
/// The start screen: the choice of a section (D15). Built in the Visual Studio form designer
/// (<c>StartForm.Designer.cs</c>); this file holds the behaviour. Only the block diagrams exist so far,
/// the other sections show „wkrótce” and cannot be opened.
/// </summary>
public partial class StartForm : Form
{
    private readonly ThemePalette _palette;

    /// <summary>A start screen in the colours of the system theme (also what the designer creates).</summary>
    public StartForm()
        : this(Theme.SystemPrefersDark() ? Theme.Dark : Theme.Light)
    {
    }

    /// <summary>A start screen in <paramref name="palette"/>.</summary>
    public StartForm(ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        InitializeComponent();
        _palette = palette;

        Icon = AppIcon.Load();
        MarkAsComingSoon(electricalButton, Ui.SectionElectrical, Ui.SectionElectricalLead);
        MarkAsComingSoon(mechanicalButton, Ui.SectionMechanical, Ui.SectionMechanicalLead);
        MarkAsComingSoon(timeButton, Ui.SectionTime, Ui.SectionTimeLead);
        MarkAsComingSoon(frequencyButton, Ui.SectionFrequency, Ui.SectionFrequencyLead);
        toolTip.SetToolTip(blocksButton, Ui.SectionBlocksLead);
        AcceptButton = blocksButton;
        Theme.Apply(this, palette);
    }

    /// <summary>The section the user chose, or null while none was (the window was closed).</summary>
    public StartSection? Chosen { get; private set; }

    /// <summary>The tile of a section, for tests and callers.</summary>
    public Button TileOf(StartSection section) => section switch
    {
        StartSection.Blocks => blocksButton,
        StartSection.Electrical => electricalButton,
        StartSection.Mechanical => mechanicalButton,
        StartSection.Time => timeButton,
        _ => frequencyButton,
    };

    /// <summary>Chooses a section as a click on its tile does.</summary>
    public void Choose(StartSection section)
    {
        if (!TileOf(section).Enabled)
        {
            return;
        }

        Chosen = section;
        DialogResult = DialogResult.OK;
        Close();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.Apply(this, _palette);
    }

    private void MarkAsComingSoon(Button button, string title, string lead)
    {
        button.Text = string.Format(Ui.SectionComingSoonFormat, title, Ui.SectionSoon);
        button.Enabled = false;
        toolTip.SetToolTip(button, lead);
    }

    private void blocksButton_Click(object? sender, EventArgs e) => Choose(StartSection.Blocks);

    // The tiles of sections that do not exist yet are disabled; this handler is where they will open (later steps).
    private void sectionButton_Click(object? sender, EventArgs e)
    {
        if (sender is Button button)
        {
            foreach (StartSection section in Enum.GetValues<StartSection>())
            {
                if (ReferenceEquals(TileOf(section), button))
                {
                    Choose(section);
                }
            }
        }
    }
}
