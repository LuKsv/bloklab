// Atrybuty projektanta.
using System.ComponentModel;
// Wzory jako tekst.
using BlokLab.Algebra.Display;
// Kompendium teorii.
using BlokLab.Engine.Laplace.Theory;
// Własne kontrolki.
using BlokLab.WinForms.Controls;
// Wzory na ekranie.
using BlokLab.WinForms.Formulas;
// Wygląd rozwiązania.
using BlokLab.WinForms.Solving;
// Motywy.
using BlokLab.WinForms.Theming;

// Przestrzeń nazw okien Laplace’a.
namespace BlokLab.WinForms.Laplace;

/// <summary>
/// The window „Teoria transformaty Laplace’a” (F3, LDZ-034): the chapters of the compendium on the left, the formulas and
/// derivations of the chosen one on the right, search by words, and a button to the window „Tablica transformat”.
/// </summary>
// Okno teorii (klasa częściowa: kontrolki w TheoryForm.Designer.cs).
public sealed partial class TheoryForm : Form
{
    // Rozdziały na liście (po filtrze).
    private readonly List<TheorySection> _shown = [];

    // Treść wybranego rozdziału.
    private StackPanel _content = new();

    /// <summary>Builds the window with every chapter, the first one open.</summary>
    // Konstruktor.
    public TheoryForm(ThemePalette palette)
    {
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Czcionka okna.
        Font = new Font(Theme.UiFontFamily, 10F);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Ikona.
        Icon = AppIcon.Load();
        // Zapamiętujemy paletę.
        Palette = palette;
        // Wszystkie rozdziały.
        Fill(string.Empty);
        // Kolory.
        Theme.Apply(this, palette);
    }

    /// <summary>The palette of the window.</summary>
    // Paleta.
    public ThemePalette Palette { get; }

    /// <summary>Raised by the button „Tablica transformat”: the owner opens its table window.</summary>
    // Zdarzenie: prośba o tablicę.
    public event EventHandler? TableRequested;

    /// <summary>The table of contents.</summary>
    // Atrybut: projektant tego nie pokazuje (spis treści).
    [Browsable(false)]
    public ListBox SectionList => sectionList;

    /// <summary>The key of the open chapter („derivative”), or null.</summary>
    // Atrybut: projektant tego nie pokazuje (otwarty rozdział).
    [Browsable(false)]
    public string? OpenSection { get; private set; }

    /// <summary>The controls of the open chapter (title, explanation, formulas, derivations).</summary>
    // Atrybut: projektant tego nie pokazuje (treść rozdziału).
    [Browsable(false)]
    public StackPanel Content => _content;

    /// <summary>The text in the search box.</summary>
    // Atrybut: projektant tego nie zapisuje (wyszukiwanie).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Filter
    {
        // Odczyt.
        get => searchBox.Text;
        // Zapis (filtruje listę).
        set => searchBox.Text = value;
    }

    /// <summary>Opens the chapter <paramref name="sectionId"/> (clears the search); false when there is no such chapter.</summary>
    // Otwiera rozdział.
    public bool Open(string sectionId)
    {
        // Klucz nie może być null.
        ArgumentNullException.ThrowIfNull(sectionId);
        // Bez filtru: cały spis.
        Filter = string.Empty;
        // Miejsce na liście.
        int index = _shown.FindIndex(section => section.Id == sectionId);
        // Nie ma…
        if (index < 0)
        {
            // …porażka.
            return false;
        }

        // Zaznaczenie otwiera rozdział.
        sectionList.SelectedIndex = index;
        // Sukces.
        return true;
    }

    /// <summary>Asks the owner for the window „Tablica transformat”.</summary>
    // Prosi o tablicę.
    public void RequestTable() => TableRequested?.Invoke(this, EventArgs.Empty);

    // Wypełnia spis treści rozdziałami pasującymi do wyszukiwania.
    private void Fill(string filter)
    {
        // Pasujące rozdziały.
        _shown.Clear();
        // Wyszukiwanie w silniku.
        _shown.AddRange(TheoryIndex.Search(filter));
        // Lista bez migotania.
        sectionList.BeginUpdate();
        // Czyścimy.
        sectionList.Items.Clear();
        // Tytuły.
        sectionList.Items.AddRange([.. _shown.Select(section => (object)section.Title)]);
        // Koniec zmian.
        sectionList.EndUpdate();
        // Jest coś: pierwszy rozdział (albo ten sam co był).
        if (_shown.Count > 0)
        {
            // Miejsce otwartego rozdziału.
            int open = _shown.FindIndex(section => section.Id == OpenSection);
            // Zaznaczamy.
            sectionList.SelectedIndex = Math.Max(0, open);
        }
    }

