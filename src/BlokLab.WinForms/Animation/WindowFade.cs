namespace BlokLab.WinForms.Animation;

/// <summary>Fades windows in and out (UX-008), so that a window does not jump onto the screen; without animations it does nothing.</summary>
public static class WindowFade
{
    /// <summary>The length of a fade in milliseconds.</summary>
    public const int Milliseconds = 200;

    /// <summary>
    /// Makes <paramref name="form"/> appear gradually: it starts transparent when it loads and becomes opaque once it is shown.
    /// Call it before the window is shown.
    /// </summary>
    public static void In(Form form, Func<bool>? enabled = null)
    {
        ArgumentNullException.ThrowIfNull(form);
        enabled ??= () => AnimationPolicy.Enabled;
        form.Load += (_, _) =>
        {
            if (enabled())
            {
                form.Opacity = 0;
            }
        };
        form.Shown += (_, _) =>
        {
            if (form.Opacity < 1)
            {
                Run(form, 0, 1, enabled, onDone: null);
            }
        };
    }

    /// <summary>Makes <paramref name="form"/> transparent gradually and calls <paramref name="onDone"/> afterwards (at once without animations). <paramref name="enabled"/> null means the policy of the program.</summary>
    public static void Out(Form form, Func<bool>? enabled, Action onDone)
    {
        ArgumentNullException.ThrowIfNull(form);
        ArgumentNullException.ThrowIfNull(onDone);
        enabled ??= () => AnimationPolicy.Enabled;
        if (!enabled() || form.IsDisposed)
        {
            onDone();
            return;
        }

        Run(form, form.Opacity, 0, enabled, onDone);
    }

    private static void Run(Form form, double from, double to, Func<bool> enabled, Action? onDone)
    {
        var animator = new Animator(enabled);
        var clock = new AnimationClock(animator);
        animator.Start(
            Milliseconds,
            Easing.EaseOut,
            t =>
            {
                if (!form.IsDisposed)
                {
                    form.Opacity = from + ((to - from) * t);
                }
            },
            () =>
            {
                clock.Dispose();
                onDone?.Invoke();
            });
        if (animator.IsBusy)
        {
            clock.Run();
        }
    }
}
