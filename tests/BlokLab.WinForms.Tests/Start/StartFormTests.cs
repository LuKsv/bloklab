using BlokLab.WinForms.Start;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Start;

public class StartFormTests
{
    [Fact]
    public void Tiles_ShowTheSectionNames_AndOnlyBlocksIsAvailable()
    {
        using StartForm form = new(Theme.Light);

        Assert.Equal(Ui.SectionBlocks, form.TileOf(StartSection.Blocks).Text);
        Assert.True(form.TileOf(StartSection.Blocks).Enabled);
        foreach ((StartSection section, string title) in new[]
        {
            (StartSection.Electrical, Ui.SectionElectrical),
            (StartSection.Mechanical, Ui.SectionMechanical),
            (StartSection.Time, Ui.SectionTime),
            (StartSection.Frequency, Ui.SectionFrequency),
        })
        {
            Assert.Equal($"{title} ({Ui.SectionSoon})", form.TileOf(section).Text);
            Assert.False(form.TileOf(section).Enabled);
        }
    }

    [Fact]
    public void Heading_AndLead_AreTheTextsOfTheWebsite()
    {
        using StartForm form = new(Theme.Dark);

        string[] texts = [.. form.Controls.OfType<Label>().Select(label => label.Text)];
        Assert.Contains(Ui.SectionsHeading, texts);
        Assert.Contains(Ui.SectionsLead, texts);
        Assert.Equal(Ui.AppName, form.Text);
    }

    [Fact]
    public void ClickingBlocks_ChoosesBlocks_AndClosesTheWindow()
    {
        using StartForm form = new(Theme.Light);
        form.Show();

        form.TileOf(StartSection.Blocks).PerformClick();

        Assert.Equal(StartSection.Blocks, form.Chosen);
        Assert.Equal(DialogResult.OK, form.DialogResult);
    }

    [Fact]
    public void ChoosingAnUnavailableSection_DoesNothing()
    {
        using StartForm form = new(Theme.Light);

        form.Choose(StartSection.Electrical);

        Assert.Null(form.Chosen);
    }

    [Fact]
    public void Enter_IsTheBlocksTile()
    {
        using StartForm form = new(Theme.Light);

        Assert.Same(form.TileOf(StartSection.Blocks), form.AcceptButton);
    }

    [Fact]
    public void Form_IsBuiltByTheDesigner_ParameterlessConstructorExists()
    {
        // The Visual Studio designer needs the parameterless constructor and InitializeComponent in StartForm.Designer.cs.
        using StartForm form = new();

        Assert.Equal(5, form.Controls.OfType<TableLayoutPanel>().Single().Controls.OfType<Button>().Count());
        string designer = File.ReadAllText(RepositoryFiles.PathOf("src/BlokLab.WinForms/Start/StartForm.Designer.cs"));
        Assert.Contains("private void InitializeComponent()", designer, StringComparison.Ordinal);
        Assert.Contains("#region Windows Form Designer generated code", designer, StringComparison.Ordinal);
    }
}
