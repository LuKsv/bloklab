using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>In a small window the left part scrolls and „Rozwiąż” stays whole at its bottom.</summary>
public class LaplaceLeftPanelTests
{
    [Fact]
    public void InTheSmallestWindow_TheSolveButtonIsWhole_AndTheLastFieldCanBeReached()
    {
        using LaplaceForm form = new(Theme.Light) { StartPosition = FormStartPosition.Manual, Location = new Point(0, 0) };
        form.Size = form.MinimumSize;
        form.Show();
        form.EquationText = "x'''' + 2x''' + 3x'' + 4x' + 5x = 0";
        Application.DoEvents();

        Rectangle window = form.RectangleToScreen(form.ClientRectangle);
        Rectangle button = form.SolveButton.RectangleToScreen(form.SolveButton.ClientRectangle);
        Assert.True(button.Height > 20);
        Assert.True(window.Contains(button), $"The button {button} is cut by the window {window}.");
        Assert.True(form.TaskArea.AutoScroll);

        Control last = form.ConditionBoxes[^1];
        form.TaskArea.ScrollControlIntoView(last);
        Rectangle area = form.TaskArea.RectangleToScreen(form.TaskArea.ClientRectangle);
        Rectangle field = last.RectangleToScreen(last.ClientRectangle);
        Assert.True(area.Contains(field), $"The last field {field} is not in the part {area}.");
        Assert.False(area.IntersectsWith(button), "The button is inside the scrolled part.");
    }
}
