// Biblioteki: atrybuty projektanta, grafika; potem przestrzenie nazw projektu.
using System.ComponentModel;
using System.Drawing.Drawing2D;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw ekranu startowego.
namespace BlokLab.WinForms.Start;

/// <summary>
/// The start screen: the choice of a section (D15, docs/UX.md §10). A gradient background, a greeting, a card for every section of the
/// <see cref="SectionRegistry"/> and a strip with the last opened files. Built in the Visual Studio form designer
/// (<c>StartForm.Designer.cs</c>); this file holds the behaviour.
/// </summary>
// Ekran wyboru działu; klasa częściowa, dziedziczy po Form.
public partial class StartForm : Form
{
    /// <summary>How many recent files the strip shows.</summary>
    // Liczba pokazanych ostatnich plików.
    public const int RecentShown = 3;

    // Paleta.
    private readonly ThemePalette _palette;
    // Ostatnie pliki.
    private readonly List<string> _recent = [];

    /// <summary>A start screen in the colours of the system theme (also what the designer creates).</summary>
    // Konstruktor bez parametrów (dla projektanta).
    public StartForm()
        : this(Theme.SystemPrefersDark() ? Theme.Dark : Theme.Light)
    {
    }

    /// <summary>A start screen in <paramref name="palette"/>.</summary>
    // Konstruktor z paletą.
    public StartForm(ThemePalette palette)
        : this(palette, SectionRegistry.Default(static () => new MainForm()))
    {
    }

    /// <summary>A start screen in <paramref name="palette"/> with the sections of <paramref name="sections"/>.</summary>
    // Konstruktor z działami.
    public StartForm(ThemePalette palette, SectionRegistry sections)
        : this(palette, sections, null, [])
    {
    }

    /// <summary>A start screen that greets <paramref name="userName"/> and offers <paramref name="recentFiles"/> (only the existing ones, three at most).</summary>
    // Główny konstruktor.
    public StartForm(ThemePalette palette, SectionRegistry sections, string? userName, IEnumerable<string> recentFiles)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Działy nie mogą być null.
        ArgumentNullException.ThrowIfNull(sections);
        // Pliki nie mogą być null.
        ArgumentNullException.ThrowIfNull(recentFiles);
        // Bez migotania, rysowanie własne.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        // Okno dostaje klawisze.
        KeyPreview = true;
        // Działy.
        Sections = sections;
        // Kontrolki z projektanta.
        InitializeComponent();
        // Paleta.
        _palette = palette;

        // Ikona.
        Icon = AppIcon.Load();
        // Numer.
        int number = 0;
        // Dla każdego działu…
        foreach (ISection section in sections.All)
        {
            // …numer…
            number++;
            // …kafelek…
            SectionCard? card = CardOrNull(section.Kind);
            // …jest…
            if (card is not null)
            {
                // …dział…
                card.Section = section;
                // …numer.
                card.Number = number;
            }
        }

        // Dla każdego rodzaju…
        foreach (StartSection kind in Enum.GetValues<StartSection>())
        {
            // …brak działu…
            if (sections.Find(kind) is null && CardOrNull(kind) is { } card)
            {
                // …ukrywamy kafelek.
                card.Visible = false;
            }
        }

