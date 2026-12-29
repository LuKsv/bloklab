// Przestrzeń nazw generatora zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Generator;

/// <summary>The level of a generated task (LWZ-007).</summary>
// Poziom trudności zadania z generatora.
public enum LaplaceTaskLevel
{
    /// <summary>Simple real poles; an equation of order 1 or 2 with distinct real roots.</summary>
    // Łatwy: bieguny pojedyncze.
    Easy,

    /// <summary>A multiple pole; an equation of order 2 with a double root.</summary>
    // Średni: bieguny wielokrotne, rząd 2.
    Medium,

    /// <summary>Complex poles, an input on the right side or a delay.</summary>
    // Trudny: bieguny zespolone, wymuszenie, opóźnienie.
    Hard,
}
