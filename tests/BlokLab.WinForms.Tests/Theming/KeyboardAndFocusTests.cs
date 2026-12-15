using BlokLab.WinForms.Accounts;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Help;
using BlokLab.WinForms.Start;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Theming;

/// <summary>Keyboard and focus in the new windows and controls (UX-044): Tab order, names for screen readers, a visible focus.</summary>
public class KeyboardAndFocusTests
{
    public static TheoryData<string> Windows => ["Start", "Login", "Welcome"];

    private static Form Create(string name) => name switch
    {
        "Start" => new StartForm(Theme.Light, SectionRegistry.Default(static () => new Form()), "Ola", []),
        "Login" => new LoginForm(new AccountStore(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json")), Theme.Light),
        _ => new WelcomeForm(Theme.Light),
    };

    private static IEnumerable<Control> Descendants(Control root) =>
        root.Controls.Cast<Control>().SelectMany(child => Descendants(child).Prepend(child));

    private static IEnumerable<Control> Stops(Form form) =>
        Descendants(form).Where(control => control.TabStop && control.Enabled && control is not TabPage && control is not ContainerControl);

    [Theory]
    [MemberData(nameof(Windows))]
    public void EveryControlOnTheTabPath_HasAName(string name)
    {
        using Form form = Create(name);
        form.Show();
        Control[] stops = [.. Stops(form)];
        Assert.NotEmpty(stops);
        Assert.All(stops, control =>
            Assert.False(string.IsNullOrWhiteSpace(control.AccessibleName) && string.IsNullOrWhiteSpace(control.Text), $"{control.GetType().Name} '{control.Name}' has no name for a screen reader"));
    }

    [Theory]
    [MemberData(nameof(Windows))]
    public void TheTabOrder_FollowsTheReadingOrder_AndHasNoDuplicates(string name)
    {
        using Form form = Create(name);
        form.Show();
        // Controls in the same container are compared by their place on the screen.
        foreach (Control container in Descendants(form).Prepend(form).Where(c => c.Controls.Count > 1))
        {
            Control[] stops = [.. container.Controls.Cast<Control>().Where(c => c.TabStop && c.Visible).OrderBy(c => c.TabIndex)];
            Assert.Equal(stops.Length, stops.Select(c => c.TabIndex).Distinct().Count());
            if (container is FlowLayoutPanel or TableLayoutPanel)
            {
                continue; // these lay out by their own order
            }

            for (int i = 1; i < stops.Length; i++)
            {
                bool inOrder = stops[i].Top > stops[i - 1].Top - 4 || stops[i].Left >= stops[i - 1].Left - 4;
                Assert.True(inOrder, $"{name}: '{stops[i].Name}' comes after '{stops[i - 1].Name}' on Tab but is above/left of it");
            }
        }
    }

    [Fact]
    public void ASectionCard_CanTakeTheFocus_OnTheTabPath()
    {
        using var form = new Form { Size = new Size(400, 400), ShowInTaskbar = false, Location = new Point(-32000, -32000) };
        var card = new SectionCard { Section = SectionRegistry.Default(static () => new Form()).All[0], Number = 1, Location = new Point(20, 20) };
        form.Controls.Add(card);
        form.Show();
        card.Focus();
        Application.DoEvents();

        Assert.True(card.Focused);
        Assert.True(card.TabStop);
    }

    [Fact]
    public void TheSelfPaintedButtons_AreOnTheTabPath()
    {
        foreach (Control control in new Control[] { new SectionCard(), new AccentButton(), new ChipButton("x"), new TileButton() })
        {
            using (control)
            {
                Assert.True(control.TabStop, control.GetType().Name);
            }
        }
    }

    [Fact]
    public void TheToastAndTheStepHeader_StayOffTheTabPath_ButAreNamed()
    {
        using var toast = new BlokLab.WinForms.Toasts.ToastView();
        using var header = new BlokLab.WinForms.Solving.StepHeader(2, "Sprzężenie");
        Assert.False(toast.TabStop);
        Assert.False(header.TabStop);
        Assert.False(string.IsNullOrWhiteSpace(toast.AccessibleName));
        Assert.False(string.IsNullOrWhiteSpace(header.AccessibleName));
    }

    [Fact]
    public void TheEmptyStateButtons_AreInTheOrderDrawPhotoExample()
    {
        using var panel = new EmptyStatePanel();
        Button[] order = [.. panel.Controls.OfType<Button>().OrderBy(button => button.TabIndex)];
        Assert.Equal([panel.DrawButton, panel.PhotoButton, panel.ExampleButton], order);
    }
}
