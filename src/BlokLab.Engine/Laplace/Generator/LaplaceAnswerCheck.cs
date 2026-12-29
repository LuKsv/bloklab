// Biblioteka kolekcji niezmiennych; potem typowe błędy.
using System.Collections.Immutable;
using BlokLab.Engine.Laplace.Mistakes;

// Przestrzeń nazw generatora zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Generator;

/// <summary>The result of checking an answer: the verdict, a Polish message and the recognised mistakes (LRR-021).</summary>
// Wynik sprawdzenia: werdykt, komunikat i rozpoznane błędy.
public sealed record LaplaceAnswerCheck(LaplaceAnswerVerdict Verdict, string Message, ImmutableArray<Mistake> Mistakes)
{
    /// <summary>True when the answer is right.</summary>
    // Czy poprawny.
    public bool IsCorrect => Verdict == LaplaceAnswerVerdict.Correct;
}
