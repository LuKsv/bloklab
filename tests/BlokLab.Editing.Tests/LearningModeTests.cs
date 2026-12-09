using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

namespace BlokLab.Editing.Tests;

public class LearningModeTests
{
    private static Solution Three() => new("t", "m",
        Enumerable.Range(1, 3).Select(n => new SolutionStep(n, $"s{n}", "r", new RichTextBuilder().AddText("x").Build())),
        new MathNode.Text("r"));

    [Fact]
    public void Off_ShowsEverything()
    {
        LearningMode mode = new();

        Assert.Equal(3, mode.VisibleCount(Three()));
    }

    [Fact]
    public void On_StartsWithTheFirstStep_AndRevealsOneByOneUntilComplete()
    {
        LearningMode mode = new();
        Solution solution = Three();
        mode.Toggle();

        Assert.Equal(1, mode.VisibleCount(solution));
        Assert.False(mode.IsComplete(solution));
        mode.RevealNext(solution);
        mode.RevealNext(solution);
        mode.RevealNext(solution);

        Assert.Equal(3, mode.VisibleCount(solution));
        Assert.True(mode.IsComplete(solution));
    }

    [Fact]
    public void SwitchingOffAndOn_HidesTheStepsAgain()
    {
        LearningMode mode = new();
        Solution solution = Three();
        mode.Toggle();
        mode.RevealNext(solution);

        mode.Toggle();
        mode.Toggle();

        Assert.Equal(1, mode.VisibleCount(solution));
    }
}
