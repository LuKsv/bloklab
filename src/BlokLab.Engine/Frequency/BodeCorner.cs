// Biblioteka niezmiennych tablic.
using System.Collections.Immutable;

// Przestrzeń nazw charakterystyk częstotliwościowych.
namespace BlokLab.Engine.Frequency;

/// <summary>A corner (breakpoint) of the asymptotic magnitude: the frequency, the terms that bend there, the slope after it and the value of the asymptote.</summary>
/// <param name="Frequency">The corner frequency in rad/s.</param>
/// <param name="Terms">The factors with this corner frequency.</param>
/// <param name="SlopeBefore">The slope just below the corner, in units of 20 dB per decade.</param>
/// <param name="SlopeAfter">The slope just above the corner, in units of 20 dB per decade.</param>
/// <param name="MagnitudeDb">The value of the asymptote at the corner in dB.</param>
// Załamanie asymptoty: częstotliwość, człony, nachylenia i wartość.
public sealed record BodeCorner(double Frequency, ImmutableArray<BodeTerm> Terms, int SlopeBefore, int SlopeAfter, double MagnitudeDb);
