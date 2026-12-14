namespace BlokLab.WinForms.Diagnostics;

/// <summary>The text of the „Coś poszło nie tak” window: what happened and what to do, in Polish and without technical words (docs/UX.md §7).</summary>
public static class ErrorMessages
{
    /// <summary>What happened, for the kind of <paramref name="error"/>.</summary>
    public static string Describe(Exception error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return error switch
        {
            OutOfMemoryException => Ui.ErrorMemory,
            UnauthorizedAccessException => Ui.ErrorAccess,
            IOException => Ui.ErrorFile,
            _ => Ui.ErrorGeneral,
        };
    }

    /// <summary>The line about the log file: where the description was saved, or that it could not be.</summary>
    public static string About(string? logFile) => logFile is null
        ? Ui.ErrorLogFailed
        : string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.ErrorLogSaved, logFile);
}
