// Błąd zapisu z pozycją.
using BlokLab.Algebra.Parsing;

// Przestrzeń nazw zapisu zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Notation;

/// <summary>
/// What <see cref="TaskClassifier"/> recognized in a typed task: one kind, several candidates for the window to ask about,
/// or none with a Polish message.
/// </summary>
/// <param name="Candidates">The kinds the text can be, the most likely first; empty when the text is not a task.</param>
/// <param name="Error">Why nothing was recognized (Polish message with the place of the problem), or null.</param>
// Wynik rozpoznania rodzaju zadania.
public sealed record TaskClassification(IReadOnlyList<LaplaceTaskKind> Candidates, ParseError? Error = null)
{
    /// <summary>The Polish message of <see cref="Error"/>, or null.</summary>
    // Komunikat błędu albo null.
    public string? Message => Error?.Message;

    /// <summary>The kind, when exactly one fits; null when there are several or none.</summary>
    // Rodzaj, gdy jest dokładnie jeden.
    public LaplaceTaskKind? Kind => Candidates.Count == 1 ? Candidates[0] : null;

    /// <summary>True when several kinds fit and the user has to choose.</summary>
    // Czy trzeba zapytać użytkownika.
    public bool IsAmbiguous => Candidates.Count > 1;

    /// <summary>True when at least one kind fits.</summary>
    // Czy coś rozpoznano.
    public bool IsRecognized => Candidates.Count > 0;
}
