using BlokLab.WinForms.Start;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Start;

public sealed class StartFormTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "bloklab-start-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private string MakeFile(string name)
    {
        Directory.CreateDirectory(_directory);
        string path = Path.Combine(_directory, name);
        File.WriteAllText(path, "x");
        return path;
    }

    private static SectionRegistry Registry() => SectionRegistry.Default(() => new Form());

    [Fact]
    public void Cards_ComeFromTheRegistry_InOrder_WithNumbers_AndOnlyBlocksIsAvailable()
    {
        using StartForm form = new(Theme.Light);

        Assert.Equal([1, 2, 3, 4, 5], form.Cards.Select(card => card.Number));
        Assert.Equal(Ui.SectionBlocks, form.TileOf(StartSection.Blocks).Section!.Title);
        Assert.True(form.TileOf(StartSection.Blocks).IsAvailable);
        foreach (StartSection section in new[] { StartSection.Electrical, StartSection.Mechanical, StartSection.Time, StartSection.Frequency })
        {
            Assert.False(form.TileOf(section).IsAvailable);
            Assert.True(form.TileOf(section).BadgeVisible);
        }
    }

    [Fact]
    public void Greeting_UsesTheLogin_AndWithoutOneTheHeading()
    {
        using StartForm named = new(Theme.Dark, Registry(), "Ola_12", []);
        using StartForm anonymous = new(Theme.Dark);

        Assert.Equal("Cześć, Ola_12", named.Greeting);
        Assert.Equal(Ui.SectionsHeading, anonymous.Greeting);
        Assert.Equal(Ui.AppName, named.Text);
        Assert.Contains(Ui.SectionsLead, named.Controls.Find("leadLabel", searchAllChildren: true).Select(control => control.Text));
    }

    [Fact]
    public void ClickingBlocks_ChoosesBlocks_AndClosesTheWindow()
    {
        using StartForm form = new(Theme.Light);
        form.Show();

        Assert.True(form.TileOf(StartSection.Blocks).TryChoose());

        Assert.Equal(StartSection.Blocks, form.Chosen);
        Assert.Equal(DialogResult.OK, form.DialogResult);
        Assert.Null(form.OpenPath);
    }

    [Fact]
    public void ChoosingAnUnavailableSection_DoesNothing()
    {
        using StartForm form = new(Theme.Light);

        form.Choose(StartSection.Electrical);
        Assert.False(form.TileOf(StartSection.Electrical).TryChoose());

        Assert.Null(form.Chosen);
    }

    [Fact]
    public void TheFirstAvailableCard_HasTheFocus()
    {
        using StartForm form = new(Theme.Light);

        Assert.Same(form.TileOf(StartSection.Blocks), form.ActiveControl);
    }

    [Fact]
    public void RecentFiles_ShowTheThreeNewestExistingOnes()
    {
        string[] files = [MakeFile("a.blok"), Path.Combine(_directory, "gone.blok"), MakeFile("b.blok"), MakeFile("c.blok"), MakeFile("d.blok")];

        using StartForm form = new(Theme.Light, Registry(), "Ola", files);
        form.Show();

        Assert.Equal([files[0], files[2], files[3]], form.RecentFiles);
        Assert.Equal(["a.blok", "b.blok", "c.blok"], form.RecentLinks.Select(link => link.Text));
        Assert.True(form.ContinueButton.Visible);
    }

    [Fact]
    public void WithoutRecentFiles_TheStripAndTheContinueButtonAreHidden()
    {
        using StartForm form = new(Theme.Light, Registry(), "Ola", [Path.Combine(_directory, "none.blok")]);
        form.Show();

        Assert.Empty(form.RecentFiles);
        Assert.False(form.ContinueButton.Visible);
        Assert.Empty(form.RecentLinks);
    }

    [Fact]
    public void Continue_ChoosesBlocks_WithTheNewestFile()
    {
        string newest = MakeFile("new.blok");
        string older = MakeFile("old.blok");
        using StartForm form = new(Theme.Light, Registry(), "Ola", [newest, older]);
        form.Show();

        form.ContinueButton.PerformClick();

        Assert.Equal(StartSection.Blocks, form.Chosen);
        Assert.Equal(newest, form.OpenPath);
    }

    [Fact]
    public void ClickingARecentLink_OpensThatFile()
    {
        string a = MakeFile("a.blok");
        string b = MakeFile("b.blok");
        using StartForm form = new(Theme.Light, Registry(), "Ola", [a, b]);
        form.Show();

        form.Continue(b);

        Assert.Equal(b, form.OpenPath);
        Assert.Equal(DialogResult.OK, form.DialogResult);
    }

    [Fact]
    public void Form_IsBuiltByTheDesigner_ParameterlessConstructorExists()
    {
        // The Visual Studio designer needs the parameterless constructor and InitializeComponent in StartForm.Designer.cs.
        using StartForm form = new();

        Assert.Equal(5, form.Cards.Count());
        string designer = File.ReadAllText(RepositoryFiles.PathOf("src/BlokLab.WinForms/Start/StartForm.Designer.cs"));
        Assert.Contains("private void InitializeComponent()", designer, StringComparison.Ordinal);
        Assert.Contains("#region Windows Form Designer generated code", designer, StringComparison.Ordinal);
    }

    [Fact]
    public void TheWindow_ScalesDown_ToTheMinimumSize_WithTheCardsWrapped()
    {
        using StartForm form = new(Theme.Light);
        form.Show();

        form.ClientSize = form.MinimumSize;

        Assert.True(form.Width >= form.MinimumSize.Width);
        Assert.True(form.Cards.All(card => card.Width <= form.ClientSize.Width));
    }

    private static SectionRegistry AllAvailable() => new(
        Enum.GetValues<StartSection>().Select(kind => (ISection)new Section(kind.ToString().ToLowerInvariant(), kind.ToString(), "opis", kind, () => new Form())));

    [Fact]
    public void Digits_ChooseTheCardWithThatNumber()
    {
        using StartForm form = new(Theme.Light, AllAvailable(), "Ola", []);
        form.Show();

        Assert.True(form.HandleKey(Keys.D3));

        Assert.Equal(StartSection.Mechanical, form.Chosen);
        Assert.Equal(DialogResult.OK, form.DialogResult);
    }

    [Fact]
    public void ADigitOfAnUnavailableSection_ChoosesNothing_AndOneWithNoCardIsNotUsed()
    {
        using StartForm form = new(Theme.Light);
        form.Show();

        Assert.True(form.HandleKey(Keys.D2));
        Assert.Null(form.Chosen);
        Assert.False(form.HandleKey(Keys.D9));
        Assert.False(form.HandleKey(Keys.A));
    }

    [Fact]
    public void Arrows_MoveTheFocusBetweenTheCards()
    {
        using StartForm form = new(Theme.Light, AllAvailable(), "Ola", []);
        form.Show();
        form.TileOf(StartSection.Blocks).Focus();

        form.HandleKey(Keys.Right);
        Assert.True(form.TileOf(StartSection.Electrical).Focused);
        form.HandleKey(Keys.Right);
        form.HandleKey(Keys.Left);
        Assert.True(form.TileOf(StartSection.Electrical).Focused);
        form.HandleKey(Keys.Left);
        form.HandleKey(Keys.Left);
        Assert.True(form.TileOf(StartSection.Blocks).Focused);
    }

    [Fact]
    public void DownAndUp_GoToTheCardInTheNextRow_WhenTheCardsAreInTwoRows()
    {
        using StartForm form = new(Theme.Light, AllAvailable(), "Ola", []);
        form.Show();
        form.ClientSize = new Size(900, 700);
        form.TileOf(StartSection.Blocks).Focus();

        form.HandleKey(Keys.Down);

        Assert.True(form.TileOf(StartSection.Time).Focused || form.TileOf(StartSection.Mechanical).Focused || form.TileOf(StartSection.Electrical).Focused);
        Assert.False(form.TileOf(StartSection.Blocks).Focused);
        form.HandleKey(Keys.Up);
        Assert.True(form.TileOf(StartSection.Blocks).Focused);
    }

    [Fact]
    public void Escape_ClosesTheWindow_WithoutAChoice()
    {
        using StartForm form = new(Theme.Light);
        form.Show();

        Assert.True(form.HandleKey(Keys.Escape));

        Assert.Null(form.Chosen);
        Assert.Equal(DialogResult.Cancel, form.DialogResult);
    }

    [Fact]
    public void EveryCard_HasANameAndADescriptionWithItsShortcut_ForScreenReaders()
    {
        using StartForm form = new(Theme.Light);

        foreach (BlokLab.WinForms.Controls.SectionCard card in form.Cards)
        {
            Assert.Equal(card.Section!.Title, card.AccessibleName);
            Assert.Contains(card.Number.ToString(System.Globalization.CultureInfo.InvariantCulture), card.AccessibleDescription);
            Assert.Contains(card.Section.Description, card.AccessibleDescription);
        }

        Assert.Contains(Ui.SectionSoon, form.TileOf(StartSection.Time).AccessibleDescription);
    }

    [Fact]
    public void HighContrast_DrawsWithSystemColours_AndAFrame()
    {
        using StartForm form = new(Theme.Light);
        BlokLab.WinForms.Controls.SectionCard card = form.TileOf(StartSection.Blocks);
        card.Size = new Size(260, 230);
        using var normal = new Bitmap(260, 230);
        card.DrawToBitmap(normal, new Rectangle(0, 0, 260, 230));

        card.HighContrast = true;
        using var contrast = new Bitmap(260, 230);
        card.DrawToBitmap(contrast, new Rectangle(0, 0, 260, 230));

        bool differs = Enumerable.Range(0, 230).Any(y => Enumerable.Range(0, 260).Any(x => normal.GetPixel(x, y) != contrast.GetPixel(x, y)));
        Assert.True(differs);
        Assert.Contains(SystemColors.WindowText.ToArgb(), Enumerable.Range(0, 260).Select(x => contrast.GetPixel(x, 115).ToArgb()));
    }

    [Fact]
    public void TheRememberBox_IsOffByDefault_AndCanBePreset()
    {
        using StartForm plain = new(Theme.Light);
        using StartForm preset = new(Theme.Light) { RememberChoice = true };

        Assert.False(plain.RememberChoice);
        Assert.True(preset.RememberChoice);
    }

    [Fact]
    public void TheShortcutRow_HasTasksPracticeCircuitsAndPhoto()
    {
        using StartForm form = new(Theme.Light);

        Assert.Equal([Ui.StartShortcutTasks, Ui.StartShortcutPractice, Ui.StartShortcutCircuits, Ui.StartShortcutPhoto], form.ShortcutButtons.Select(button => button.Text));
        Assert.All(form.ShortcutButtons, button => Assert.Equal(button.Text, button.AccessibleName));
    }

    [Theory]
    [InlineData("tasks", typeof(BlokLab.WinForms.Pages.TasksForm))]
    [InlineData("practice", typeof(BlokLab.WinForms.Pages.PracticeForm))]
    [InlineData("circuits", typeof(BlokLab.WinForms.Pages.CircuitsForm))]
    [InlineData("photo", typeof(BlokLab.WinForms.Photo.PhotoForm))]
    public void EveryShortcut_OpensItsOwnWindow_WithoutLeavingTheStartScreen(string id, Type expected)
    {
        using StartForm form = new(Theme.Light);
        form.Show();
        List<Type> shown = [];
        form.ShowShortcutWindow = window => shown.Add(window.GetType());

        Assert.True(form.OpenShortcut(id));

        Assert.Equal([expected], shown);
        Assert.Null(form.Chosen);
        Assert.True(form.Visible);
    }

    [Fact]
    public void ClickingAShortcutButton_OpensTheWindow_AndAnUnknownIdDoesNothing()
    {
        using StartForm form = new(Theme.Light);
        form.Show();
        int shown = 0;
        form.ShowShortcutWindow = _ => shown++;

        typeof(Control).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(form.ShortcutButtons.First(), [EventArgs.Empty]);

        Assert.Equal(1, shown);
        Assert.False(form.OpenShortcut("nothing"));
        Assert.Equal(1, shown);
    }
}
