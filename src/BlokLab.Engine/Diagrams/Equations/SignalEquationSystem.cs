// Kolekcje niezmienne; potem przestrzeń nazw algebry.
using System.Collections.Immutable;
using BlokLab.Algebra;

// Przestrzeń nazw metody równań.
namespace BlokLab.Engine.Diagrams.Equations;

/// <summary>Linear polynomial system for a selected diagram input.</summary>
// Układ równań A·x = b·U.
public sealed record SignalEquationSystem
{
    /// <summary>Signal names in the row and column order.</summary>
    // Niewiadome.
    public ImmutableArray<string> Unknowns { get; }

    /// <summary>Coefficient matrix M in M·x = b·u.</summary>
    // Macierz A.
    public ImmutableArray<ImmutableArray<Polynomial>> Matrix { get; }

    /// <summary>Input coefficient vector b for <see cref="InputName"/>.</summary>
    // Wektor b.
    public ImmutableArray<Polynomial> InputVector { get; }

    /// <summary>Name of the selected diagram input.</summary>
    // Nazwa wejścia.
    public string InputName { get; }

    // Konstruktor.
    internal SignalEquationSystem(
        ImmutableArray<string> unknowns,
        ImmutableArray<ImmutableArray<Polynomial>> matrix,
        ImmutableArray<Polynomial> inputVector,
        string inputName)
    {
        // Niewiadome.
        Unknowns = unknowns;
        // Macierz.
        Matrix = matrix;
        // Wektor.
        InputVector = inputVector;
        // Wejście.
        InputName = inputName;
    }
}
