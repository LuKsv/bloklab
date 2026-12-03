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

    // The background of src/BlokLab.Web/wwwroot/favicon.svg (the accent colour of the light theme).
    internal static readonly Color LogoAccent = ColorTranslator.FromHtml("#1f5fae");
}
