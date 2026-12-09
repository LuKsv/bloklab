using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Solutions;

namespace BlokLab.Editing.Tests;

public class StepPlaybackTests
{
    private static Solution Example07()
    {
        string dir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        Diagram diagram = BlokLab.Engine.Diagrams.Layout.AutoLayout.Arrange(BlokScriptParser.Parse(File.ReadAllText(Directory.EnumerateFiles(dir, "07-*.blok").Single())));
        var pair = diagram.Expectations[0];
        return ReductionSolution.Build(diagram, pair.InputName, pair.OutputName, new ReductionOptions { ExactCheck = true });
    }

    [Fact]
    public void Idle_ShowsNothing()
    {
        StepPlayback playback = new();

        Assert.False(playback.Active);
        Assert.Null(playback.Diagram);
        Assert.Null(playback.Step);
        Assert.False(playback.CanGoBack);
        Assert.False(playback.CanGoForward);
    }

    [Fact]
    public void Start_ShowsTheChosenStep_AndMovesBothWaysWithinBounds()
    {
        Solution solution = Example07();
        StepPlayback playback = new();

        Assert.True(playback.Start(solution, 2));

        Assert.True(playback.Active);
        Assert.Same(solution.Steps[2], playback.Step);
        Assert.Same(solution.Steps[2].Snapshot, playback.Diagram);
        playback.Next();
        Assert.Same(solution.Steps[3], playback.Step);
        playback.Previous();
        playback.Previous();
        playback.Previous();
        playback.Previous();
        Assert.Equal(0, playback.Position);
        Assert.False(playback.CanGoBack);
        for (int i = 0; i < 100; i++)
        {
            playback.Next();
        }

        Assert.False(playback.CanGoForward);
        Assert.Equal(playback.Count - 1, playback.Position);
    }

    [Fact]
    public void BeforeAfterSwitch_ShowsThePreviousDiagram_ExceptAtTheFirstStep()
    {
        Solution solution = Example07();
        StepPlayback playback = new();
        playback.Start(solution, 3);

        playback.ToggleBefore();

        Assert.True(playback.ShowBefore);
        Assert.Same(solution.Steps[2].Snapshot, playback.Diagram);
        playback.Start(solution, 0);
        playback.ToggleBefore();
        Assert.Same(solution.Steps[0].Snapshot, playback.Diagram);
    }

    [Fact]
    public void Close_ReturnsToEditing_AndRaisesChanged()
    {
        StepPlayback playback = new();
        int changes = 0;
        playback.Changed += (_, _) => changes++;
        playback.Start(Example07());

        playback.Close();
        playback.Close();

        Assert.False(playback.Active);
        Assert.Equal(2, changes);
    }

    [Fact]
    public void SolutionWithoutDiagrams_CannotBePlayed()
    {
        Solution plain = new("t", "m", [new SolutionStep(1, "s", "r", new RichTextBuilder().AddText("x").Build())], new MathNode.Text("r"));

        Assert.False(new StepPlayback().Start(plain));
    }
}
