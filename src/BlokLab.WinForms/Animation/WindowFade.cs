// Przestrzeń nazw animacji.
namespace BlokLab.WinForms.Animation;

/// <summary>Fades windows in and out (UX-008), so that a window does not jump onto the screen; without animations it does nothing.</summary>
// Pojawianie się i znikanie okna (klasa statyczna).
public static class WindowFade
{
    /// <summary>The length of a fade in milliseconds.</summary>
    // Czas trwania.
    public const int Milliseconds = 200;

    /// <summary>
    /// Makes <paramref name="form"/> appear gradually: it starts transparent when it loads and becomes opaque once it is shown.
    /// Call it before the window is shown.
    /// </summary>
    // Okno się pojawia.
    public static void In(Form form, Func<bool>? enabled = null)
    {
        // Okno nie może być null.
        ArgumentNullException.ThrowIfNull(form);
        // Domyślne ustawienie animacji.
        enabled ??= () => AnimationPolicy.Enabled;
        // Przy wczytaniu…
        form.Load += (_, _) =>
        {
            // …gdy włączone…
            if (enabled())
            {
                // …przezroczyste.
                form.Opacity = 0;
            }
        };
        // Po pokazaniu…
        form.Shown += (_, _) =>
        {
            // …przezroczyste…
            if (form.Opacity < 1)
            {
                // …pojawianie.
                Run(form, 0, 1, enabled, onDone: null);
            }
        };
    }

    /// <summary>Makes <paramref name="form"/> transparent gradually and calls <paramref name="onDone"/> afterwards (at once without animations). <paramref name="enabled"/> null means the policy of the program.</summary>
    // Okno znika.
    public static void Out(Form form, Func<bool>? enabled, Action onDone)
    {
        // Okno nie może być null.
        ArgumentNullException.ThrowIfNull(form);
        // Koniec nie może być null.
        ArgumentNullException.ThrowIfNull(onDone);
        // Domyślne ustawienie animacji.
        enabled ??= () => AnimationPolicy.Enabled;
        // Wyłączone albo zamknięte…
        if (!enabled() || form.IsDisposed)
        {
            // …od razu koniec…
            onDone();
            // …koniec.
            return;
        }

        // Znikanie.
        Run(form, form.Opacity, 0, enabled, onDone);
    }

    // Animacja przezroczystości.
    private static void Run(Form form, double from, double to, Func<bool> enabled, Action? onDone)
    {
        // Animacje.
        var animator = new Animator(enabled);
        // Zegar.
        var clock = new AnimationClock(animator);
        // Start: przezroczystość, potem zwolnienie zegara.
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
        // Trwa…
        if (animator.IsBusy)
        {
            // …zegar.
            clock.Run();
        }
    }
}