        // Powitanie.
        headingLabel.Text = string.IsNullOrWhiteSpace(userName) ? Ui.SectionsHeading : string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.StartGreetingFormat, userName);
        // Ostatnie istniejące pliki.
        _recent.AddRange(recentFiles.Where(File.Exists).Take(RecentShown));
        // Odnośniki.
        FillRecent();
        // Motyw.
        Theme.Apply(this, palette);
        // Kolory.
        ApplyColors();
        // Fokus na pierwszym dostępnym.
        ActiveControl = Cards.FirstOrDefault(card => card.IsAvailable) ?? ActiveControl;
    }

    /// <summary>The sections the cards come from.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (działy).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public SectionRegistry Sections { get; }

    /// <summary>The section the user chose, or null while none was (the window was closed).</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (wybrany dział).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public StartSection? Chosen { get; private set; }

    /// <summary>A file the user chose to continue with (the recent files strip or „Kontynuuj”); null when a section was chosen with a card.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (plik do otwarcia).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? OpenPath { get; private set; }

    /// <summary>The recent files shown in the strip, newest first.</summary>
    // Atrybut: projektant tego nie pokazuje (ostatnie pliki).
    [Browsable(false)]
    public IReadOnlyList<string> RecentFiles => _recent;

    /// <summary>The links of the recent files strip.</summary>
    // Atrybut: projektant tego nie pokazuje (odnośniki).
    [Browsable(false)]
    public IEnumerable<LinkLabel> RecentLinks => recentPanel.Controls.OfType<LinkLabel>();

    /// <summary>The „Kontynuuj ostatni schemat” button (hidden when there is no recent file).</summary>
    // Atrybut: projektant tego nie pokazuje (przycisk „Kontynuuj”).
    [Browsable(false)]
    public Button ContinueButton => continueButton;

    /// <summary>The „Zawsze otwieraj ten dział” box: whether the program should skip this screen next time.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (zapamiętaj wybór).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool RememberChoice { get => rememberCheckBox.Checked; set => rememberCheckBox.Checked = value; }

    /// <summary>The greeting above the cards.</summary>
    // Atrybut: projektant tego nie pokazuje (powitanie).
    [Browsable(false)]
    public string Greeting => headingLabel.Text;

    /// <summary>All the cards in the order of the grid.</summary>
    // Atrybut: projektant tego nie pokazuje (kafelki).
    [Browsable(false)]
    public IEnumerable<SectionCard> Cards => tilesPanel.Controls.OfType<SectionCard>();

    /// <summary>The card of a section, for tests and callers.</summary>
    // Kafelek działu.
    public SectionCard TileOf(StartSection section) => CardOrNull(section)!;

    /// <summary>Chooses a section as a click on its card does; nothing when the section does not exist or is not available.</summary>
    // Wybiera dział.
    public void Choose(StartSection section)
    {
        // Niedostępny…
        if (Sections.Find(section) is not { IsAvailable: true })
        {
            // …koniec.
            return;
        }

        // Wybór.
        Chosen = section;
        // Wynik okna.
        DialogResult = DialogResult.OK;
        // Zamykamy.
        Close();
    }

    /// <summary>Continues with a file in the block diagrams (the recent files strip and „Kontynuuj”).</summary>
    // Kontynuuje pracę z plikiem.
    public void Continue(string path)
    {
        // Ścieżka nie może być pusta.
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        // Brak schematów…
        if (Sections.Find(StartSection.Blocks) is not { IsAvailable: true })
        {
            // …koniec.
            return;
        }

        // Plik.
        OpenPath = path;
        // Schematy.
        Choose(StartSection.Blocks);
    }

    // Tło.
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // Wygląd.
        ThemeLook look = ThemeLook.For(_palette);
        // Pędzel.
        using var brush = new SolidBrush(look.Backdrop);
        // Wypełniamy.
        e.Graphics.FillRectangle(brush, ClientRectangle);
    }

    // Po utworzeniu uchwytu okna…
    protected override void OnHandleCreated(EventArgs e)
    {
        // …metoda bazowa…
        base.OnHandleCreated(e);
        // …motyw…
        Theme.Apply(this, _palette);
        // …kolory.
        ApplyColors();
    }

    // Klawisz.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Metoda bazowa.
        base.OnKeyDown(e);
        // Obsłużony…
        if (HandleKey(e.KeyCode))
        {
            // …bez dalszej obsługi.
            e.Handled = e.SuppressKeyPress = true;
        }
    }

    /// <summary>Reacts to a key of the start screen: arrows move between the cards, 1–6 choose the card with that number, Esc closes; true when the key was used.</summary>
    // Obsługuje klawisz; zwraca, czy obsłużony.
    public bool HandleKey(Keys key)
    {
        // Według klawisza…
        switch (key)
        {
            // …Escape…
            case Keys.Escape:
                // …anulowano…
                DialogResult = DialogResult.Cancel;
                // …zamykamy…
                Close();
                // …obsłużony.
                return true;
            // Strzałki…
            case Keys.Left or Keys.Right or Keys.Up or Keys.Down:
                // …sąsiad…
                SectionCard? next = Neighbour(key);
                // …jest…
                if (next is not null)
                {
                    // …fokus…
                    next.Focus();
                }

                // …obsłużony.
                return true;
            // Cyfry…
            case >= Keys.D1 and <= Keys.D9:
                // …wybór numeru.
                return ChooseNumber(key - Keys.D0);
            // Klawiatura numeryczna…
            case >= Keys.NumPad1 and <= Keys.NumPad9:
                // …wybór numeru.
                return ChooseNumber(key - Keys.NumPad0);
            // Inne…
            default:
                // …nieobsłużony.
                return false;
        }
    }

    // Wybiera dział o numerze.
    private bool ChooseNumber(int number)
    {
        // Kafelek.
        SectionCard? card = Cards.FirstOrDefault(item => item.Visible && item.Number == number);
        // Brak…
        if (card is null)
        {
            // …fałsz.
            return false;
        }

        // Wybieramy.
        _ = card.TryChoose();
        // Obsłużony.
        return true;
    }

    // The card to the left or right in the order of the grid; above or below the one nearest in the column.
    private SectionCard? Neighbour(Keys key)
    {
        // Widoczne kafelki.
        SectionCard[] cards = [.. Cards.Where(card => card.Visible)];
        // Bieżący.
        SectionCard? current = cards.FirstOrDefault(card => card.ContainsFocus) ?? cards.FirstOrDefault();
        // Brak…
        if (current is null)
        {
            // …null.
            return null;
        }

        // Indeks.
        int index = Array.IndexOf(cards, current);
        // Według klawisza…
        switch (key)
        {
            // …lewo…
            case Keys.Left:
                // …poprzedni…
                return index > 0 ? cards[index - 1] : current;
            // …prawo…
            case Keys.Right:
                // …następny…
                return index < cards.Length - 1 ? cards[index + 1] : current;
            // …góra/dół…
            default:
                // …kierunek…
                int direction = key == Keys.Down ? 1 : -1;
                // …najbliższy w kolumnie.
                return cards
                    .Where(card => Math.Sign(card.Top - current.Top) == direction)
                    .OrderBy(card => Math.Abs(card.Top - current.Top))
                    .ThenBy(card => Math.Abs(card.Left - current.Left))
                    .FirstOrDefault() ?? current;
        }
    }

    // Kafelek dla rodzaju.
    private SectionCard? CardOrNull(StartSection section) => section switch
    {
        // Schematy.
        StartSection.Blocks => blocksCard,
        // Elektryczne.
        StartSection.Electrical => electricalCard,
        // Mechaniczne.
        StartSection.Mechanical => mechanicalCard,
        // Czas.
        StartSection.Time => timeCard,
        // Częstotliwość.
        StartSection.Frequency => frequencyCard,
        // Laplace.
        StartSection.Laplace => laplaceCard,
        // Brak.
        _ => null,
    };

    // The texts stand on the calm background of the theme: normal text, a muted lead and links in the link colour.
    private void ApplyColors()
    {
        // Kolor tekstów.
        headingLabel.ForeColor = recentLabel.ForeColor = rememberCheckBox.ForeColor = _palette.Text;
        // Kolor wstępu.
        leadLabel.ForeColor = _palette.TextMuted;
        // Dla każdego odnośnika…
        foreach (LinkLabel link in RecentLinks)
        {
            // …kolor.
            link.LinkColor = link.ActiveLinkColor = link.VisitedLinkColor = link.ForeColor = _palette.Link;
        }
    }

    // Wypełnia ostatnie pliki.
    private void FillRecent()
    {
        // Czy są.
        bool any = _recent.Count > 0;
        // Widoczność.
        recentLabel.Visible = recentPanel.Visible = continueButton.Visible = any;
        // Dla każdego pliku…
        foreach (string path in _recent)
        {
            // …odnośnik…
            var link = new LinkLabel
            {
                // …nazwa…
                Text = Path.GetFileName(path),
                // …rozmiar automatyczny…
                AutoSize = true,
                // …margines…
                Margin = new Padding(4, 4, 16, 4),
                // …ścieżka…
                Tag = path,
                // …nazwa dla czytników ekranu…
                AccessibleName = Path.GetFileName(path),
            };
            // …klik kontynuuje…
            link.LinkClicked += (_, _) => Continue(path);
            // …podpowiedź…
            toolTip.SetToolTip(link, path);
            // …dodajemy.
            recentPanel.Controls.Add(link);
        }
    }

    // Wybrano dział na kafelku.
    private void card_SectionChosen(object? sender, EventArgs e)
    {
        // Kafelek z działem…
        if (sender is SectionCard { Section: { } section })
        {
            // …wybieramy.
            Choose(section.Kind);
        }
    }

    // Klik „Kontynuuj”.
    private void continueButton_Click(object? sender, EventArgs e)
    {
        // Są pliki…
        if (_recent.Count > 0)
        {
            // …najnowszy.
            Continue(_recent[0]);
        }
    }
}
