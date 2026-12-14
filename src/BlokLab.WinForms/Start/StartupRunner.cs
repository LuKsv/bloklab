using System.Collections.Concurrent;

namespace BlokLab.WinForms.Start;

/// <summary>Runs a <see cref="StartupLoader"/> on a background thread while the splash screen stays alive and shows the progress.</summary>
public static class StartupRunner
{
    /// <summary>Runs <paramref name="loader"/> and updates <paramref name="splash"/> from the user interface thread; returns when all stages are done.</summary>
    public static IReadOnlyList<StartupStageResult> Run(StartupLoader loader, SplashForm splash)
    {
        ArgumentNullException.ThrowIfNull(loader);
        ArgumentNullException.ThrowIfNull(splash);
        ConcurrentQueue<(double Fraction, string Status)> updates = new();
        Task<IReadOnlyList<StartupStageResult>> work = Task.Run(() => loader.Run((fraction, status) => updates.Enqueue((fraction, status))));
        while (!work.IsCompleted || !updates.IsEmpty)
        {
            while (updates.TryDequeue(out (double Fraction, string Status) update))
            {
                splash.Report(update.Fraction, update.Status);
            }

            Application.DoEvents();
            Thread.Sleep(5);
        }

        return work.Result;
    }
}