    // Pokazuje treść rozdziału.
    private void Show(TheorySection section)
    {
        // Zapamiętujemy.
        OpenSection = section.Id;
        // Nowa treść.
        var content = new StackPanel { AccessibleName = section.Title, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(3))) };
        // Tytuł.
        content.Controls.Add(new WrapLabel(section.Title) { Tag = "strong", Font = new Font(Font.FontFamily, 13F, FontStyle.Bold) });
        // Wyjaśnienie.
        content.Controls.Add(new WrapLabel(section.Explanation));
        // Wzory.
        AddFormulas(content, section.Formulas);
        // Wyprowadzenia…
        foreach (TheoryDerivation derivation in section.Derivations)
        {
            // …nagłówek z odwołaniem…
            content.Controls.Add(new WrapLabel(string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.TheoryDerivationFormat, derivation.Reference)) { Tag = "strong" });
            // …linie…
            AddFormulas(content, derivation.Lines);
            // …i wynik.
            content.Controls.Add(new WrapLabel(derivation.Result) { Tag = "muted" });
        }

        // Przykład.
        if (section.Example is { } example)
        {
            // Nagłówek przykładu.
            content.Controls.Add(new WrapLabel(Ui.TheoryExample) { Tag = "strong" });
            // Opis.
            content.Controls.Add(new WrapLabel(example.Text));
            // Wzory przykładu.
            AddFormulas(content, example.Formulas);
        }

        // Stara treść.
        StackPanel old = _content;
        // Podmieniamy.
        _content = content;
        // Wstrzymujemy układ.
        contentPanel.SuspendLayout();
        // Czyścimy.
        contentPanel.Controls.Clear();
        // Dodajemy.
        contentPanel.Controls.Add(content);
        // Zwalniamy starą.
        old.Dispose();
        // Kolory treści.
        SolutionPanel.Style(contentPanel, Palette);
        // Układ.
        Arrange();
        // Wznawiamy.
        contentPanel.ResumeLayout();
        // Na górę.
        contentPanel.AutoScrollPosition = Point.Empty;
    }

    // Dodaje wzory jako bloki.
    private static void AddFormulas(StackPanel content, IEnumerable<MathNode> formulas)
    {
        // Każdy wzór…
        foreach (MathNode formula in formulas)
        {
            // …jako blok z opisem dla czytników ekranu.
            content.Controls.Add(new MathView(WindowsClipboard.SetText) { Node = formula, Block = true, FitWidth = true, AccessibleRole = AccessibleRole.Graphic, AccessibleName = TextFormatter.Format(formula) });
        }
    }

    // Układa treść na szerokość panelu.
    private void Arrange()
    {
        // Szerokość bez paska przewijania.
        int width = Math.Max(1, contentPanel.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);
        // Układamy.
        _content.Arrange(width);
        // Położenie z przewinięciem.
        _content.Location = new Point(contentPanel.AutoScrollPosition.X, contentPanel.AutoScrollPosition.Y);
    }

    // Wybrany rozdział na liście.
    private void sectionList_SelectedIndexChanged(object? sender, EventArgs e)
    {
        // Jest zaznaczenie…
        if (sectionList.SelectedIndex >= 0 && sectionList.SelectedIndex < _shown.Count)
        {
            // …pokazujemy rozdział.
            Show(_shown[sectionList.SelectedIndex]);
        }
    }

    // Zmiana wyszukiwania.
    private void searchBox_TextChanged(object? sender, EventArgs e) => Fill(searchBox.Text);

    // Zmiana rozmiaru: nowy układ.
    private void contentPanel_Resize(object? sender, EventArgs e) => Arrange();

    // Przycisk tablicy.
    private void tableButton_Click(object? sender, EventArgs e) => RequestTable();

    // Przycisk „Zamknij”.
    private void closeButton_Click(object? sender, EventArgs e) => Close();

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne…
        if (disposing)
        {
            // …treść rozdziału (także gdy nie jest w panelu).
            _content.Dispose();
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }
}
