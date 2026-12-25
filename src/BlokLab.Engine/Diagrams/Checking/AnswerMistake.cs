// Przestrzeń nazw sprawdzania rozwiązań.
namespace BlokLab.Engine.Diagrams.Checking;

/// <summary>The typical mistake behind a wrong final answer (docs/MATH.md §10, points 3, 5 and 6).</summary>
// Wyliczenie: rodzaj błędu w odpowiedzi.
public enum AnswerMistake
{
    /// <summary>No mistake recognised (the answer is correct or unreadable).</summary>
    // Brak błędu.
    None,

    /// <summary>The products of non-touching loops are missing in Δ.</summary>
    // Pominięte pętle nie stykające się.
    MissingNonTouchingLoops,

    /// <summary>Δk = 1 was taken for a path that does not touch every loop.</summary>
    // Zły dopełniacz ścieżki.
    WrongPathCofactor,

    /// <summary>The sign of the feedback is wrong (for example <c>G/(1 − GH)</c> instead of <c>G/(1 + GH)</c>).</summary>
    // Zły znak sprzężenia.
    WrongFeedbackSign,

    /// <summary>The answer is wrong, but none of the known mistakes explains it.</summary>
    // Nieznany błąd.
    Unknown,
}
