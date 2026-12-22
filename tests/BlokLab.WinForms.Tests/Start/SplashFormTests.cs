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
        using var splash = new SplashForm(Theme.Light, () => false);

        splash.Report(0.4, "Wczytuję silnik algebry…");

        Assert.Equal("Wczytuję silnik algebry…", splash.Status);
        Assert.Equal(0.4, splash.Target);
        Assert.Equal(0.4, splash.Progress, 6);

        splash.Report(5, "Gotowe");

        Assert.Equal(1, splash.Target);
        Assert.Equal(1, splash.Progress, 6);
    }

    [Fact]
    public void Finish_ClosesTheWindow_AndCanBeCalledTwice()
    {
        var splash = new SplashForm(Theme.Light, () => false) { MinimumTime = TimeSpan.Zero };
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
    public void Background_IsTheCalmBackdropOfTheTheme(bool dark)
    {
        ThemePalette palette = dark ? Theme.Dark : Theme.Light;
        ThemeLook look = ThemeLook.For(palette);
        using var splash = new SplashForm(palette);
        using var bitmap = new Bitmap(splash.ClientSize.Width, splash.ClientSize.Height);

        splash.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));

        Color top = bitmap.GetPixel(4, 4);
        Color bottom = bitmap.GetPixel(4, bitmap.Height - 4);
        Assert.True(Distance(top, look.Backdrop) < 12);
        Assert.True(Distance(bottom, look.Backdrop) < 12);
    }

    [Fact]
    public void Mark_IsDrawnAboveTheName()
    {
        using var splash = new SplashForm(Theme.Light);
        using var bitmap = new Bitmap(splash.ClientSize.Width, splash.ClientSize.Height);

        splash.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));

        // The coloured mark (blue square, white blocks) stands in the middle above the name.
        int x = bitmap.Width / 2;
        int y = splash.LogicalToDeviceUnits(40 + 48);
        int side = splash.LogicalToDeviceUnits(40);
        bool blue = false, white = false;
        for (int dx = -side; dx <= side; dx += 2)
        {
            Color pixel = bitmap.GetPixel(x + dx, y);
            blue |= pixel.B > pixel.R + 60;
            white |= pixel.R > 240 && pixel.G > 240 && pixel.B > 240;
        }

        Assert.True(blue && white);
    }

    [Fact]
    public void Text_HasContrastAtLeast4_5_OnTheBackdrop()
    {
        foreach (ThemePalette palette in new[] { Theme.Light, Theme.Dark })
        {
            using var splash = new SplashForm(palette);
            ThemeLook look = ThemeLook.For(palette);

            foreach (Label label in splash.Controls.OfType<Label>())
            {
                Assert.True(Theming.CssTokens.Contrast(label.ForeColor, look.Backdrop) >= 4.5);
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

public class SplashTransitionTests
{
    private sealed class Probe(ThemePalette palette) : SplashForm(palette, () => false)
    {
        public void Press() => OnKeyDown(new KeyEventArgs(Keys.Space));
    }

    [Fact]
    public void MinimumTime_IsSevenHundredMilliseconds()
    {
        using var splash = new SplashForm(Theme.Light);

        Assert.Equal(TimeSpan.FromMilliseconds(700), splash.MinimumTime);
    }

    [Fact]
    public void Finish_WaitsForTheMinimumTime()
    {
        var splash = new SplashForm(Theme.Light, () => false) { MinimumTime = TimeSpan.FromMilliseconds(300) };
        splash.Show();
        var watch = System.Diagnostics.Stopwatch.StartNew();

        splash.Finish();

        Assert.True(watch.ElapsedMilliseconds >= 250, $"{watch.ElapsedMilliseconds} ms");
        Assert.True(splash.IsDisposed);
    }

    [Fact]
    public void AKeyPress_SkipsTheWaiting()
    {
        var splash = new Probe(Theme.Light) { MinimumTime = TimeSpan.FromSeconds(30) };
        splash.Show();
        splash.Press();
        var watch = System.Diagnostics.Stopwatch.StartNew();

        splash.Finish();

        Assert.True(splash.Skipped);
        Assert.True(watch.ElapsedMilliseconds < 5000);
    }

    [Fact]
    public void Finish_ClosingTheSplash_DoesNotEndTheProgram()
    {
        var splash = new SplashForm(Theme.Light, () => false) { MinimumTime = TimeSpan.Zero };
        splash.Show();
        using var next = new Form();
        next.Show();

        splash.Finish();

        Assert.True(next.Visible);
        Assert.False(next.IsDisposed);
    }

    [Fact]
    public void WindowFade_StartsTransparentAndEndsOpaque_WhenAnimating()
    {
        using var form = new Form();
        double atLoad = -1;
        WindowFade.In(form, () => true);
        form.Load += (_, _) => atLoad = form.Opacity;
        form.Show();
        for (int i = 0; i < 80 && form.Opacity < 1; i++)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }

        Assert.Equal(0, atLoad);
        Assert.Equal(1, form.Opacity, 3);
    }

    [Fact]
    public void WindowFade_WithoutAnimations_ChangesNothing()
    {
        using var form = new Form();
        WindowFade.In(form, () => false);
        bool done = false;

        form.Show();
        WindowFade.Out(form, () => false, () => done = true);

        Assert.Equal(1, form.Opacity);
        Assert.True(done);
    }
}
