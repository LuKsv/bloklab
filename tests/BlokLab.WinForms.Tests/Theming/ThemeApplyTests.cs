using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Theming;

public sealed class ThemeApplyTests : IDisposable
{
    private readonly Form _form = new();
    private readonly Panel _panel = new();
    private readonly TextBox _input = new();
    private readonly Button _solve = new();
    private readonly Button _other = new();
    private readonly LinkLabel _link = new();
    private readonly Label _label = new();
    private readonly MenuStrip _menu = new();
    private readonly ToolStripMenuItem _view = new("x");
    private readonly ToolStripMenuItem _child = new("y");

    public ThemeApplyTests()
    {
        // Controls nested in a panel, so that Apply has to walk the whole tree.
        _panel.Controls.AddRange([_input, _solve, _other, _link, _label]);
        _view.DropDownItems.Add(_child);
        _menu.Items.Add(_view);
        _form.Controls.AddRange([_panel, _menu]);
        _form.AcceptButton = _solve;
    }

    public void Dispose() => _form.Dispose();

    [Fact]
    public void Form_GetsWindowBackgroundAndText()
    {
        Theme.Apply(_form, Theme.Dark);

        Assert.Equal(Theme.Dark.Bg, _form.BackColor);
        Assert.Equal(Theme.Dark.Text, _form.ForeColor);
        // Panels and labels inherit the colours of the form (no white islands).
        Assert.Equal(Theme.Dark.Bg, _panel.BackColor);
        Assert.Equal(Theme.Dark.Text, _label.ForeColor);
    }

    [Fact]
    public void AcceptButton_IsPrimary_OtherButtonsAreFlatSurfaces()
    {
        Theme.Apply(_form, Theme.Light);

        Assert.Equal(FlatStyle.Flat, _solve.FlatStyle);
        Assert.Equal(Theme.Light.Accent, _solve.BackColor);
        Assert.Equal(Theme.Light.AccentText, _solve.ForeColor);
        Assert.Equal(FlatStyle.Flat, _other.FlatStyle);
        Assert.Equal(Theme.Light.Surface, _other.BackColor);
        Assert.Equal(Theme.Light.Border, _other.FlatAppearance.BorderColor);
    }

    [Fact]
    public void TextBox_IsFlatSurface()
    {
        Theme.Apply(_form, Theme.Dark);

        Assert.Equal(BorderStyle.FixedSingle, _input.BorderStyle);
        Assert.Equal(Theme.Dark.Surface, _input.BackColor);
        Assert.Equal(Theme.Dark.Text, _input.ForeColor);
    }

    [Fact]
    public void Link_HasLinkColor()
    {
        Theme.Apply(_form, Theme.Dark);

        Assert.Equal(Theme.Dark.Link, _link.LinkColor);
    }

    [Fact]
    public void Menus_UseThemeRenderer_DropDownsToo()
    {
        Theme.Apply(_form, Theme.Dark);

        Assert.Same(Theme.Dark, Assert.IsType<ThemeRenderer>(_menu.Renderer).Palette);
        Assert.Same(Theme.Dark, Assert.IsType<ThemeRenderer>(_view.DropDown.Renderer).Palette);
        Assert.Equal(Theme.Dark.Surface, _view.DropDown.BackColor);
        Assert.Equal(Theme.Dark.Text, _child.ForeColor);
    }

    [Fact]
    public void ApplyingAgain_ReplacesEveryColor()
    {
        Theme.Apply(_form, Theme.Dark);
        Theme.Apply(_form, Theme.Light);

        Assert.Equal(Theme.Light.Bg, _form.BackColor);
        Assert.Equal(Theme.Light.Accent, _solve.BackColor);
        Assert.Equal(Theme.Light.Surface, _other.BackColor);
        Assert.Equal(Theme.Light.Surface, _input.BackColor);
        Assert.Same(Theme.Light, Assert.IsType<ThemeRenderer>(_view.DropDown.Renderer).Palette);
        Assert.Equal(Theme.Light.Text, _child.ForeColor);
    }

    [Fact]
    public void DarkMenu_IsDrawnWithoutLightPixels()
    {
        Theme.Apply(_form, Theme.Dark);
        _menu.Size = new Size(200, 24);

        using var image = new Bitmap(_menu.Width, _menu.Height);
        _menu.DrawToBitmap(image, new Rectangle(Point.Empty, _menu.Size));

        Assert.Equal(Theme.Dark.Surface.ToArgb(), image.GetPixel(image.Width - 10, image.Height / 2).ToArgb());
        for (int x = 0; x < image.Width; x++)
        {
            for (int y = 0; y < image.Height; y++)
            {
                Color c = image.GetPixel(x, y);
                // Only the menu text may be light; it is the theme text colour or anti-aliasing towards it.
                Assert.True(c.GetBrightness() <= Theme.Dark.Text.GetBrightness() + 0.01F, $"Light pixel {c} at ({x},{y}).");
            }
        }
    }

    [Theory]
    [InlineData(ThemeMode.Light, false, false)]
    [InlineData(ThemeMode.Light, true, false)]
    [InlineData(ThemeMode.Dark, false, true)]
    [InlineData(ThemeMode.Dark, true, true)]
    [InlineData(ThemeMode.System, false, false)]
    [InlineData(ThemeMode.System, true, true)]
    public void Resolve_SystemFollowsWindows_OthersAreFixed(ThemeMode mode, bool systemDark, bool expectedDark)
    {
        Assert.Same(expectedDark ? Theme.Dark : Theme.Light, Theme.Resolve(mode, systemDark));
    }

    [Fact]
    public void SystemPrefersDark_ReadsTheSettingWithoutFailing()
    {
        _ = Theme.SystemPrefersDark();
    }
}
