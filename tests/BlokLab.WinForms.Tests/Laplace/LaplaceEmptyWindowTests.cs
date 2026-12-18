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
    public void ThePreviewHeading_StaysAboveThePreview_WhenShownAgain()
    {
        using LaplaceForm form = new(Theme.Light);
        form.Show();

        form.EquationText = "x' + x = 1";
        form.EquationText = "";
        form.EquationText = "y'' + 4y' + 13y = 0";
        Application.DoEvents();

        string[] names = [.. form.TaskPartsFromTop.Select(control => control.Name)];
        Assert.True(Array.IndexOf(names, "previewLabel") < Array.IndexOf(names, "previewView"), string.Join(", ", names));
        Assert.True(Array.IndexOf(names, "previewView") < Array.IndexOf(names, "variablesLabel"), string.Join(", ", names));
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
