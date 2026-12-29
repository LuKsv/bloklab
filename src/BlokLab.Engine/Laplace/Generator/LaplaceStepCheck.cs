// Przestrzeń nazw generatora zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Generator;

/// <summary>The verdict on a typed intermediate result and a Polish message that names the difference, not the next step.</summary>
// Wynik sprawdzenia kroku: werdykt i komunikat.
public sealed record LaplaceStepCheck(LaplaceAnswerVerdict Verdict, string Message)
{
    /// <summary>True when the step is right.</summary>
    // Czy dobrze.
    public bool IsCorrect => Verdict == LaplaceAnswerVerdict.Correct;
}
