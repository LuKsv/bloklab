using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Start;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>The window of the section „Transformata Laplace’a” (LDZ-002).</summary>
public class LaplaceFormTests
{
    private static IEnumerable<Control> Descendants(Control root) =>
        root.Controls.Cast<Control>().SelectMany(child => new[] { child }.Concat(Descendants(child)));

    [Fact]
    public void TheLaplaceCard_OpensTheWindow()
    {
        SectionRegistry sections = SectionRegistry.Default(() => new Form(), () => new LaplaceForm(Theme.Light));

        using Form? window = sections.Open("laplace");

        Assert.IsType<LaplaceForm>(window);
        Assert.True(sections.Find(StartSection.Laplace)!.IsAvailable);
    }

    [Fact]
    public void OnTheStartScreen_Digit1_ChoosesTheLaplaceSection()
    {
        SectionRegistry sections = SectionRegistry.Default(() => new Form(), () => new LaplaceForm(Theme.Light));
        using StartForm start = new(Theme.Light, sections);
        start.Show();

        Assert.True(start.HandleKey(Keys.D1));

        Assert.Equal(StartSection.Laplace, start.Chosen);
    }

    [Fact]
    public void TheWindow_IsTheCommonFrame_WithTheMenusOfTheSection()
    {
        using LaplaceForm form = new(Theme.Light);

        Assert.IsAssignableFrom<SectionShell>(form);
        Assert.Equal(
            [Ui.MenuFile, Ui.MenuEdit, Ui.LaplaceMenuTask, Ui.MenuView, Ui.MenuHelpWindows],
            form.MenuBar.Items.Cast<ToolStripItem>().Select(item => item.Text));
        Assert.Same(form.TaskBox.Parent, form.ContentArea);
        Assert.Contains(Descendants(form.ToolPanel), control => control.Text == Ui.LaplaceKindsLabel);
        Assert.Contains(Descendants(form.SidePanelHost), control => control.Text == Ui.LaplaceSolutionEmpty);
        Assert.Equal(Ui.LaplaceSolutionEmpty, form.SolutionPlaceholder);
    }

    [Fact]
    public void EveryControl_HasAnAccessibleName()
    {
        using LaplaceForm form = new(Theme.Light);

        Control[] unnamed = [.. Descendants(form).Where(control => string.IsNullOrWhiteSpace(control.AccessibleName))];

        Assert.True(unnamed.Length == 0, "Without AccessibleName: " + string.Join(", ", unnamed.Select(c => $"{c.GetType().Name} {c.Name}")));
        Assert.All(form.ToolBar.Items.OfType<ToolStripButton>(), button => Assert.False(string.IsNullOrWhiteSpace(button.AccessibleName)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheTheme_ColoursTheWholeWindow(bool dark)
    {
        ThemePalette palette = dark ? Theme.Dark : Theme.Light;
        using LaplaceForm form = new(palette);

        Assert.Equal(palette.Bg, form.BackColor);
        Assert.Equal(palette.Surface, form.TaskBox.BackColor);
        Assert.Equal(palette.Text, form.TaskBox.ForeColor);
    }

    [Fact]
    public void ChangeSection_ClosesTheWindow_AndAsksForTheChoice()
    {
        using LaplaceForm form = new(Theme.Light);
        form.Show();
        Assert.Contains(form.MenuBar.Items.OfType<ToolStripMenuItem>().First().DropDownItems.OfType<ToolStripMenuItem>(), item => item.Text == Ui.MenuChangeSection);

        form.ChangeSection();

        Assert.True(form.ChangeSectionRequested);
    }

    [Fact]
    public void TheWindow_IsBuiltByTheDesigner()
    {
        using LaplaceForm form = new();

        string designer = File.ReadAllText(RepositoryFiles.PathOf("src/BlokLab.WinForms/Laplace/LaplaceForm.Designer.cs"));
        Assert.Contains("private void InitializeComponent()", designer, StringComparison.Ordinal);
        Assert.Contains("#region Windows Form Designer generated code", designer, StringComparison.Ordinal);
        Assert.Equal(Ui.LaplaceWindowTitle, form.Text);
    }
}
