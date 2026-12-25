// Biblioteki: kolekcje niezmienne, atrybuty projektanta; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using System.ComponentModel;
using BlokLab.Editing;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw pomocy.
namespace BlokLab.WinForms.Help;

/// <summary>
/// The „Skróty klawiszowe” window (the twin of the website's <c>ShortcutHelpDialog</c>): every shortcut of
/// <see cref="ShortcutRegistry"/> in groups (elements, editing, view, solving, help) with the same descriptions as the page.
/// Escape, Enter, „Zamknij” and the key „?” close it.
/// </summary>
// Okno skrótów klawiszowych z wyszukiwaniem; klasa częściowa, dziedziczy po Form.
public sealed partial class ShortcutHelpForm : Form
{
    // Pozycje pomocy.
    private readonly ImmutableArray<ShortcutHelpItem> _items;

    /// <summary>A window listing <paramref name="shortcuts"/> in <paramref name="palette"/>.</summary>
    // Konstruktor.
    public ShortcutHelpForm(ShortcutRegistry shortcuts, ThemePalette palette)
    {
        // Skróty nie mogą być null.
        ArgumentNullException.ThrowIfNull(shortcuts);
        // Paleta nie może być null.
        ArgumentNullException.ThrowIfNull(palette);
        // Czcionka okna.
        Font = new Font(Theme.UiFontFamily, 9F);
        // Kontrolki z projektanta.
        InitializeComponent();
        // Ikona.
        Icon = AppIcon.Load();
        // Paleta.
        Palette = palette;
        // Pozycje.
        _items = [.. shortcuts.Help];
        // Lista bez filtra.
        Fill(string.Empty);
        // Motyw.
        Theme.Apply(this, palette);
    }

    /// <summary>The colours of the window.</summary>
    // Paleta.
    public ThemePalette Palette { get; }

    /// <summary>The list with the shortcuts.</summary>
    // Atrybut: projektant tego nie pokazuje (lista).
    [Browsable(false)]
    public ListView ShortcutList => shortcutList;

    /// <summary>The text that narrows the list (keys or description containing it, case ignored).</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (filtr).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Filter
    {
        // Odczyt.
        get => searchBox.Text;
        // Zapis.
        set => searchBox.Text = value;
    }

    /// <summary>The „Zamknij” button.</summary>
    // Atrybut: projektant tego nie pokazuje (przycisk „Zamknij”).
    [Browsable(false)]
    public Button CloseButton => closeButton;

    /// <summary>The Polish name of a group of shortcuts.</summary>
    // Nazwa grupy.
    public static string GroupName(ShortcutGroup group) => group switch
    {
        // Elementy.
        ShortcutGroup.Elements => Ui.ShortcutGroupElements,
        // Edycja.
        ShortcutGroup.Editing => Ui.ShortcutGroupEditing,
        // Widok.
        ShortcutGroup.View => Ui.ShortcutGroupView,
        // Rozwiązywanie.
        ShortcutGroup.Solving => Ui.ShortcutGroupSolving,
        // Pomoc.
        _ => Ui.ShortcutGroupHelp,
    };

    /// <summary>Whether <paramref name="key"/> with Shift is the help key „?”, which closes the window.</summary>
    // Czy klawisz „?”.
    internal static bool IsHelpKey(Keys key) => key == (Keys.OemQuestion | Keys.Shift);

    // Po utworzeniu uchwytu okna…
    protected override void OnHandleCreated(EventArgs e)
    {
        // …metoda bazowa…
        base.OnHandleCreated(e);
        // …motyw.
        Theme.Apply(this, Palette);
    }

    // Klawisz.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Metoda bazowa.
        base.OnKeyDown(e);
        // „?” poza polem szukania…
        if (IsHelpKey(e.KeyData) && !searchBox.Focused)
        {
            // …obsłużony…
            e.Handled = true;
            // …zamykamy.
            Close();
        }
    }

    // Po pokazaniu…
    protected override void OnShown(EventArgs e)
    {
        // …metoda bazowa…
        base.OnShown(e);
        // …fokus na „Zamknij”.
        closeButton.Focus();
    }

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne…
        if (disposing)
        {
            // …ikona.
            Icon?.Dispose();
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }

    // Zmiana filtra.
    private void searchBox_TextChanged(object? sender, EventArgs e) => Fill(searchBox.Text.Trim());

    // One list group per group of shortcuts, in the order of the registry; only the shortcuts that contain the filter.
    private void Fill(string filter)
    {
        // Wstrzymujemy odświeżanie.
        shortcutList.BeginUpdate();
        // Czyścimy pozycje.
        shortcutList.Items.Clear();
        // Czyścimy grupy.
        shortcutList.Groups.Clear();
        // Grupy.
        var groups = new Dictionary<ShortcutGroup, ListViewGroup>();
        // Dla każdej pasującej pozycji…
        foreach (ShortcutHelpItem item in _items.Where(item => filter.Length == 0
            || item.Keys.Contains(filter, StringComparison.CurrentCultureIgnoreCase)
            || item.Description.Contains(filter, StringComparison.CurrentCultureIgnoreCase)))
        {
            // …brak grupy…
            if (!groups.TryGetValue(item.Group, out ListViewGroup? group))
            {
                // …nowa…
                group = new ListViewGroup(GroupName(item.Group), HorizontalAlignment.Left) { Name = item.Group.ToString() };
                // …zapamiętujemy…
                groups[item.Group] = group;
                // …dodajemy…
                shortcutList.Groups.Add(group);
            }

            // …pozycja.
            shortcutList.Items.Add(new ListViewItem([item.Keys, item.Description], group));
        }

        // Wznawiamy.
        shortcutList.EndUpdate();
    }
}
