using BlokLab.WinForms.Pages;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Pages;

/// <summary>„Ćwiczenia” before the first task: a hint in the empty picture, and the level label in line with its list.</summary>
public sealed class PracticeEmptyStateTests
{
    [Fact]
    public void BeforeTheFirstTask_TheHintIsShown_AndItGoesAwayWithTheTask()
    {
        using var window = new PracticeForm(Theme.Light);

        Assert.Equal(Ui.PracticeEmpty, window.EmptyHint.Text);
        Assert.True(window.EmptyHint.Visible || !window.EmptyHint.IsHandleCreated);
        Assert.Null(window.Picture);

        window.NewProblem();

        Assert.False(window.EmptyHint.Visible);
        Assert.NotNull(window.Picture);
    }

    [Fact]
    public void LevelLabel_IsCentredOnTheList()
    {
        using var window = new PracticeForm(Theme.Light);
        window.PerformLayout();

        int label = window.LevelLabel.Top + (window.LevelLabel.Height / 2);
        int list = window.LevelList.Top + (window.LevelList.Height / 2);

        Assert.InRange(label - list, -2, 2);
        Assert.Equal(ContentAlignment.MiddleLeft, window.LevelLabel.TextAlign);
        Assert.True(window.LevelLabel.Width >= window.LevelLabel.PreferredWidth);
    }
}
