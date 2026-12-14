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
        : this(palette, SectionRegistry.Default(static () => new MainForm()))
    {
    }

    /// <summary>A start screen in <paramref name="palette"/> with the sections of <paramref name="sections"/>.</summary>
    public StartForm(ThemePalette palette, SectionRegistry sections)
    {
        ArgumentNullException.ThrowIfNull(palette);
        ArgumentNullException.ThrowIfNull(sections);
        Sections = sections;
        InitializeComponent();
        _palette = palette;

        Icon = AppIcon.Load();
        foreach (ISection section in sections.All)
        {
            Describe(TileOf(section.Kind), section);
        }

        AcceptButton = blocksButton;
        Theme.Apply(this, palette);
    }

    /// <summary>The sections the tiles come from.</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public SectionRegistry Sections { get; }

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

    // A tile shows the section from the registry: an available one by its name, an announced one with „wkrótce” and disabled.
    private void Describe(Button button, ISection section)
    {
        button.Enabled = section.IsAvailable;
        if (!section.IsAvailable)
        {
            button.Text = string.Format(Ui.SectionComingSoonFormat, section.Title, Ui.SectionSoon);
        }

        toolTip.SetToolTip(button, section.Description);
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
