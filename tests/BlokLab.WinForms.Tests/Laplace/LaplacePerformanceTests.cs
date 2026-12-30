using System.Diagnostics;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>
/// The speed of the section (LDZ-029): a task of degree 10 is solved and drawn within 1 s, a set of 20 tasks within 5 s
/// in the background (the window keeps answering), and „Anuluj” stops the set. The limits have a margin for a slow computer.
/// The tests run alone (other tests of the process would take the thread pool), and the set is measured by the processor time
/// of the process, which other test projects running at the same time hardly change (WIN-049).
/// </summary>
[Collection(TimingCollection.Name)]
public class LaplacePerformanceTests
{
    // Margin for a slow or busy computer (the tests run in parallel).
    private const int Margin = 3;

    private static string SetOf(int count) => string.Join("\n", Enumerable.Range(1, count).Select(i => (i % 4) switch
    {
        0 => $"{i}. y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0",
        1 => $"{i}. F(s) = 2/(s^2(3s+1))",
        2 => $"{i}. 3x' + e^(-t) + x = 4, x(0+) = 1",
        _ => $"{i}. Y(s) = 2/((s+2)(s-3)^2)",
    }));

    // Waits for the background solving as the program does: the window has its handle and its messages are handled.
    private static int Wait(LaplaceForm form, Task<int> solving)
    {
        var limit = Stopwatch.StartNew();
        while (!solving.IsCompleted && limit.Elapsed < TimeSpan.FromMinutes(1))
        {
            Application.DoEvents();
            Thread.Sleep(1);
        }

        Assert.True(solving.IsCompleted, "The set was not solved within a minute.");
        return solving.GetAwaiter().GetResult();
    }

    private static LaplaceForm WindowWithHandle()
    {
        LaplaceForm form = new(Theme.Light);
        _ = form.Handle;
        return form;
    }

    [Fact]
    public void ATaskOfDegree10_IsSolvedAndDrawnWithinASecond()
    {
        using LaplaceForm form = new(Theme.Light);
        form.EquationText = "x' + x = 1";
        Assert.True(form.Solve(), form.Problem);

        form.EquationText = "F(s) = 1/((s+1)(s+2)(s+3)(s+4)(s+5)(s+6)(s+7)(s+8)(s+9)(s+10))";
        var watch = Stopwatch.StartNew();
        Assert.True(form.Solve(), form.Problem);
        form.PerformLayout();
        watch.Stop();

        Assert.True(watch.ElapsedMilliseconds < 1000 * Margin, $"{watch.ElapsedMilliseconds} ms");
    }

    [Fact]
    public void ASetOf20Tasks_IsSolvedInTheBackgroundWithinFiveSeconds()
    {
        using LaplaceForm form = WindowWithHandle();
        Assert.True(form.LoadSet(SetOf(20)));

        var watch = Stopwatch.StartNew();
        TimeSpan cpuBefore = Process.GetCurrentProcess().TotalProcessorTime;
        Task<int> solving = form.SolveAllAsync(TestContext.Current.CancellationToken);
        bool answeredAtOnce = !solving.IsCompleted && form.IsSolvingAll && form.SolveAllButton.Text == Ui.LaplaceSolveAllCancel;
        int solved = Wait(form, solving);
        watch.Stop();
        TimeSpan cpu = Process.GetCurrentProcess().TotalProcessorTime - cpuBefore;

        Assert.True(answeredAtOnce, "The window waited for the whole set.");
        Assert.Equal(20, solved);
        Assert.All(form.SetStates, state => Assert.True(state));
        Assert.False(form.IsSolvingAll);
        Assert.Equal(Ui.LaplaceSolveAll, form.SolveAllButton.Text);
        Assert.Equal(0, form.SetList.SelectedIndex);
        Assert.True(watch.ElapsedMilliseconds < 5000 * Margin, $"{watch.ElapsedMilliseconds} ms");
        // Alone the set takes about 0,3 s of the processor: three times slower breaks the test.
        Assert.True(cpu.TotalMilliseconds < 1000, $"czas procesora {cpu.TotalMilliseconds:F0} ms");
    }

    [Fact]
    public void Cancel_StopsTheSet_AndKeepsWhatWasSolved()
    {
        using LaplaceForm form = WindowWithHandle();
        Assert.True(form.LoadSet(SetOf(8)));
        string? buttonWhileSolving = null;
        form.SetTaskSolved += (_, index) =>
        {
            buttonWhileSolving ??= form.SolveAllButton.Text;
            if (index == 1)
            {
                form.CancelSolveAll();
            }
        };

        int solved = Wait(form, form.SolveAllAsync(TestContext.Current.CancellationToken));

        Assert.Equal(2, solved);
        Assert.Equal([true, true, null, null, null, null, null, null], form.SetStates);
        Assert.Equal(Ui.LaplaceSolveAllCancel, buttonWhileSolving);
        Assert.Equal(Ui.LaplaceSolveAll, form.SolveAllButton.Text);
        Assert.False(form.IsSolvingAll);
        Assert.StartsWith("Anulowano. Rozwiązane zadania: 2 z 8", form.StatusText, StringComparison.Ordinal);
    }

    [Fact]
    public void ACancelledToken_SolvesNothing()
    {
        using LaplaceForm form = WindowWithHandle();
        Assert.True(form.LoadSet(SetOf(4)));

        bool?[] before = [.. form.SetStates];

        int solved = Wait(form, form.SolveAllAsync(new CancellationToken(canceled: true)));

        Assert.Equal(before.Count(state => state == true), solved);
        Assert.Equal(before, form.SetStates);
        Assert.Null(form.SetStates[^1]);
    }
}
