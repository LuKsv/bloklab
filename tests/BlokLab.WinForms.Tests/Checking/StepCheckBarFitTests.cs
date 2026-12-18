using BlokLab.WinForms.Tests.Snapshots;

namespace BlokLab.WinForms.Tests.Checking;

/// <summary>The strip of versions over the canvas shows all its buttons whole, from the left edge of the canvas, without covering the diagram.</summary>
public class StepCheckBarFitTests
{
    public static TheoryData<int, int> Sizes => new() { { 900, 600 }, { 1280, 800 } };

    // PerformClick does nothing on a control whose window was never shown.
    private static void Click(Button button) =>
        typeof(Control).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(button, [EventArgs.Empty]);

    private static MainForm Shown(Size size)
    {
        var form = new MainForm(() => false);
        form.OpenExample("01-pojedyncza-petla.blok");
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

    private static IEnumerable<Button> Buttons(MainForm form) =>
        [.. form.CheckBar.TabButtons, form.CheckBar.MyStepButton, form.CheckBar.HintButton, form.CheckBar.CheckButton];

    private static Rectangle OnScreen(Control control) => control.RectangleToScreen(control.ClientRectangle);

    private static IEnumerable<Control> Descendants(Control root) => root.Controls.Cast<Control>().SelectMany(child => Descendants(child).Prepend(child));

    private static void AssertWholeAndUncovered(MainForm form)
    {
        Rectangle canvas = OnScreen(form.CanvasArea);
        Rectangle bar = OnScreen(form.CheckBar);
        Assert.True(form.CheckBar.Visible);
        Assert.Equal(canvas.Left, bar.Left);
        Assert.True(bar.Bottom <= OnScreen(form.Canvas).Top, "the strip lies over the diagram");
        foreach (Button button in Buttons(form))
        {
            Rectangle place = OnScreen(button);
            Assert.True(button.Visible, button.Text);
            Assert.True(canvas.Contains(place), $"{button.Text}: {place} poza {canvas}");
            Assert.True(bar.Contains(place), $"{button.Text}: {place} poza paskiem {bar}");

            // Nothing else of the strip (but the parents of the button) is shown over it.
            Control[] parents = [.. Descendants(form.CheckBar).Where(c => c.Contains(button))];
            Control[] over = [.. Descendants(form.CheckBar).Where(c => c != button && c.Visible && !parents.Contains(c) && !button.Contains(c) && OnScreen(c).IntersectsWith(place))];
            Assert.True(over.Length == 0, $"{button.Text} zasłania {string.Join(", ", over.Select(c => c.GetType().Name))}");
        }
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void AllButtons_AreWholeInsideTheCanvas_AndNothingCoversThem(int width, int height)
    {
        using MainForm form = Shown(new Size(width, height));

        AssertWholeAndUncovered(form);
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void TheHint_IsShownUnderTheButtons(int width, int height)
    {
        using MainForm form = Shown(new Size(width, height));

        Click(form.CheckBar.HintButton);
        form.PerformLayout();

        Assert.True(form.CheckBar.Feedback.Visible);
        Assert.True(form.CheckBar.Feedback.Top >= Buttons(form).Max(button => form.CheckBar.RectangleToClient(OnScreen(button)).Bottom));
        AssertWholeAndUncovered(form);
    }

    [Fact]
    public void WithoutAHint_TheEmptyColumnIsHidden()
    {
        using MainForm form = Shown(new Size(900, 600));

        Assert.Empty(form.CheckBar.Feedback.Controls);
        Assert.False(form.CheckBar.Feedback.Visible);
    }

    [Fact]
    public void TheStrip_LooksAsApproved()
    {
        using MainForm form = Shown(new Size(900, 600));
        Rectangle bar = form.RectangleToClient(OnScreen(form.CheckBar));
        using var window = new Bitmap(form.ClientSize.Width, form.ClientSize.Height);
        form.DrawToBitmap(window, new Rectangle(Point.Empty, form.ClientSize));

        using Bitmap strip = window.Clone(bar, window.PixelFormat);
        SnapshotAssert.Matches("check-bar-900", strip);
    }
}
