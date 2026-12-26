using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>The task field with a live preview (LDZ-004): the preview waits 150 ms after the last key, counted by an injected timer.</summary>
public sealed class LaplacePreviewDelayTests
{
    private sealed class ManualTimer : IUiTimer
    {
        public int Interval { get; set; }

        public bool Enabled { get; private set; }

        public int Starts { get; private set; }

        public event EventHandler? Tick;

        public void Start()
        {
            Enabled = true;
            Starts++;
        }

        public void Stop() => Enabled = false;

        public void Fire()
        {
            if (Enabled)
            {
                Tick?.Invoke(this, EventArgs.Empty);
            }
        }

        public void Dispose() => Enabled = false;
    }

    private static void Type(LaplaceForm form, string text)
    {
        foreach (char key in text)
        {
            form.EquationBox.PressChar(key);
        }
    }

    [Fact]
    public void TheRefresh_RunsOnce_AfterTheLastRequest()
    {
        var timer = new ManualTimer();
        int runs = 0;
        using var refresh = new DelayedRefresh(150, () => runs++, timer);

        refresh.Request();
        refresh.Request();
        refresh.Request();

        Assert.Equal(150, timer.Interval);
        Assert.Equal(3, timer.Starts);
        Assert.True(refresh.Pending);
        Assert.Equal(0, runs);
        timer.Fire();
        timer.Fire();
        Assert.Equal(1, runs);
        Assert.False(refresh.Pending);
        refresh.Flush();
        Assert.Equal(1, runs);
    }

    [Fact]
    public void TypedKeys_WaitForThePause_ThenTheEquationIsPreviewed()
    {
        var timer = new ManualTimer();
        using LaplaceForm form = new(Theme.Light, null, timer);

        Type(form, "y''+4y'+13y=0");

        Assert.Equal(LaplaceForm.PreviewDelayMilliseconds, timer.Interval);
        Assert.True(form.PreviewPending);
        Assert.Equal("", form.Variables);
        timer.Fire();
        Assert.False(form.PreviewPending);
        Assert.NotEqual("", form.Variables);
        Assert.Equal("", form.Problem);
    }

    [Fact]
    public void AMistake_GivesThePolishMessage_AndTheWavyLine()
    {
        var timer = new ManualTimer();
        using LaplaceForm form = new(Theme.Light, null, timer);

        Type(form, "x'+x=)");
        timer.Fire();

        Assert.NotEqual("", form.Problem);
        Assert.DoesNotContain("exception", form.Problem, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(form.EquationBox.ErrorPlace);
    }

    [Fact]
    public void Solving_RightAfterTyping_UsesTheLastKeys()
    {
        var timer = new ManualTimer();
        using LaplaceForm form = new(Theme.Light, null, timer);

        Type(form, "x'+x=0");
        form.EquationBox.PressKey(Keys.Control | Keys.Enter);

        Assert.False(form.PreviewPending);
        Assert.NotNull(form.LastSolution);
    }

    [Fact]
    public void AChangeNotFromTheKeyboard_IsPreviewedAtOnce()
    {
        var timer = new ManualTimer();
        using LaplaceForm form = new(Theme.Light, null, timer);

        form.EquationBox.Text = "x'+x=0";

        Assert.False(form.PreviewPending);
        Assert.NotEqual("", form.Variables);
    }
}
