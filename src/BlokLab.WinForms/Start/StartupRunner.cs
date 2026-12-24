// Biblioteka kolejek współbieżnych.
using System.Collections.Concurrent;

// Przestrzeń nazw ekranu startowego.
namespace BlokLab.WinForms.Start;

/// <summary>Runs a <see cref="StartupLoader"/> on a background thread while the splash screen stays alive and shows the progress.</summary>
// Uruchamia wczytywanie w tle i odświeża ekran startowy (klasa statyczna).
public static class StartupRunner
{
    /// <summary>Runs <paramref name="loader"/> and updates <paramref name="splash"/> from the user interface thread; returns when all stages are done.</summary>
    // Uruchamia; zwraca czasy.
    public static IReadOnlyList<StartupStageResult> Run(StartupLoader loader, SplashForm splash)
    {
        // Wczytywanie nie może być null.
        ArgumentNullException.ThrowIfNull(loader);
        // Ekran nie może być null.
        ArgumentNullException.ThrowIfNull(splash);
        // Kolejka postępu.
        ConcurrentQueue<(double Fraction, string Status)> updates = new();
        // Praca w tle.
        Task<IReadOnlyList<StartupStageResult>> work = Task.Run(() => loader.Run((fraction, status) => updates.Enqueue((fraction, status))));
        // Póki praca trwa albo są zgłoszenia…
        while (!work.IsCompleted || !updates.IsEmpty)
        {
            // …dla każdego zgłoszenia…
            while (updates.TryDequeue(out (double Fraction, string Status) update))
            {
                // …postęp na ekranie…
                splash.Report(update.Fraction, update.Status);
            }

            // …komunikaty okien…
            Application.DoEvents();
            // …krótka przerwa.
            Thread.Sleep(5);
        }

        // Wyniki.
        return work.Result;
    }
}
