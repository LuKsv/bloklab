// Przestrzeń nazw diagnostyki.
namespace BlokLab.WinForms.Diagnostics;

/// <summary>
/// Catches the errors nobody handled (UX-010): writes them to the log and shows the „Coś poszło nie tak” window,
/// so that the program never vanishes without a word.
/// </summary>
// Obsługa nieprzewidzianych błędów (dziennik i okno).
public sealed class ErrorHandler
{
    // Dziennik.
    private readonly ErrorLog _log;
    // Pokazanie błędu.
    private readonly Func<Exception, string?, ErrorChoice> _present;

    /// <summary>A handler that writes to <paramref name="log"/> and asks the user with <paramref name="present"/> (the window of the program by default).</summary>
    // Konstruktor.
    public ErrorHandler(ErrorLog log, Func<Exception, string?, ErrorChoice>? present = null)
    {
        // Dziennik nie może być null.
        ArgumentNullException.ThrowIfNull(log);
        // Dziennik.
        _log = log;
        // Pokazanie (domyślnie okno).
        _present = present ?? ShowWindow;
    }

    /// <summary>Writes <paramref name="error"/> to the log and shows it; returns what the user chose.</summary>
    // Obsługuje błąd.
    public ErrorChoice Handle(Exception error)
    {
        // Błąd nie może być null.
        ArgumentNullException.ThrowIfNull(error);
        // Zapis w dzienniku.
        string? file = _log.Write(error);
        // Próbujemy…
        try
        {
            // …pokazać.
            return _present(error, file);
        }
        // Błąd przy pokazaniu…
        catch (Exception)
        {
            // Showing the problem must not cause another one.
            return ErrorChoice.Exit;
        }
    }

    /// <summary>
    /// Takes over the errors of the user interface thread and of the other threads. Call it first thing in <c>Main</c>,
    /// before any window exists.
    /// </summary>
    // Włącza obsługę w programie.
    public void Install()
    {
        // Błędy okien przechwytywane.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        // Błąd w wątku okien…
        Application.ThreadException += (_, e) =>
        {
            // …wybrano koniec…
            if (Handle(e.Exception) == ErrorChoice.Exit)
            {
                // …kończymy.
                Application.Exit();
            }
        };
        // Błąd w innym wątku…
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            // …to wyjątek…
            if (e.ExceptionObject is Exception error)
            {
                // …obsługujemy.
                _ = Handle(error);
            }
        };
    }

    // Pokazuje okno błędu.
    private static ErrorChoice ShowWindow(Exception error, string? file)
    {
        // Okno.
        using var window = new ErrorForm(error, file);
        // Modalnie.
        _ = window.ShowDialog();
        // Wybór.
        return window.Choice;
    }
}
