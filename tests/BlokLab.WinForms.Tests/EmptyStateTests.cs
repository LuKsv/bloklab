using BlokLab.Editing;
using BlokLab.WinForms.Controls;

namespace BlokLab.WinForms.Tests;

/// <summary>The invitation over an empty drawing (UX-029).</summary>
public class EmptyStateTests
{
    private static void Click(Button button) =>
        typeof(Control).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(button, [EventArgs.Empty]);

    [Fact]
    public void TheInvitation_IsShownOnlyWhileTheDiagramIsEmpty()
    {
        using var form = new MainForm(() => false);
        form.Show();
        Assert.True(form.EmptyState.Visible);

        form.OpenExample(Examples.ExampleFiles.FileNames[0]);
        Assert.False(form.EmptyState.Visible);

        form.Editor.Load(BlokLab.Engine.Diagrams.Diagram.Empty, "pusty");
        Assert.True(form.EmptyState.Visible);
    }

    [Fact]
    public void TheThreeButtons_HaveNamesAndTips()
    {
        using var form = new MainForm(() => false);
        EmptyStatePanel panel = form.EmptyState;
        Assert.Equal([Ui.EmptyDraw, Ui.EmptyPhoto, Ui.EmptyExample], new[] { panel.DrawButton, panel.PhotoButton, panel.ExampleButton }.Select(button => button.Text));
        Assert.All(new[] { panel.DrawButton, panel.PhotoButton, panel.ExampleButton }, button =>
        {
            Assert.Equal(button.Text, button.AccessibleName);
            Assert.False(string.IsNullOrWhiteSpace(button.AccessibleDescription));
        });
        Assert.Contains("G", panel.Hint, StringComparison.Ordinal);
    }

    [Fact]
    public void Draw_ChoosesTheBlockTool()
    {
        using var form = new MainForm(() => false);
        form.Show();
        form.EmptyState.DrawButton.PerformClick();
        Assert.Equal(EditorTool.AddBlock, form.Editor.Tool);
    }

    [Fact]
    public void TheButtons_RaiseTheirOwnEvents()
    {
        using var panel = new EmptyStatePanel();
        var raised = new List<string>();
        panel.DrawRequested += (_, _) => raised.Add("draw");
        panel.PhotoRequested += (_, _) => raised.Add("photo");
        panel.ExampleRequested += (_, _) => raised.Add("example");
        Click(panel.DrawButton);
        Click(panel.PhotoButton);
        Click(panel.ExampleButton);
        Assert.Equal(["draw", "photo", "example"], raised);
    }

    [Fact]
    public void ThePanel_StaysInTheMiddleOfTheDrawingArea()
    {
        using var panel = new EmptyStatePanel();
        panel.CenterIn(new Size(900, 600));
        Assert.Equal((900 - panel.Width) / 2, panel.Left);
        Assert.Equal((600 - panel.Height) / 2, panel.Top);

        panel.CenterIn(new Size(100, 100));
        Assert.Equal(new Point(0, 0), panel.Location);
    }
}
