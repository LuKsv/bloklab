using System.ComponentModel;
using System.Drawing.Drawing2D;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Start;

/// <summary>
/// The start screen: the choice of a section (D15, docs/UX.md §10). A gradient background, a greeting, a card for every section of the
/// <see cref="SectionRegistry"/> and a strip with the last opened files. Built in the Visual Studio form designer
/// (<c>StartForm.Designer.cs</c>); this file holds the behaviour.
/// </summary>
public partial class StartForm : Form
{
    /// <summary>How many recent files the strip shows.</summary>
    public const int RecentShown = 3;

    private readonly ThemePalette _palette;
    private readonly List<string> _recent = [];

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
        : this(palette, sections, null, [])
    {
    }

    /// <summary>A start screen that greets <paramref name="userName"/> and offers <paramref name="recentFiles"/> (only the existing ones, three at most).</summary>
    public StartForm(ThemePalette palette, SectionRegistry sections, string? userName, IEnumerable<string> recentFiles)
    {
        ArgumentNullException.ThrowIfNull(palette);
        ArgumentNullException.ThrowIfNull(sections);
        ArgumentNullException.ThrowIfNull(recentFiles);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        KeyPreview = true;
        Sections = sections;
        InitializeComponent();
        _palette = palette;

        Icon = AppIcon.Load();
        int number = 0;
        foreach (ISection section in sections.All)
        {
            number++;
            SectionCard? card = CardOrNull(section.Kind);
            if (card is not null)
            {
                card.Section = section;
                card.Number = number;
            }
        }

        foreach (StartSection kind in Enum.GetValues<StartSection>())
        {
            if (sections.Find(kind) is null && CardOrNull(kind) is { } card)
            {
                card.Visible = false;
            }
        }

        headingLabel.Text = string.IsNullOrWhiteSpace(userName) ? Ui.SectionsHeading : string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.StartGreetingFormat, userName);
        _recent.AddRange(recentFiles.Where(File.Exists).Take(RecentShown));
        FillRecent();
        FillShortcuts();
        Theme.Apply(this, palette);
        ApplyColors();
        ActiveControl = Cards.FirstOrDefault(card => card.IsAvailable) ?? ActiveControl;
    }

    /// <summary>The sections the cards come from.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public SectionRegistry Sections { get; }

    /// <summary>The section the user chose, or null while none was (the window was closed).</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public StartSection? Chosen { get; private set; }

    /// <summary>A file the user chose to continue with (the recent files strip or „Kontynuuj”); null when a section was chosen with a card.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? OpenPath { get; private set; }

    /// <summary>The recent files shown in the strip, newest first.</summary>
    [Browsable(false)]
    public IReadOnlyList<string> RecentFiles => _recent;

    /// <summary>The links of the recent files strip.</summary>
    [Browsable(false)]
    public IEnumerable<LinkLabel> RecentLinks => recentPanel.Controls.OfType<LinkLabel>();

    /// <summary>The „Kontynuuj ostatni schemat” button (hidden when there is no recent file).</summary>
    [Browsable(false)]
    public Button ContinueButton => continueButton;

    /// <summary>The „Zawsze otwieraj ten dział” box: whether the program should skip this screen next time.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool RememberChoice { get => rememberCheckBox.Checked; set => rememberCheckBox.Checked = value; }

    /// <summary>How a shortcut window is shown (modal over the start screen); tests replace it.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<Form>? ShowShortcutWindow { get; set; }

    /// <summary>The buttons of the shortcut row.</summary>
    [Browsable(false)]
    public IEnumerable<Button> ShortcutButtons => shortcutsPanel.Controls.OfType<Button>();

    /// <summary>Opens the window of a shortcut without entering the editor; false when there is no such shortcut.</summary>
    public bool OpenShortcut(string id)
    {
        StartShortcut? shortcut = StartShortcut.Default.FirstOrDefault(item => item.Id == id);
        if (shortcut is null)
        {
            return false;
        }

        using Form window = shortcut.Create(_palette);
        if (ShowShortcutWindow is { } show)
        {
            show(window);
        }
        else
        {
            _ = window.ShowDialog(this);
        }

        return true;
    }

    /// <summary>The greeting above the cards.</summary>
    [Browsable(false)]
    public string Greeting => headingLabel.Text;

    /// <summary>All the cards in the order of the grid.</summary>
    [Browsable(false)]
    public IEnumerable<SectionCard> Cards => tilesPanel.Controls.OfType<SectionCard>();

    /// <summary>The card of a section, for tests and callers.</summary>
    public SectionCard TileOf(StartSection section) => CardOrNull(section)!;

    /// <summary>Chooses a section as a click on its card does; nothing when the section does not exist or is not available.</summary>
    public void Choose(StartSection section)
    {
        if (Sections.Find(section) is not { IsAvailable: true })
        {
            return;
        }

        Chosen = section;
        DialogResult = DialogResult.OK;
        Close();
    }

    /// <summary>Continues with a file in the block diagrams (the recent files strip and „Kontynuuj”).</summary>
    public void Continue(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (Sections.Find(StartSection.Blocks) is not { IsAvailable: true })
        {
            return;
        }

        OpenPath = path;
        Choose(StartSection.Blocks);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        ThemeLook look = ThemeLook.For(_palette);
        using var brush = new LinearGradientBrush(ClientRectangle, look.GradientFrom, look.GradientTo, LinearGradientMode.Vertical);
        e.Graphics.FillRectangle(brush, ClientRectangle);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.Apply(this, _palette);
        ApplyColors();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (HandleKey(e.KeyCode))
        {
            e.Handled = e.SuppressKeyPress = true;
        }
    }

    /// <summary>Reacts to a key of the start screen: arrows move between the cards, 1–5 choose the card with that number, Esc closes; true when the key was used.</summary>
    public bool HandleKey(Keys key)
    {
        switch (key)
        {
            case Keys.Escape:
                DialogResult = DialogResult.Cancel;
                Close();
                return true;
            case Keys.Left or Keys.Right or Keys.Up or Keys.Down:
                SectionCard? next = Neighbour(key);
                if (next is not null)
                {
                    next.Focus();
                }

                return true;
            case >= Keys.D1 and <= Keys.D9:
                return ChooseNumber(key - Keys.D0);
            case >= Keys.NumPad1 and <= Keys.NumPad9:
                return ChooseNumber(key - Keys.NumPad0);
            default:
                return false;
        }
    }

    private bool ChooseNumber(int number)
    {
        SectionCard? card = Cards.FirstOrDefault(item => item.Visible && item.Number == number);
        if (card is null)
        {
            return false;
        }

        _ = card.TryChoose();
        return true;
    }

    // The card to the left or right in the order of the grid; above or below the one nearest in the column.
    private SectionCard? Neighbour(Keys key)
    {
        SectionCard[] cards = [.. Cards.Where(card => card.Visible)];
        SectionCard? current = cards.FirstOrDefault(card => card.ContainsFocus) ?? cards.FirstOrDefault();
        if (current is null)
        {
            return null;
        }

        int index = Array.IndexOf(cards, current);
        switch (key)
        {
            case Keys.Left:
                return index > 0 ? cards[index - 1] : current;
            case Keys.Right:
                return index < cards.Length - 1 ? cards[index + 1] : current;
            default:
                int direction = key == Keys.Down ? 1 : -1;
                return cards
                    .Where(card => Math.Sign(card.Top - current.Top) == direction)
                    .OrderBy(card => Math.Abs(card.Top - current.Top))
                    .ThenBy(card => Math.Abs(card.Left - current.Left))
                    .FirstOrDefault() ?? current;
        }
    }

    private SectionCard? CardOrNull(StartSection section) => section switch
    {
        StartSection.Blocks => blocksCard,
        StartSection.Electrical => electricalCard,
        StartSection.Mechanical => mechanicalCard,
        StartSection.Time => timeCard,
        _ => frequencyCard,
    };

    // The texts on the gradient are light (white in the light theme, the normal text colour in the dark one).
    private void ApplyColors()
    {
        Color onGradient = _palette.IsDark ? _palette.Text : _palette.AccentText;
        headingLabel.ForeColor = leadLabel.ForeColor = recentLabel.ForeColor = rememberCheckBox.ForeColor = onGradient;
        foreach (LinkLabel link in RecentLinks)
        {
            link.LinkColor = link.ActiveLinkColor = link.VisitedLinkColor = link.ForeColor = onGradient;
        }
    }

    private void FillShortcuts()
    {
        foreach (StartShortcut shortcut in StartShortcut.Default)
        {
            var button = new AccentButton { Text = shortcut.Title, AccessibleName = shortcut.Title, Tag = shortcut.Id, BackColor = Color.Transparent, Margin = new Padding(4, 0, 4, 0), Width = 130 };
            button.Click += (_, _) => OpenShortcut(shortcut.Id);
            shortcutsPanel.Controls.Add(button);
        }
    }

    private void FillRecent()
    {
        bool any = _recent.Count > 0;
        recentLabel.Visible = recentPanel.Visible = continueButton.Visible = any;
        foreach (string path in _recent)
        {
            var link = new LinkLabel
            {
                Text = Path.GetFileName(path),
                AutoSize = true,
                Margin = new Padding(4, 4, 16, 4),
                Tag = path,
                AccessibleName = Path.GetFileName(path),
            };
            link.LinkClicked += (_, _) => Continue(path);
            toolTip.SetToolTip(link, path);
            recentPanel.Controls.Add(link);
        }
    }

    private void card_SectionChosen(object? sender, EventArgs e)
    {
        if (sender is SectionCard { Section: { } section })
        {
            Choose(section.Kind);
        }
    }

    private void continueButton_Click(object? sender, EventArgs e)
    {
        if (_recent.Count > 0)
        {
            Continue(_recent[0]);
        }
    }
}
