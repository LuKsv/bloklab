using BlokLab.Editing;
using BlokLab.WinForms.Canvas;
using BlokLab.WinForms.Settings;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Settings;

/// <summary>The settings window (WIN-037): the same options as the website, applied at once and remembered.</summary>
public class SettingsWindowTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "bloklab-settings-" + Guid.NewGuid().ToString("N"));

    public SettingsWindowTests() => Directory.CreateDirectory(_directory);

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    // PerformClick does nothing on a control whose window was never shown.
    private static void Click(Control control) =>
        typeof(Control).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(control, [EventArgs.Empty]);

    [Fact]
    public void Settings_AreRememberedBetweenRuns_AndAnOldFileGetsTheDefaults()
    {
        var store = new WindowSettingsStore(Path.Combine(_directory, "okno.json"));
        using (MainForm first = new(() => false))
        {
            first.DecimalSeparator = '.';
            first.Decimals = true;
            first.ShowGrid = false;
            first.ThemeMode = ThemeMode.Dark;
            Assert.True(store.Save(first.CurrentSettings()));
        }

        using (MainForm second = new(() => false))
        {
            second.Restore(Assert.IsType<WindowSettings>(store.Load()));
            Assert.Equal('.', second.DecimalSeparator);
            Assert.True(second.Decimals);
            Assert.False(second.ShowGrid);
            Assert.Equal(ThemeMode.Dark, second.ThemeMode);
        }

        File.WriteAllText(store.Path, """{ "Left": 10, "Top": 10, "Width": 900, "Height": 700, "Maximized": false, "PaletteWidth": 104, "SolutionWidth": 360, "SolutionCollapsed": false, "Theme": "Light" }""");
        WindowSettings old = Assert.IsType<WindowSettings>(store.Load());
        Assert.Equal(',', old.DecimalSeparator);
        Assert.False(old.Decimals);
        Assert.True(old.ShowGrid);
    }

    [Fact]
    public void FileMenu_HasTheSettingsItem_ThatOpensTheWindow()
    {
        using MainForm form = new(() => false);
        ToolStripMenuItem file = form.MainMenuStrip!.Items.OfType<ToolStripMenuItem>().First(item => item.Name == "fileMenu");
        Assert.Contains(file.DropDownItems.OfType<ToolStripMenuItem>(), item => item.Text == Ui.MenuSettings);
    }

    [Fact]
    public void Window_ShowsTheCurrentSettings_AndChangesApplyAtOnce()
    {
        using MainForm form = new(() => false);
        using var window = new SettingsForm(form);

        Assert.Equal(Ui.SettingsHeading, window.Text);
        Assert.Equal(9, window.Choices.Count);
        Assert.Equal(4, window.Choices.Count(radio => radio.Checked));
        Assert.True(window.GridBox.Checked);
        Assert.True(window.AnimationsBox.Checked);

        RadioButton Choice(object tag) => window.Choices.First(radio => Equals(radio.Tag, tag));
        Choice('.').Checked = true;
        Choice(true).Checked = true;
        Choice(SumStyle.FilledField).Checked = true;
        Choice(ThemeMode.Dark).Checked = true;
        window.GridBox.Checked = false;
        window.AnimationsBox.Checked = false;

        Assert.Equal('.', form.DecimalSeparator);
        Assert.True(form.Decimals);
        Assert.Equal(SumStyle.FilledField, form.SumStyle);
        Assert.Equal(ThemeMode.Dark, form.ThemeMode);
        Assert.False(form.ShowGrid);
        Assert.False(form.Canvas.ShowGrid);
        Assert.False(form.Animations);

        Click(window.ResetButton);

        Assert.Equal(',', form.DecimalSeparator);
        Assert.False(form.Decimals);
        Assert.Equal(SumStyle.Signs, form.SumStyle);
        Assert.Equal(ThemeMode.System, form.ThemeMode);
        Assert.True(form.ShowGrid);
        Assert.True(form.Animations);
        Assert.True(window.AnimationsBox.Checked);
        Assert.True(window.GridBox.Checked);
        Assert.True(Choice(',').Checked);
    }

    [Fact]
    public void Grid_IsShownByDefault_AndTheSettingTurnsItOffOnTheCanvas()
    {
        using MainForm form = new(() => false);
        Assert.True(form.Canvas.ShowGrid);

        form.ShowGrid = false;
        Assert.False(form.Canvas.ShowGrid);

        form.ShowGrid = true;
        Assert.True(form.Canvas.ShowGrid);
    }

    [Fact]
    public void Separator_ChangesTheNumbersOfTheSolution()
    {
        using MainForm form = new(() => false);
        form.OpenExample("01-pojedyncza-petla.blok");
        Assert.True(form.Solve());
        form.Decimals = true;
        form.DecimalSeparator = '.';
        form.Solutions.Show(SolutionTab.Numeric);

        NumericSection section = form.SolutionPanel.Content.Controls.OfType<NumericSection>().Single();

        Assert.True(section.Decimals);
        Assert.Equal('.', section.Separator);

        form.DecimalSeparator = ',';
        section = form.SolutionPanel.Content.Controls.OfType<NumericSection>().Single();
        Assert.Equal(',', section.Separator);
    }

    [Fact]
    public void AlwaysSection_IsSavedWithTheSettings_AndOldFilesMeanNone()
    {
        var store = new WindowSettingsStore(Path.Combine(_directory, "okno.json"));
        using (MainForm first = new(() => false))
        {
            Assert.Null(first.AlwaysSection);
            first.AlwaysSection = "blocks";
            Assert.True(store.Save(first.CurrentSettings()));
        }

        Assert.Equal("blocks", store.Load()!.AlwaysSection);
        File.WriteAllText(store.Path, """{"Left":0,"Top":0,"Width":900,"Height":700,"Maximized":false,"PaletteWidth":160,"SolutionWidth":360,"SolutionCollapsed":false,"Theme":0}""");
        Assert.Null(store.Load()!.AlwaysSection);
    }

    [Fact]
    public void TheSettingsBox_TurnsTheStartScreenOffAndOn()
    {
        using MainForm form = new(() => false);
        using SettingsForm window = new(form);
        Assert.False(window.AlwaysSectionBox.Checked);

        window.AlwaysSectionBox.Checked = true;
        Assert.Equal("blocks", form.AlwaysSection);

        window.AlwaysSectionBox.Checked = false;
        Assert.Null(form.AlwaysSection);
    }

    [Fact]
    public void ChangeSection_ClosesTheWindow_AndAsksForTheChoiceAgain()
    {
        using MainForm form = new(() => false);
        form.Show();

        form.ChangeSection();

        Assert.True(form.ChangeSectionRequested);
        Assert.False(form.Visible);
    }

    [Fact]
    public void TheFileMenu_HasChangeSection()
    {
        using MainForm form = new(() => false);

        ToolStripMenuItem file = form.MainMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == Ui.MenuFile);

        Assert.Contains(file.DropDownItems.OfType<ToolStripMenuItem>(), item => item.Text == Ui.MenuChangeSection);
    }
}
