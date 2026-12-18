using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Tests.Snapshots;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>The headings of the steps are larger than their text, and the title of the solution is the largest.</summary>
public class LaplaceSolutionHeadingsTests
{
    private const string Task = "y'' + 4y' + 13y = 0, y(0) = 1, y'(0) = 0";

    private static IEnumerable<Control> All(Control root) => root.Controls.Cast<Control>().SelectMany(child => All(child).Prepend(child));

    [Fact]
    public void AStepHeading_IsLargerThanTheStepText_AndTheTitleIsTheLargest()
    {
        using LaplaceForm form = new(Theme.Light);
        Assert.True(form.ShowExample(Task), form.Problem);
        WrapLabel[] labels = [.. All(form).OfType<WrapLabel>()];

        WrapLabel heading = labels.First(label => label.Text.StartsWith("1. ", StringComparison.Ordinal));
        WrapLabel title = labels.Single(label => label.Text == form.LastSolution!.Solution.Title);

        Assert.True(heading.Font.SizeInPoints > RichTextView.ProsePoints, $"The heading has {heading.Font.SizeInPoints} pt, the text {RichTextView.ProsePoints} pt.");
        Assert.True(heading.Font.Bold);
        Assert.True(title.Font.SizeInPoints > heading.Font.SizeInPoints);
        Assert.Equal(ThemeLook.TypeScale[3], heading.Font.SizeInPoints);
    }

    [Fact]
    public void TheSolution_LooksAsApproved()
    {
        using LaplaceForm form = new(Theme.Light);
        using (SnapshotAssert.Render(form, new Size(1100, 700)))
        {
        }

        // The conditions are typed into their fields (a moved condition would be lit for a moment).
        form.EquationText = "y'' + 4y' + 13y = 0";
        form.ConditionBoxes[0].Text = "1";
        form.ConditionBoxes[1].Text = "0";
        Assert.True(form.Solve(), form.Problem);
        Application.DoEvents();
        form.PerformLayout();
        using var picture = new Bitmap(1100, 700);
        form.DrawToBitmap(picture, new Rectangle(0, 0, 1100, 700));
        SnapshotAssert.Matches("laplace-solution-light", picture);
    }
}
