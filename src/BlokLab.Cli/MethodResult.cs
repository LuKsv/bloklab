// Biblioteki: funkcje wymierne i rozwiązania.
using BlokLab.Algebra;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw narzędzia konsolowego.
namespace BlokLab.Cli;

/// <summary>One transfer computed by a single method.</summary>
/// <param name="Symbolic">Transfer with blocks as symbols, or null when the system is singular.</param>
/// <param name="Substituted">Transfer after substituting block and parameter values.</param>
/// <param name="Message">Explanation for a singular system or a missing path.</param>
/// <param name="Explanation">Step-by-step description of the method.</param>
// Wynik metody: transmitancja ogólna, po podstawieniu, komunikat i opis.
internal sealed record MethodResult(RationalFunction? Symbolic, RationalFunction? Substituted, string? Message, Solution Explanation);
