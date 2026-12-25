// Przestrzeń nazw sprawdzania rozwiązań.
namespace BlokLab.Engine.Diagrams.Checking;

/// <summary>The verdict on a final answer, with a hint when it is wrong.</summary>
/// <param name="Verdict">Correct, wrong or unreadable.</param>
/// <param name="Mistake">The recognised mistake, <see cref="AnswerMistake.None"/> when there is none.</param>
/// <param name="Message">Short Polish statement of the verdict.</param>
/// <param name="Hint">Polish hint, or null.</param>
/// <param name="NumeratorMatches">Whether the numerator of the answer equals the correct one (null when the answer is correct or unreadable).</param>
/// <param name="DenominatorMatches">Whether the denominator of the answer equals the correct one (null when the answer is correct or unreadable).</param>
// Wynik sprawdzenia odpowiedzi: ocena, błąd, komunikat, podpowiedź, licznik i mianownik.
public sealed record AnswerCheck(
    AnswerVerdict Verdict,
    AnswerMistake Mistake,
    string Message,
    string? Hint,
    bool? NumeratorMatches,
    bool? DenominatorMatches)
{
    /// <summary>Whether the answer is correct.</summary>
    // Czy dobra.
    public bool IsCorrect => Verdict == AnswerVerdict.Correct;
}
