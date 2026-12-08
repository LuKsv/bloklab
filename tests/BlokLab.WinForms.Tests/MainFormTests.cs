using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests;

public class MainFormTests
{
    [Fact]
    public void Title_IsAppName()
    {
        using var form = new MainForm();

        Assert.Equal("BlokLab", form.Text);
        Assert.Equal(Ui.AppName, form.Text);
    }

    [Fact]
    public void Window_HasTheLogoIcon()
    {
        using var form = new MainForm();

        Assert.NotNull(form.Icon);
        Assert.True(form.ShowIcon);
        using Bitmap image = form.Icon.ToBitmap();
        Assert.Equal(LogoAccent.ToArgb(), image.GetPixel(image.Width / 2, image.Height / 8).ToArgb());
    }

    [Fact]
    public void Window_IsLargeEnoughForTheEditor()
    {
        using var form = new MainForm();

        Assert.True(form.MinimumSize.Width >= 640 && form.MinimumSize.Height >= 480);
    }

    [Fact]
    public void Sizes_AreAt96Dpi_AndScaledToTheMonitor()
    {
        using var form = new MainForm();

        Assert.Equal(AutoScaleMode.Dpi, form.AutoScaleMode);
        Assert.Equal(new SizeF(96F, 96F), form.AutoScaleDimensions);
        float scale = form.CurrentAutoScaleDimensions.Width / 96F;
        Assert.Equal((int)Math.Round(1024 * scale), form.ClientSize.Width);
    }

    [Fact]
    public void Theme_FollowsWindowsByDefault()
    {
        using var dark = new MainForm(() => true);
        using var light = new MainForm(() => false);

        Assert.Equal(ThemeMode.System, dark.ThemeMode);
        Assert.Same(Theme.Dark, dark.Palette);
        Assert.Equal(Theme.Dark.Bg, dark.BackColor);
        Assert.Same(Theme.Light, light.Palette);
        Assert.Equal(Theme.Light.Bg, light.BackColor);
    }

    [Fact]
    public void ThemeMenu_HasTheChoicesOfTheWebsite_CurrentOneChecked()
    {
        using var form = new MainForm(() => false);

        Assert.Equal([Ui.ThemeSystem, Ui.ThemeLight, Ui.ThemeDark], form.ThemeMenuItems.Select(i => i.Text));
        Assert.Equal([true, false, false], form.ThemeMenuItems.Select(i => i.Checked));
    }

    [Fact]
    public void ThemeMenu_Click_RecoloursTheWindow()
    {
        using var form = new MainForm(() => false);

        form.ThemeMenuItems[2].PerformClick();

        Assert.Equal(ThemeMode.Dark, form.ThemeMode);
        Assert.Equal(Theme.Dark.Bg, form.BackColor);
        Assert.Equal(Theme.Dark.Surface, form.MainMenuStrip!.BackColor);
        Assert.Equal([false, false, true], form.ThemeMenuItems.Select(i => i.Checked));

        form.ThemeMenuItems[1].PerformClick();

        Assert.Equal(Theme.Light.Bg, form.BackColor);
    }

    [Fact]
    public void TitleBar_FollowsTheTheme()
    {
        using var form = new MainForm(() => false);
        _ = form.Handle;
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041))
        {
            // Dark title bars need Windows 10 20H1 or newer; older systems keep the default one.
            Assert.Null(TitleBar.IsDark(form));
            return;
        }

        Assert.False(TitleBar.IsDark(form));
        form.ThemeMode = ThemeMode.Dark;
        Assert.True(TitleBar.IsDark(form));
        form.ThemeMode = ThemeMode.Light;
        Assert.False(TitleBar.IsDark(form));
    }

    [Fact]
    public void Window_UsesTheInterfaceFontOfTheWebsite()
    {
        using var form = new MainForm(() => false);

        Assert.Equal(Theme.UiFontFamily, form.Font.FontFamily.Name);
    }

    [Fact]
    public void Window_HoldsOneEmptyEditorState()
    {
        using var form = new MainForm(() => false);

        Assert.NotNull(form.Editor);
        Assert.Same(form.Editor, form.Editor);
        Assert.Empty(form.Editor.Diagram.Elements);
        Assert.False(form.Editor.CanUndo);
    }

    [Fact]
    public void EditorChange_UpdatesTheWindowTitle_AndUndoRestoresIt()
    {
        using var form = new MainForm(() => false);

        form.Editor.Apply(diagram => diagram.WithTitle("Zadanie 3"), "Zmień tytuł");

        Assert.Equal(string.Format(Ui.WindowTitleWithDiagram, "Zadanie 3"), form.Text);
        Assert.Equal("Zadanie 3 · BlokLab", form.Text);

        Assert.True(form.Editor.Undo());
        Assert.Equal(Ui.AppName, form.Text);
    }

    [Fact]
    public void EditorTexts_AreTheWindowsFormsTexts()
    {
        Assert.Equal(Ui.EditorHistoryArrange, Ui.EditorTexts.EditorHistoryArrange);
        Assert.Equal(Ui.ExpressionDivideByZero, Ui.EditorTexts.ExpressionDivideByZero);
    }

    // The background of src/BlokLab.Web/wwwroot/favicon.svg (the accent colour of the light theme).
    internal static readonly Color LogoAccent = ColorTranslator.FromHtml("#1f5fae");
}
