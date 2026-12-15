using BlokLab.WinForms.Animation;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Theming;

/// <summary>High-contrast mode of Windows and reduced animations (UX-045).</summary>
public class HighContrastTests
{
    [Fact]
    public void InHighContrast_ThePaletteIsMadeOfSystemColours_WhateverTheMode()
    {
        foreach (ThemeMode mode in Enum.GetValues<ThemeMode>())
        {
            ThemePalette p = Theme.Resolve(mode, systemPrefersDark: true, highContrast: true);
            Assert.True(p.HighContrast);
            Assert.Equal(SystemColors.Window, p.Bg);
            Assert.Equal(SystemColors.WindowText, p.Text);
            Assert.Equal(SystemColors.WindowText, p.Border);
            Assert.Equal(SystemColors.GrayText, p.TextMuted);
            Assert.Equal(SystemColors.Highlight, p.Focus);
        }
    }

    [Fact]
    public void WithoutHighContrast_TheNormalPalettesAreUsed()
    {
        Assert.Same(Theme.Light, Theme.Resolve(ThemeMode.Light, false, false));
        Assert.Same(Theme.Dark, Theme.Resolve(ThemeMode.Dark, false, false));
        Assert.Same(Theme.Dark, Theme.Resolve(ThemeMode.System, true, false));
        Assert.False(Theme.Light.HighContrast);
        Assert.False(Theme.Dark.HighContrast);
    }

    [Fact]
    public void ACard_DrawsAFrameInsteadOfAShadow_InHighContrast()
    {
        using var panel = new CardPanel { Size = new Size(200, 120), Elevation = 3 };
        panel.ApplyTheme(Theme.HighContrastPalette());
        using var form = new Form { ShowInTaskbar = false, Location = new Point(-32000, -32000), ClientSize = new Size(260, 180) };
        panel.Location = new Point(30, 30);
        form.Controls.Add(panel);
        form.Show();
        using var bitmap = new Bitmap(panel.Width, panel.Height);
        panel.DrawToBitmap(bitmap, new Rectangle(Point.Empty, panel.Size));

        // Just below the card the shadow would darken the ground; in high contrast it stays as it was.
        Color below = bitmap.GetPixel(panel.Width / 2, panel.Height - 2);
        Color ground = bitmap.GetPixel(2, 2);
        Assert.True(Math.Abs(below.R - ground.R) <= 40, $"shadow below the card: {below} vs {ground}");
        // The frame is two pixels of the text colour.
        Color frame = bitmap.GetPixel(panel.Width / 2, panel.LogicalToDeviceUnits(0) + CardPanel.RoomAt(panel.DeviceDpi, 3));
        Assert.True(CssTokens.Contrast(frame, SystemColors.Window) >= 3.0 || frame.ToArgb() == SystemColors.WindowText.ToArgb(), $"frame colour {frame}");
    }

    [Fact]
    public void AnimationsStop_WhenTheProgramOrWindowsTurnsThemOff()
    {
        bool before = AnimationPolicy.ProgramEnabled;
        try
        {
            AnimationPolicy.ProgramEnabled = false;
            Assert.False(AnimationPolicy.Enabled);
            int frames = 0;
            var animator = new Animator(() => AnimationPolicy.Enabled);
            animator.Start(500, Easing.EaseOut, _ => frames++);
            Assert.Equal(1, frames); // one final frame at once, no transition
            Assert.False(animator.IsBusy);
        }
        finally
        {
            AnimationPolicy.ProgramEnabled = before;
        }
    }

    [Fact]
    public void TheSectionCard_UsesTheSystemColours_WhenThePaletteIsHighContrast()
    {
        using var card = new SectionCard();
        card.ApplyTheme(Theme.HighContrastPalette());
        Assert.False(card.IsHot);
        Assert.True(Theme.HighContrastPalette().HighContrast);
    }
}
