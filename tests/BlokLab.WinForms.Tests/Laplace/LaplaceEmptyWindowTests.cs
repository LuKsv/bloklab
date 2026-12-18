using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Tests.Snapshots;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>An empty window: no heading of the preview over nothing, and every text of the left part on one left edge.</summary>
public class LaplaceEmptyWindowTests
{
    [Fact]
    public void ThePreviewHeading_IsHidden_WhileThereIsNothingToPreview()
    {
        using LaplaceForm form = new(Theme.Light);
        form.Show();

        Assert.False(form.PreviewHeadingShown);

        form.EquationText = "x' + x = 1";
        Assert.True(form.PreviewHeadingShown);

        form.EquationText = "";
        Assert.False(form.PreviewHeadingShown);
    }

    [Fact]
    public void TheTextsOfTheLeftPart_StartAtOneLeftEdge()
    {
        using LaplaceForm form = new(Theme.Light);
        form.Show();
        form.EquationText = "";

        int[] edges = [.. form.LeftTexts.Select(control => form.TaskArea.RectangleToClient(control.RectangleToScreen(control.ClientRectangle)).Left)];

        Assert.NotEmpty(edges);
        Assert.All(edges, edge => Assert.Equal(edges[0], edge));
    }

    [Fact]
    public void TheEmptyWindow_LooksAsApproved()
    {
        using LaplaceForm form = new(Theme.Light);
        using Bitmap picture = SnapshotAssert.Render(form, new Size(1000, 640));
        SnapshotAssert.Matches("laplace-empty-light", picture);
    }
}
