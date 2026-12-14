using BlokLab.WinForms.Help;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Help;

public sealed class WelcomeTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "bloklab-welcome-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void TheSlides_AreShownOnlyTheFirstTime()
    {
        WelcomeStore store = new(Path.Combine(_directory, "powitanie.txt"));
        Assert.True(store.ShouldShow);

        Assert.True(store.MarkShown());

        Assert.False(store.ShouldShow);
        Assert.False(new WelcomeStore(store.Path).ShouldShow);
    }

    [Fact]
    public void ThereAreThreeSlides_WithTitlesAndText()
    {
        Assert.Equal(3, WelcomeSlide.All.Count);
        Assert.All(WelcomeSlide.All, slide =>
        {
            Assert.NotEmpty(slide.Title);
            Assert.NotEmpty(slide.Text);
        });
        Assert.Equal(3, WelcomeSlide.All.Select(slide => slide.Art).Distinct().Count());
    }

    [Fact]
    public void Next_WalksThroughTheSlides_AndTheLastOneClosesTheWindow()
    {
        using WelcomeForm form = new(Theme.Light);
        form.Show();
        Assert.Equal(0, form.Index);
        Assert.False(form.BackButton.Visible);
        Assert.Equal(Ui.WelcomeNext, form.NextButton.Text);

        form.NextButton.PerformClick();
        form.NextButton.PerformClick();

        Assert.True(form.IsLast);
        Assert.Equal(Ui.WelcomeStart, form.NextButton.Text);
        Assert.False(form.SkipButton.Visible);
        Assert.True(form.BackButton.Visible);
        form.Back();
        Assert.Equal(1, form.Index);
        form.Next();
        form.NextButton.PerformClick();
        Assert.Equal(DialogResult.OK, form.DialogResult);
    }

    [Fact]
    public void Skip_AndEscape_CloseTheWindow()
    {
        using WelcomeForm form = new(Theme.Dark);
        Assert.Same(form.SkipButton, form.CancelButton);
        Assert.Equal(DialogResult.Cancel, form.SkipButton.DialogResult);
    }

    [Theory]
    [InlineData(WelcomeArt.Mark)]
    [InlineData(WelcomeArt.Blocks)]
    [InlineData(WelcomeArt.Page)]
    public void EverySlidePicture_DrawsSomething_AtEverySize(WelcomeArt art)
    {
        foreach (int size in new[] { 48, 128, 256 })
        {
            using var bitmap = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.Clear(Color.Black);
                WelcomeArtist.Draw(g, new RectangleF(0, 0, size, size), art, Color.White);
            }

            bool drawn = false;
            for (int x = 0; x < size && !drawn; x++)
            {
                for (int y = 0; y < size && !drawn; y++)
                {
                    drawn = bitmap.GetPixel(x, y).R > 100;
                }
            }

            Assert.True(drawn);
        }
    }

    [Fact]
    public void TheHelpMenu_HasTheWelcomeItem()
    {
        using MainForm form = new();
        ToolStripMenuItem help = form.MainMenuStrip!.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == Ui.MenuHelpWindows);
        Assert.Contains(help.DropDownItems.OfType<ToolStripMenuItem>(), item => item.Text == Ui.MenuWelcome);
    }
}
