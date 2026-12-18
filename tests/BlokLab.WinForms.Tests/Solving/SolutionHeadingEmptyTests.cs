namespace BlokLab.WinForms.Tests.Solving;

/// <summary>With an empty diagram the right panel shows the whole heading „Rozwiązanie” and the empty state under it.</summary>
public class SolutionHeadingEmptyTests
{
    public static TheoryData<int, int> Sizes => new() { { 900, 600 }, { 1280, 800 } };

    private static MainForm Shown(Size size)
    {
        var form = new MainForm(() => false);
        form.FormBorderStyle = FormBorderStyle.None;
        form.StartPosition = FormStartPosition.Manual;
        form.ClientSize = size;
        form.ShowInTaskbar = false;
        form.Location = new Point(-32000, -32000);
        form.Show();
        Application.DoEvents();
        form.PerformLayout();
        return form;
    }

    private static Rectangle OnScreen(Control control) => control.RectangleToScreen(control.ClientRectangle);

    // The part of the control that is really seen: clipped by every parent up to the panel.
    private static Rectangle Seen(Control control, Control top)
    {
        Rectangle seen = OnScreen(control);
        for (Control? parent = control.Parent; parent is not null; parent = parent.Parent)
        {
            seen.Intersect(OnScreen(parent));
            if (parent == top)
            {
                break;
            }
        }

        return seen;
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void TheHeading_AndTheEmptyState_AreSeenWhole(int width, int height)
    {
        using MainForm form = Shown(new Size(width, height));
        Assert.True(form.Editor.Diagram.Elements.IsEmpty);

        Control[] lines = [.. form.SolutionPanel.Content.Controls.Cast<Control>()];
        Control heading = Assert.Single(lines, line => line.Text == Ui.EditorSolutionLabel);
        Control empty = Assert.Single(lines, line => line.Text == Ui.EditorSolutionEmpty);
        foreach (Control line in new[] { heading, empty })
        {
            Assert.True(line.Visible, line.Text);
            Assert.Equal(OnScreen(line), Seen(line, form.SolutionPanel));
            Size needed = line.GetPreferredSize(new Size(line.Width, 0));
            Assert.True(needed.Height <= line.Height, $"{line.Text}: {needed.Height} > {line.Height}");
        }

        Assert.True(heading.Bottom <= empty.Top);
        Assert.True(form.SolutionPanel.Content.Height >= empty.Bottom);
    }
}
