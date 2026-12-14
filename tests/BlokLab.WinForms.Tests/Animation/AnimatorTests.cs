using BlokLab.WinForms.Animation;

namespace BlokLab.WinForms.Tests.Animation;

public class AnimatorTests
{
    private static TimeSpan Ms(double ms) => TimeSpan.FromMilliseconds(ms);

    [Fact]
    public void Frames_GoFromZeroToOneInOrder_AndEndExactlyOnOne()
    {
        var animator = new Animator(() => true);
        List<double> frames = [];
        int completed = 0;

        animator.Start(100, Easing.Linear, frames.Add, () => completed++);
        for (int i = 0; i < 4; i++)
        {
            animator.Advance(Ms(30));
        }

        Assert.Equal(0, frames[0]);
        Assert.Equal(1, frames[^1]);
        Assert.Equal(frames.Order(), frames);
        Assert.Equal(5, frames.Count);
        Assert.Equal(0.3, frames[1], 3);
        Assert.Equal(1, completed);
        Assert.False(animator.IsBusy);
    }

    [Fact]
    public void Duration_IsRespected_NoFrameAfterTheEnd()
    {
        var animator = new Animator(() => true);
        int frames = 0;
        animator.Start(50, Easing.Linear, _ => frames++);

        animator.Advance(Ms(49));
        Assert.True(animator.IsBusy);
        animator.Advance(Ms(1));
        Assert.False(animator.IsBusy);
        int after = frames;
        animator.Advance(Ms(100));

        Assert.Equal(after, frames);
    }

    [Fact]
    public void Cancel_StopsFramesAndSkipsTheCompletion()
    {
        var animator = new Animator(() => true);
        int frames = 0;
        int completed = 0;
        AnimationHandle handle = animator.Start(100, Easing.EaseOut, _ => frames++, () => completed++);
        animator.Advance(Ms(20));
        int seen = frames;

        handle.Cancel();
        animator.Advance(Ms(200));

        Assert.False(handle.IsRunning);
        Assert.Equal(seen, frames);
        Assert.Equal(0, completed);
        Assert.False(animator.IsBusy);
    }

    [Fact]
    public void CancelAll_StopsEveryAnimation()
    {
        var animator = new Animator(() => true);
        AnimationHandle first = animator.Start(100, Easing.Linear, _ => { });
        AnimationHandle second = animator.Start(100, Easing.Linear, _ => { });

        animator.CancelAll();

        Assert.False(first.IsRunning);
        Assert.False(second.IsRunning);
        Assert.False(animator.IsBusy);
    }

    [Fact]
    public void TwoAnimations_RunTogetherAndEndInOrderOfTheirLength()
    {
        var animator = new Animator(() => true);
        List<string> ended = [];
        animator.Start(100, Easing.Linear, _ => { }, () => ended.Add("long"));
        animator.Start(40, Easing.Linear, _ => { }, () => ended.Add("short"));

        animator.Advance(Ms(50));
        animator.Advance(Ms(60));

        Assert.Equal(["short", "long"], ended);
    }

    [Fact]
    public void Disabled_EndsAtOnceWithTheFinalFrame()
    {
        var animator = new Animator(() => false);
        List<double> frames = [];
        int completed = 0;

        AnimationHandle handle = animator.Start(300, Easing.EaseInOut, frames.Add, () => completed++);

        Assert.Equal([1.0], frames);
        Assert.Equal(1, completed);
        Assert.False(handle.IsRunning);
        Assert.False(animator.IsBusy);
    }

    [Fact]
    public void ZeroDuration_EndsAtOnce()
    {
        var animator = new Animator(() => true);
        List<double> frames = [];

        animator.Start(0, Easing.Linear, frames.Add);

        Assert.Equal([1.0], frames);
    }

    [Fact]
    public void ACallbackMayStartTheNextAnimation()
    {
        var animator = new Animator(() => true);
        bool second = false;
        animator.Start(10, Easing.Linear, _ => { }, () => animator.Start(10, Easing.Linear, _ => { }, () => second = true));

        animator.Advance(Ms(10));
        animator.Advance(Ms(10));

        Assert.True(second);
    }

    [Theory]
    [InlineData(Easing.Linear)]
    [InlineData(Easing.EaseOut)]
    [InlineData(Easing.EaseInOut)]
    public void Curves_StartAtZero_EndAtOne_AndNeverGoBack(Easing easing)
    {
        Assert.Equal(0, EasingCurves.Apply(easing, 0));
        Assert.Equal(1, EasingCurves.Apply(easing, 1), 10);
        Assert.Equal(0, EasingCurves.Apply(easing, -3));
        Assert.Equal(1, EasingCurves.Apply(easing, 7), 10);
        double previous = 0;
        for (int i = 1; i <= 100; i++)
        {
            double value = EasingCurves.Apply(easing, i / 100.0);
            Assert.True(value >= previous);
            previous = value;
        }
    }

    [Fact]
    public void EaseOut_IsFasterAtTheStart_EaseInOut_IsSymmetric()
    {
        Assert.True(EasingCurves.Apply(Easing.EaseOut, 0.25) > 0.25);
        Assert.Equal(0.5, EasingCurves.Apply(Easing.EaseInOut, 0.5), 10);
        Assert.Equal(1 - EasingCurves.Apply(Easing.EaseInOut, 0.2), EasingCurves.Apply(Easing.EaseInOut, 0.8), 10);
    }

    [Fact]
    public void Policy_NeedsBothTheProgramAndWindows()
    {
        bool before = AnimationPolicy.ProgramEnabled;
        try
        {
            AnimationPolicy.ProgramEnabled = false;
            Assert.False(AnimationPolicy.Enabled);
            Assert.False(Animator.Shared.IsBusy);
            AnimationPolicy.ProgramEnabled = true;
            Assert.Equal(AnimationPolicy.SystemEnabled, AnimationPolicy.Enabled);
        }
        finally
        {
            AnimationPolicy.ProgramEnabled = before;
        }
    }

    [Fact]
    public void SharedAnimator_DoesNotAnimateWhenTheProgramSettingIsOff()
    {
        bool before = AnimationPolicy.ProgramEnabled;
        try
        {
            AnimationPolicy.ProgramEnabled = false;
            List<double> frames = [];

            Animator.Shared.Start(500, Easing.EaseOut, frames.Add);

            Assert.Equal([1.0], frames);
        }
        finally
        {
            AnimationPolicy.ProgramEnabled = before;
        }
    }

    [Fact]
    public void MainForm_RemembersTheAnimationSetting()
    {
        bool before = AnimationPolicy.ProgramEnabled;
        try
        {
            using MainForm first = new(() => false);
            first.Animations = false;
            BlokLab.WinForms.Settings.WindowSettings saved = first.CurrentSettings();

            AnimationPolicy.ProgramEnabled = true;
            using MainForm second = new(() => false);
            second.Restore(saved);

            Assert.False(saved.Animations);
            Assert.False(AnimationPolicy.ProgramEnabled);
        }
        finally
        {
            AnimationPolicy.ProgramEnabled = before;
        }
    }

    [Fact]
    public void Clock_StopsByItselfWhenTheAnimationsEnd()
    {
        var animator = new Animator(() => true);
        using var clock = new AnimationClock(animator);
        animator.Start(1, Easing.Linear, _ => { });

        clock.Run();
        Assert.True(clock.IsRunning);
        Thread.Sleep(5);
        clock.Tick();

        Assert.False(animator.IsBusy);
        Assert.False(clock.IsRunning);
    }
}
