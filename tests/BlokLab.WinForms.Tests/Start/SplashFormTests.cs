using BlokLab.WinForms.Animation;
using BlokLab.WinForms.Start;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Start;

public class SplashFormTests
{
    [Fact]
    public void Window_IsBorderlessInTheMiddleOfTheScreenAndOutOfTheTaskbar()
    {
        using var splash = new SplashForm(Theme.Light);

        Assert.Equal(FormBorderStyle.None, splash.FormBorderStyle);
        Assert.Equal(FormStartPosition.CenterScreen, splash.StartPosition);
        Assert.False(splash.ShowInTaskbar);
        Assert.False(splash.ControlBox);
    }

    [Fact]
    public void Window_ShowsTheNameTheVersionAndTheFirstStatus()
    {
        using var splash = new SplashForm(Theme.Light);

        Assert.Contains(splash.Controls.OfType<Label>(), label => label.Text == Ui.AppName);
        Assert.Contains(splash.Controls.OfType<Label>(), label => label.Text == string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.SplashVersion, SplashForm.VersionText()));
        Assert.Equal(Ui.SplashStarting, splash.Status);
        Assert.Matches(@"^\d+\.\d+\.\d+$", SplashForm.VersionText());
    }

    [Fact]
    public void Report_UpdatesTheStatusLineAndTheTarget_AndTheBarFollowsAtOnceWithoutAnimations()
    {
        bool before = AnimationPolicy.ProgramEnabled;
        try
        {
            AnimationPolicy.ProgramEnabled = false;
            using var splash = new SplashForm(Theme.Light);

            splash.Report(0.4, "Wczytuję silnik algebry…");

            Assert.Equal("Wczytuję silnik algebry…", splash.Status);
            Assert.Equal(0.4, splash.Target);
            Assert.Equal(0.4, splash.Progress, 6);

            splash.Report(5, "Gotowe");

            Assert.Equal(1, splash.Target);
            Assert.Equal(1, splash.Progress, 6);
        }
        finally
        {
            AnimationPolicy.ProgramEnabled = before;
        }
    }

    [Fact]
    public void Finish_ClosesTheWindow_AndCanBeCalledTwice()
    {
        var splash = new SplashForm(Theme.Light);
        splash.Show();
        bool closed = false;
        splash.FormClosed += (_, _) => closed = true;

        splash.Finish();
        splash.Finish();

        Assert.True(closed);
        Assert.True(splash.IsDisposed);
    }

    [Fact]
    public void Open_ShowsAndPaintsTheWindowAtOnce()
    {
        using SplashForm splash = SplashForm.Open(Theme.Dark);

        Assert.True(splash.Visible);
        Assert.True(splash.IsHandleCreated);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Background_IsTheGradientOfTheTheme(bool dark)
    {
        ThemePalette palette = dark ? Theme.Dark : Theme.Light;
        ThemeLook look = ThemeLook.For(palette);
        using var splash = new SplashForm(palette);
        using var bitmap = new Bitmap(splash.ClientSize.Width, splash.ClientSize.Height);

        splash.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));

        Color top = bitmap.GetPixel(4, 4);
        Color bottom = bitmap.GetPixel(4, bitmap.Height - 4);
        Assert.True(Distance(top, look.GradientFrom) < 40);
        Assert.True(Distance(bottom, look.GradientTo) < 40);
    }

    [Fact]
    public void Mark_IsDrawnAboveTheName()
    {
        using var splash = new SplashForm(Theme.Light);
        using var bitmap = new Bitmap(splash.ClientSize.Width, splash.ClientSize.Height);

        splash.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));

        // Left block of the mark: white on the gradient.
        int x = (bitmap.Width / 2) - splash.LogicalToDeviceUnits(30);
        int y = splash.LogicalToDeviceUnits(40 + 48);
        Assert.True(bitmap.GetPixel(x, y).R > 220);
    }

    [Fact]
    public void Text_HasContrastAtLeast4_5_OnTheGradient()
    {
        foreach (ThemePalette palette in new[] { Theme.Light, Theme.Dark })
        {
            using var splash = new SplashForm(palette);
            ThemeLook look = ThemeLook.For(palette);

            foreach (Label label in splash.Controls.OfType<Label>())
            {
                Assert.True(Theming.CssTokens.Contrast(label.ForeColor, look.GradientFrom) >= 4.5);
                Assert.True(Theming.CssTokens.Contrast(label.ForeColor, look.GradientTo) >= 4.5);
            }
        }
    }

    [Fact]
    public void ProgressBar_HasAnAccessibleNameAndClampsItsValue()
    {
        using var splash = new SplashForm(BlokLab.WinForms.Theming.Theme.Light);
        var bar = splash.Controls.OfType<BlokLab.WinForms.Controls.ThinProgressBar>().Single();

        bar.Value = 7;
        Assert.Equal(1, bar.Value);
        bar.Value = -1;
        Assert.Equal(0, bar.Value);
        bar.Value = 0.5;
        bar.Width = 200;

        Assert.Equal(100, bar.FillWidth);
        Assert.Equal(Ui.SplashProgress, bar.AccessibleName);
    }

    private static double Distance(Color a, Color b) => Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B);
}
