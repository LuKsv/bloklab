namespace BlokLab.WinForms.Diagnostics;

/// <summary>
/// Catches the errors nobody handled (UX-010): writes them to the log and shows the „Coś poszło nie tak” window,
/// so that the program never vanishes without a word.
/// </summary>
public sealed class ErrorHandler
{
    private readonly ErrorLog _log;
    private readonly Func<Exception, string?, ErrorChoice> _present;

    /// <summary>A handler that writes to <paramref name="log"/> and asks the user with <paramref name="present"/> (the window of the program by default).</summary>
    public ErrorHandler(ErrorLog log, Func<Exception, string?, ErrorChoice>? present = null)
    {
        ArgumentNullException.ThrowIfNull(log);
        _log = log;
        _present = present ?? ShowWindow;
    }

    /// <summary>Writes <paramref name="error"/> to the log and shows it; returns what the user chose.</summary>
    public ErrorChoice Handle(Exception error)
    {
        ArgumentNullException.ThrowIfNull(error);
        string? file = _log.Write(error);
        try
        {
            return _present(error, file);
        }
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
    public void Install()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            if (Handle(e.Exception) == ErrorChoice.Exit)
            {
                Application.Exit();
            }
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception error)
            {
                _ = Handle(error);
            }
        };
    }

    private static ErrorChoice ShowWindow(Exception error, string? file)
    {
        using var window = new ErrorForm(error, file);
        _ = window.ShowDialog();
        return window.Choice;
    }
}
