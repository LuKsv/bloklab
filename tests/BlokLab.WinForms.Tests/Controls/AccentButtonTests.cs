using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Controls;

public class AccentButtonTests
{
    public static TheoryData<int> Dpis => new() { 96, 120, 144, 192 };

    private sealed class Probe : AccentButton
    {
        public void MouseIn() => OnMouseEnter(EventArgs.Empty);

        public void MouseOut() => OnMouseLeave(EventArgs.Empty);

        public void Down() => OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, 5, 5, 0));

        public void Up() => OnMouseUp(new MouseEventArgs(MouseButtons.Left, 1, 5, 5, 0));
    }

    [Fact]
    public void State_FollowsTheMouseAndTheEnabledFlag()
    {
        using var button = new Probe();

        Assert.Equal(AccentState.Normal, button.State);
        button.MouseIn();
        Assert.Equal(AccentState.Hover, button.State);
        button.Down();
        Assert.Equal(AccentState.Pressed, button.State);
        button.Up();
        Assert.Equal(AccentState.Hover, button.State);
        button.MouseOut();
        Assert.Equal(AccentState.Normal, button.State);
        button.Enabled = false;
        Assert.Equal(AccentState.Disabled, button.State);
    }

    [Fact]
    public void Colours_DifferInEveryState_AndKeepTheTextReadable()
    {
        foreach (ThemePalette palette in new[] { Theme.Light, Theme.Dark })
        {
            Color[] fills = [.. Enum.GetValues<AccentState>().Select(state => AccentButton.FillOf(palette, state))];

            Assert.Equal(fills.Length, fills.Select(c => c.ToArgb()).Distinct().Count());
            Assert.Equal(palette.Accent.ToArgb(), AccentButton.FillOf(palette, AccentState.Normal).ToArgb());
            foreach (AccentState state in Enum.GetValues<AccentState>())
            {
                double ratio = Tests.Theming.CssTokens.Contrast(AccentButton.TextOf(palette, state), AccentButton.FillOf(palette, state));
                Assert.True(ratio >= (state == AccentState.Disabled ? 3.0 : 4.5), $"{palette.IsDark} {state}: {ratio:F2}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Dpis))]
    public void Height_ScalesWithTheDpi(int dpi)
    {
        Assert.Equal((int)Math.Round(36 * dpi / 96.0), AccentButton.HeightAt(dpi));
    }

    [Fact]
    public void PreferredSize_FitsTheText()
    {
        using var shortText = new AccentButton { Text = "OK" };
        using var longText = new AccentButton { Text = "Rozwiąż cały schemat" };

        Assert.True(longText.GetPreferredSize(Size.Empty).Width > shortText.GetPreferredSize(Size.Empty).Width);
        Assert.Equal(AccentButton.HeightAt(shortText.DeviceDpi), shortText.GetPreferredSize(Size.Empty).Height);
    }

    [Theory]
    [InlineData(AccentState.Normal)]
    [InlineData(AccentState.Hover)]
    [InlineData(AccentState.Pressed)]
    [InlineData(AccentState.Disabled)]
    public void Paint_FillsTheShapeWithTheColourOfTheState(AccentState state)
    {
        using var button = new Probe { Size = new Size(160, 36), Text = string.Empty };
        button.ApplyTheme(Theme.Light);
        switch (state)
        {
            case AccentState.Hover:
                button.MouseIn();
                break;
            case AccentState.Pressed:
                button.MouseIn();
                button.Down();
                break;
            case AccentState.Disabled:
                button.Enabled = false;
                break;
        }

        using var bitmap = new Bitmap(160, 36);
        button.DrawToBitmap(bitmap, new Rectangle(0, 0, 160, 36));

        Assert.Equal(AccentButton.FillOf(Theme.Light, state).ToArgb(), bitmap.GetPixel(80, 18).ToArgb());
    }

    [Fact]
    public void Designer_DoesNotSerializeTheState()
    {
        System.Reflection.PropertyInfo state = typeof(AccentButton).GetProperty(nameof(AccentButton.State))!;

        Assert.Equal(System.ComponentModel.DesignerSerializationVisibility.Hidden, ((System.ComponentModel.DesignerSerializationVisibilityAttribute)Attribute.GetCustomAttribute(state, typeof(System.ComponentModel.DesignerSerializationVisibilityAttribute))!).Visibility);
    }
}
