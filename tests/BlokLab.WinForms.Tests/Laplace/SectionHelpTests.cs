using System.Text.RegularExpressions;
using BlokLab.Editing;
using BlokLab.WinForms.Help;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>
/// The help of the section (LDZ-026): every key of the window „Skróty” that a menu should answer has a menu item with it,
/// the welcome of three slides shows only the first time, Pomoc → „Jak zapisywać zadania” shows the table of the notation.
/// </summary>
public sealed partial class SectionHelpTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("bloklab-section-help-").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    // The equation field answers this alternative itself (redo), the menu shows Ctrl+Y.
    private static readonly string[] FieldOnly = ["Ctrl+Shift+Z"];

    [GeneratedRegex(@"^((Ctrl|Shift)\+)*(F\d{1,2}|[A-Z])$")]
    private static partial Regex MenuKey();

    private static IEnumerable<ToolStripMenuItem> Items(ToolStripItemCollection items) =>
        items.OfType<ToolStripMenuItem>().SelectMany(item => Items(item.DropDownItems).Prepend(item));

    private static string Text(Keys keys)
    {
        string text = (keys & Keys.KeyCode).ToString();
        text = (keys & Keys.Shift) != 0 ? "Shift+" + text : text;
        return (keys & Keys.Control) != 0 ? "Ctrl+" + text : text;
    }

    [Fact]
    public void EveryMenuKeyOfTheShortcutWindow_HasAMenuItem()
    {
        using LaplaceForm form = new(Theme.Light);
        ToolStripMenuItem[] items = [.. Items(form.MainMenuStrip!.Items)];
        HashSet<string> answered = [.. items.Where(item => item.ShortcutKeys != Keys.None).Select(item => Text(item.ShortcutKeys))];
        answered.UnionWith(items.Select(item => item.ShortcutKeyDisplayString).OfType<string>().SelectMany(text => text.Split(',', StringSplitOptions.TrimEntries)));

        string[] keys = [.. LaplaceShortcuts.Create().Help
            .SelectMany(line => line.Keys.Split([',', '/'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            .Where(key => MenuKey().IsMatch(key) && !FieldOnly.Contains(key))];

        Assert.Contains("F1", keys);
        Assert.Contains("Ctrl+Shift+O", keys);
        Assert.All(keys, key => Assert.Contains(key, answered));
    }

    [Fact]
    public void F1_OpensTheShortcutWindowOfTheSection()
    {
        using LaplaceForm form = new(Theme.Light);
        ToolStripMenuItem help = Items(form.MainMenuStrip!.Items).Single(item => item.ShortcutKeys == Keys.F1);

        Assert.Equal(Ui.LaplaceMenuShortcuts, help.Text);
        Assert.Contains(LaplaceShortcuts.Create().Help, line => line.Keys == "F1" && line.Group == ShortcutGroup.Help);
    }

    [Fact]
    public void TheWelcome_ShowsOnlyTheFirstTime()
    {
        using LaplaceForm form = new(Theme.Light);
        var store = new WelcomeStore(Path.Combine(_directory, "powitanie-laplace.txt"));
        List<string> seen = [];

        Assert.True(form.OfferWelcome(store, window => seen.Add(window.SlideTitle)));
        Assert.False(form.OfferWelcome(store, window => seen.Add(window.SlideTitle)));
        Assert.False(form.OfferWelcome(new WelcomeStore(store.Path), window => seen.Add(window.SlideTitle)));

        Assert.Equal([Ui.LaplaceWelcome1Title], seen);
    }

    [Fact]
    public void TheWelcomeOfTheSection_HasThreeSlides()
    {
        using var welcome = new WelcomeForm(Theme.Light, WelcomeSlide.Laplace);
        List<string> titles = [welcome.SlideTitle];
        while (!welcome.IsLast)
        {
            welcome.Next();
            titles.Add(welcome.SlideTitle);
        }

        Assert.Equal([Ui.LaplaceWelcome1Title, Ui.LaplaceWelcome2Title, Ui.LaplaceWelcome3Title], titles);
    }

    [Fact]
    public void TheNotationWindow_ShowsTheTableOfTheNotation()
    {
        using LaplaceForm form = new(Theme.Light);
        (int Columns, int Rows) shown = default;

        form.ShowNotation(window => shown = (window.Table.Columns.Count, window.Table.Items.Count));

        Assert.Equal(3, shown.Columns);
        int rows = shown.Rows;
        Assert.Equal(Ui.LaplaceNotationRows.Count, rows);
        Assert.Equal(18, rows);
    }
}
