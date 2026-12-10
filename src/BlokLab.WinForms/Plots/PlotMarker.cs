using System.Numerics;

namespace BlokLab.WinForms.Plots;

/// <summary>A pole or a zero on the map of the s plane: the value, which kind it is and how many times it repeats.</summary>
public sealed record PlotMarker(Complex Value, bool IsPole, int Multiplicity);
