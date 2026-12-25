// Przestrzeń nazw diagnostyki.
namespace BlokLab.WinForms.Diagnostics;

/// <summary>The text of the „Coś poszło nie tak” window: what happened and what to do, in Polish and without technical words (docs/UX.md §7).</summary>
// Komunikaty błędów po polsku (klasa statyczna).
public static class ErrorMessages
{
    /// <summary>What happened, for the kind of <paramref name="error"/>.</summary>
    // Opis błędu.
    public static string Describe(Exception error)
    {
        // Błąd nie może być null.
        ArgumentNullException.ThrowIfNull(error);
        // Według rodzaju.
        return error switch
        {
            // Pamięć.
            OutOfMemoryException => Ui.ErrorMemory,
            // Dostęp.
            UnauthorizedAccessException => Ui.ErrorAccess,
            // Plik.
            IOException => Ui.ErrorFile,
            // Inne.
            _ => Ui.ErrorGeneral,
        };
    }

    /// <summary>The line about the log file: where the description was saved, or that it could not be.</summary>
    // Informacja o dzienniku.
    public static string About(string? logFile) => logFile is null
        ? Ui.ErrorLogFailed
        : string.Format(System.Globalization.CultureInfo.CurrentCulture, Ui.ErrorLogSaved, logFile);
}
