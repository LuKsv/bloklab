using BlokLab.Algebra.Display;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Animation;
using BlokLab.WinForms.Solving;

namespace BlokLab.WinForms.Tests.Solving;

/// <summary>Playing the steps: fading marks, automatic playing and its speed (UX-025).</summary>
public class StepPlaybackTransitionTests
{
    private static Solution ThreeSteps()
    {
        SolutionStep Step(int n) => new(n, $"Reguła {n}", "series", new RichTextBuilder().AddText("Opis.").Build(), snapshot: Diagram.Empty);
        return new Solution("Test", "redukcja", [Step(1), Step(2), Step(3)], new MathNode.Text("G"));
    }

    private static StepPlayback Started()
    {
        var playback = new StepPlayback();
        Assert.True(playback.Start(ThreeSteps()));
        return playback;
    }

    [Fact]
    public void TheAutoPlayer_GoesToTheNextStepWhenTheTimeIsOver_AndStopsAtTheEnd()
    {
        StepPlayback playback = Started();
        var auto = new StepAutoPlay(playback);
        Assert.True(auto.Start());

        auto.Advance(TimeSpan.FromMilliseconds(1900));
        Assert.Equal(0, playback.Position);
        auto.Advance(TimeSpan.FromMilliseconds(100));
        Assert.Equal(1, playback.Position);
        Assert.True(auto.IsPlaying);
        auto.Advance(TimeSpan.FromMilliseconds(2000));
        Assert.Equal(2, playback.Position);
        Assert.False(auto.IsPlaying);
    }

    [Theory]
    [InlineData(StepAutoPlaySpeed.Slow, 3000)]
    [InlineData(StepAutoPlaySpeed.Normal, 2000)]
    [InlineData(StepAutoPlaySpeed.Fast, 1000)]
    public void TheSpeed_ChangesHowLongAStepStays(StepAutoPlaySpeed speed, int ms)
    {
        StepPlayback playback = Started();
        var auto = new StepAutoPlay(playback);
        auto.SetSpeed(speed);
        Assert.Equal(ms, auto.IntervalMs);
        _ = auto.Start();

        auto.Advance(TimeSpan.FromMilliseconds(ms - 1));
        Assert.Equal(0, playback.Position);
        auto.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Equal(1, playback.Position);
    }

    [Fact]
    public void TheSpeedButton_GoesThroughAllSpeedsAndRoundAgain()
    {
        var auto = new StepAutoPlay(Started());
        var seen = new List<StepAutoPlaySpeed> { auto.Speed };
        for (int i = 0; i < 3; i++)
        {
            auto.CycleSpeed();
            seen.Add(auto.Speed);
        }

        Assert.Equal([StepAutoPlaySpeed.Normal, StepAutoPlaySpeed.Fast, StepAutoPlaySpeed.Slow, StepAutoPlaySpeed.Normal], seen);
    }

    [Fact]
    public void Playing_FromTheLastStep_StartsAgainFromTheFirst()
    {
        StepPlayback playback = Started();
        playback.Next();
        playback.Next();
        var auto = new StepAutoPlay(playback);
        Assert.True(auto.Start());
        Assert.Equal(0, playback.Position);
    }

    [Fact]
    public void ClosingThePlayer_StopsPlaying()
    {
        StepPlayback playback = Started();
        var auto = new StepAutoPlay(playback);
        _ = auto.Start();
        playback.Close();
        Assert.False(auto.IsPlaying);
        Assert.False(auto.Start());
    }

    [Fact]
    public void ThePanel_FadesTheMarksInWhenTheStepChanges()
    {
        var animator = new Animator(() => true);
        StepPlayback playback = Started();
        using var panel = new StepPlayerPanel(playback, _ => true, animator);

        playback.Next();
        Assert.Equal(0F, panel.Picture.HighlightStrength);
        animator.Advance(TimeSpan.FromMilliseconds(150));
        Assert.InRange(panel.Picture.HighlightStrength, 0.1F, 0.99F);
        animator.Advance(TimeSpan.FromMilliseconds(200));
        Assert.Equal(1F, panel.Picture.HighlightStrength);
    }

    [Fact]
    public void WithAnimationsOff_TheMarksShowAtOnce()
    {
        StepPlayback playback = Started();
        using var panel = new StepPlayerPanel(playback, _ => true, new Animator(() => false));
        playback.Next();
        Assert.Equal(1F, panel.Picture.HighlightStrength);
    }

    [Fact]
    public void ThePanelButtons_PlayPauseAndChangeTheSpeed()
    {
        StepPlayback playback = Started();
        using var panel = new StepPlayerPanel(playback, _ => true, new Animator(() => false));
        Assert.Equal(Ui.StepPlayerPlay, panel.PlayButton.Text);

        panel.PlayButton.PerformClick();
        Assert.True(panel.AutoPlay.IsPlaying);
        Assert.Equal(Ui.StepPlayerPause, panel.PlayButton.Text);
        panel.PlayButton.PerformClick();
        Assert.False(panel.AutoPlay.IsPlaying);

        string before = panel.SpeedButton.Text;
        panel.SpeedButton.PerformClick();
        Assert.NotEqual(before, panel.SpeedButton.Text);
        Assert.Contains(Ui.StepSpeedFast, panel.SpeedButton.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheArrowKeys_ChangeTheStepOfTheMainWindow()
    {
        using var form = new MainForm(() => false);
        form.OpenExample("01-pojedyncza-petla.blok");
        Assert.True(form.Solve());
        Assert.True(form.Playback.Start(form.Solutions.Transfers[0].Reduction!));
        Assert.True(form.HandlePlaybackKey(Keys.Right, isTextInput: false));
        Assert.Equal(1, form.Playback.Position);
        Assert.True(form.HandlePlaybackKey(Keys.Left, isTextInput: false));
        Assert.Equal(0, form.Playback.Position);
    }
}
