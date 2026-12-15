using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests;

/// <summary>Fixes of the main window after the snapshots (UX-054): the heading of the solution and disabled buttons.</summary>
public class MainWindowFixesTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DisabledButtons_HaveContrastOfAtLeastThreeToOne(bool dark)
    {
        ThemePalette palette = dark ? Theme.Dark : Theme.Light;

        (Color back, _, Color text) = Theme.DisabledButtonColors(palette);

        Assert.True(Theming.CssTokens.Contrast(text, back) >= 3.0);
    }

    [Fact]
    public void TheSolutionHeading_FitsInItsField()
    {
        using var form = new MainForm(() => false);
        form.OpenExample("01-pojedyncza-petla.blok");
        Assert.True(form.Solve());
        form.SolutionPanel.Width = 360;
        form.SolutionPanel.PerformLayout();

        WrapLabel heading = form.SolutionPanel.Content.Controls.OfType<WrapLabel>().First(label => label.Text == Ui.EditorSolutionLabel);
        int needed = TextRenderer.MeasureText(heading.Text, heading.Font, new Size(Math.Max(1, heading.Width), int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl).Height;

        Assert.True(heading.Height >= needed, $"The heading is {heading.Height} px high but needs {needed}.");
        Assert.True(heading.Top >= 0);
    }
}
