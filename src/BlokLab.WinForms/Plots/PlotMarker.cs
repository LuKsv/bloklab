// Biblioteka liczb zespolonych.
using System.Numerics;

// Przestrzeń nazw wykresów.
namespace BlokLab.WinForms.Plots;

/// <summary>A pole or a zero on the map of the s plane: the value, which kind it is and how many times it repeats.</summary>
// Rekord znacznika: biegun albo zero z krotnością.
public sealed record PlotMarker(Complex Value, bool IsPole, int Multiplicity);
