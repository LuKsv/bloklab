using System.ComponentModel;
using System.Text.RegularExpressions;
using BlokLab.WinForms.Help;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Help;

/// <summary>The „O projekcie” window: who wrote the program and for which course (the course asks for it), and where the code is.</summary>
public class AboutFormTests
{
    [Fact]
    public void TheWindow_NamesTheAuthor_TheSchool_TheCourse_AndTheTeacher()
    {
        using var window = new AboutForm(Theme.Light);

        Assert.Equal(
            [
                (Ui.AboutAuthorLabel, Ui.AboutAuthor),
                (Ui.AboutSchoolLabel, Ui.AboutSchool),
                (Ui.AboutFacultyLabel, Ui.AboutFaculty),
                (Ui.AboutFieldLabel, Ui.AboutField),
                (Ui.AboutCourseLabel, Ui.AboutCourse),
                (Ui.AboutTeacherLabel, Ui.AboutTeacher),
                (Ui.AboutYearLabel, Ui.AboutYear),
                (Ui.AboutRepositoryLabel, Ui.AboutRepository),
            ],
            window.Details);
        Assert.Equal(Ui.AboutWindowTitle, window.Text);
    }

    [Fact]
    public void TheVersion_IsTheVersionOfTheProgram()
    {
        using var window = new AboutForm(Theme.Light);
        Version built = typeof(AboutForm).Assembly.GetName().Version!;

        Assert.Matches(new Regex(@"^\d+\.\d+\.\d+$"), AboutForm.VersionText);
        Assert.Equal($"{built.Major}.{built.Minor}.{built.Build}", AboutForm.VersionText);
        Assert.Contains(AllControls(window), control => control.Text == string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.AboutVersionFormat, AboutForm.VersionText));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EveryText_FitsItsLabel_InBothThemes(bool dark)
    {
        using var window = new AboutForm(dark ? Theme.Dark : Theme.Light);
        window.PerformLayout();

        foreach (Label label in AllControls(window).OfType<Label>().Where(label => label.Text.Length > 0))
        {
            Size needed = TextRenderer.MeasureText(label.Text, label.Font, new Size(label.ClientSize.Width, int.MaxValue), TextFormatFlags.WordBreak);
            Assert.True(needed.Width <= label.ClientSize.Width && needed.Height <= label.ClientSize.Height, $"„{label.Text}” needs {needed}, has {label.ClientSize}.");
        }
    }

    [Fact]
    public void TheLink_OpensTheRepository()
    {
        using var window = new AboutForm(Theme.Light);
        List<string> opened = [];
        window.OpenLink = opened.Add;

        Assert.True(window.OpenRepository());

        Assert.Equal([Ui.AboutRepositoryUrl], opened);
        Assert.EndsWith(Ui.AboutRepository, Ui.AboutRepositoryUrl, StringComparison.Ordinal);
    }

    [Fact]
    public void WhenNoBrowserStarts_TheWindowReportsIt_InsteadOfFailing()
    {
        using var window = new AboutForm(Theme.Light);
        window.OpenLink = _ => throw new Win32Exception(2);

        Assert.False(window.OpenRepository());
    }

    [Fact]
    public void Escape_AndEnter_CloseTheWindow()
    {
        using var window = new AboutForm(Theme.Light);

        Assert.Same(window.CloseButton, window.CancelButton);
        Assert.Same(window.CloseButton, window.AcceptButton);
    }

    [Fact]
    public void TheMainWindow_AndTheLaplaceWindow_HaveTheItemInTheHelpMenu()
    {
        using var main = new MainForm(() => false);
        using var laplace = new LaplaceForm(Theme.Light);

        Assert.Contains(Ui.MenuAbout, HelpItems(main.MainMenuStrip!));
        Assert.Contains(Ui.MenuAbout, HelpItems(laplace.MainMenuStrip!));
    }

    private static IEnumerable<string> HelpItems(MenuStrip menu) =>
        menu.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == Ui.MenuHelpWindows)
            .DropDownItems.OfType<ToolStripMenuItem>().Select(item => item.Text ?? "");

    private static IEnumerable<Control> AllControls(Control parent) =>
        parent.Controls.Cast<Control>().SelectMany(child => (Control[])[child, .. AllControls(child)]);
}
