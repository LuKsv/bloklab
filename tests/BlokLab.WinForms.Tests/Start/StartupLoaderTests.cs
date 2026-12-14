using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.WinForms.Animation;
using BlokLab.WinForms.Examples;
using BlokLab.WinForms.Start;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Start;

public class StartupLoaderTests
{
    private static StartupLoader Of(params StartupStage[] stages) => new(stages);

    [Fact]
    public void Default_HasTheStagesOfTheSplashLineInOrder()
    {
        Assert.Equal(
            [Ui.StartupAlgebra, Ui.StartupExample, Ui.StartupFormulas, Ui.StartupFonts, Ui.StartupSettings],
            StartupLoader.Default().Stages.Select(stage => stage.Name));
    }

    [Fact]
    public void Run_ReportsBeforeEachStageAndEndsAtOne_ProgressCountedFromStagesDone()
    {
        List<string> order = [];
        List<(double Fraction, string Status)> reports = [];
        StartupLoader loader = Of(
            new StartupStage("A", () => order.Add("A")),
            new StartupStage("B", () => order.Add("B")),
            new StartupStage("C", () => order.Add("C")),
            new StartupStage("D", () => order.Add("D")));

        IReadOnlyList<StartupStageResult> results = loader.Run((fraction, status) => reports.Add((fraction, status)));

        Assert.Equal(["A", "B", "C", "D"], order);
        Assert.Equal([0.0, 0.25, 0.5, 0.75, 1.0], reports.Select(r => r.Fraction));
        Assert.Equal(["A", "B", "C", "D", Ui.SplashReady], reports.Select(r => r.Status));
        Assert.Equal(["A", "B", "C", "D"], results.Select(r => r.Name));
        Assert.All(results, result => Assert.False(result.Failed));
    }

    [Fact]
    public void AFailingStage_DoesNotStopTheStart()
    {
        bool later = false;
        StartupLoader loader = Of(
            new StartupStage("bad", () => throw new InvalidOperationException("boom")),
            new StartupStage("good", () => later = true));

        IReadOnlyList<StartupStageResult> results = loader.Run((_, _) => { });

        Assert.True(later);
        Assert.True(results[0].Failed);
        Assert.False(results[1].Failed);
    }

    [Fact]
    public void Results_HaveTheTimeOfEachStage()
    {
        StartupLoader loader = Of(new StartupStage("slow", () => Thread.Sleep(30)));

        IReadOnlyList<StartupStageResult> results = loader.Run((_, _) => { });

        Assert.True(results[0].Elapsed >= TimeSpan.FromMilliseconds(25));
    }

    [Fact]
    public void DefaultStages_RunWithoutFailing()
    {
        IReadOnlyList<StartupStageResult> results = StartupLoader.Default().Run((_, _) => { });

        Assert.All(results, result => Assert.False(result.Failed, result.Name));
    }

    [Fact]
    public void WarmUp_DoesNotChangeTheResultOfASolve()
    {
        Diagram diagram = ExampleFiles.Load("07-ogata-zazebione.blok");
        DiagramExpectation pair = diagram.Expectations[0];
        RationalFunction before = ReductionEngine.Solve(diagram, pair.InputName, pair.OutputName).Transfer!;

        StartupLoader.Default().Run((_, _) => { });
        RationalFunction after = ReductionEngine.Solve(diagram, pair.InputName, pair.OutputName).Transfer!;

        Assert.True(RationalFunction.IsEquivalent(before, after));
    }

    [Fact]
    public void Runner_RunsTheStagesOffTheUiThread_AndTheSplashEndsFull()
    {
        bool before = AnimationPolicy.ProgramEnabled;
        try
        {
            AnimationPolicy.ProgramEnabled = false;
            int uiThread = Environment.CurrentManagedThreadId;
            int stageThread = -1;
            using var splash = new SplashForm(Theme.Light);
            StartupLoader loader = Of(
                new StartupStage("one", () => stageThread = Environment.CurrentManagedThreadId),
                new StartupStage("two", () => { }));

            IReadOnlyList<StartupStageResult> results = StartupRunner.Run(loader, splash);

            Assert.NotEqual(uiThread, stageThread);
            Assert.Equal(2, results.Count);
            Assert.Equal(1, splash.Target);
            Assert.Equal(1, splash.Progress, 6);
            Assert.Equal(Ui.SplashReady, splash.Status);
        }
        finally
        {
            AnimationPolicy.ProgramEnabled = before;
        }
    }

}
