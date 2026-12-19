using BlokLab.WinForms.Settings;

namespace BlokLab.WinForms.Tests.Settings;

/// <summary>The settings window in two columns: wide enough, low enough for a 768 px screen, and no text cut.</summary>
public sealed class SettingsColumnsTests
{
    [Fact]
    public void Window_IsWideAndLow_WithTwoColumns()
    {
        using MainForm form = new(() => false);
        using var window = new SettingsForm(form);

        Assert.True(window.Height <= window.LogicalToDeviceUnits(640), $"height {window.Height}");
        Assert.True(window.ClientSize.Width >= window.LogicalToDeviceUnits(560), $"width {window.ClientSize.Width}");
        Assert.Equal(2, window.ShownGroups.Select(group => group.Left).Distinct().Count());
        Assert.All(window.ShownGroups, group =>
        {
            Assert.True(group.Right <= window.ClientSize.Width, $"{group.Text}: {group.Right}");
            Assert.True(group.Bottom <= window.ResetButton.Top, $"{group.Text}: {group.Bottom}");
        });
    }

    [Fact]
    public void NoText_IsCut()
    {
        using MainForm form = new(() => false);
        using var window = new SettingsForm(form);

        foreach (GroupBox group in window.ShownGroups)
        {
            Assert.True(TextRenderer.MeasureText(group.Text, group.Font).Width <= group.Width, group.Text);
            foreach (ButtonBase box in group.Controls.OfType<ButtonBase>().Where(box => box != window.AlwaysSectionBox))
            {
                Assert.True(box.GetPreferredSize(Size.Empty).Width <= box.Width, $"{box.Text}: {box.GetPreferredSize(Size.Empty).Width} > {box.Width}");
                Assert.True(box.Right <= group.ClientSize.Width, box.Text);
            }
        }

        foreach (Button button in new[] { window.ResetButton, (Button)window.CancelButton! })
        {
            Assert.True(button.GetPreferredSize(Size.Empty).Width <= button.Width, button.Text);
        }
    }
}
