using BlokLab.WinForms.Accounts;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Start;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Theming;

public class DarkThemeWindowTests
{
    private static TabControl FindTabControl(Control root) =>
        root.Controls.OfType<TabControl>().FirstOrDefault() ?? root.Controls.Cast<Control>().Select(FindTabControlOrNull).First(found => found is not null)!;

    private static TabControl? FindTabControlOrNull(Control root) =>
        root.Controls.OfType<TabControl>().FirstOrDefault() ?? root.Controls.Cast<Control>().Select(FindTabControlOrNull).FirstOrDefault(found => found is not null);

    [Fact]
    public void LoginWindow_TabPagesTakeTheDarkSurface()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        using LoginForm form = new(new AccountStore(path), Theme.Dark);

        TabPage[] pages = [.. FindTabControl(form).TabPages.Cast<TabPage>()];

        Assert.Equal(2, pages.Length);
        Assert.All(pages, page => Assert.Equal(Theme.Dark.Surface, page.BackColor));
        Assert.All(pages, page => Assert.Equal(Theme.Dark.Text, page.ForeColor));
    }

    [Fact]
    public void StartWindow_DisabledTilesUseTheMutedTextColour()
    {
        using StartForm form = new(Theme.Dark);

        TileButton tile = Assert.IsType<TileButton>(form.TileOf(StartSection.Electrical));

        Assert.False(tile.Enabled);
        Assert.Equal(Theme.Dark.TextMuted, tile.DisabledTextColor);
    }

    [Fact]
    public void Palette_ToolsAreLargeEnoughForTheirLabels_AtTheScreenScale()
    {
        using MainForm form = new(() => false);

        Assert.All(form.PaletteTools, tool =>
        {
            Size text = TextRenderer.MeasureText(tool.Label, tool.Font);
            Assert.True(tool.Width >= text.Width, $"{tool.Label}: {tool.Width} px is narrower than {text.Width} px.");
            Assert.True(tool.Height - tool.LogicalToDeviceUnits(34) >= text.Height, $"{tool.Label}: {tool.Height} px is too low.");
        });
    }
}
