using System.Collections.Immutable;
using BlokLab.Algebra;

namespace BlokLab.Engine.Diagrams.Equations;

/// <summary>Linear polynomial system for a selected diagram input.</summary>
public sealed record SignalEquationSystem
{
    /// <summary>Signal names in the row and column order.</summary>
    public ImmutableArray<string> Unknowns { get; }

    /// <summary>Coefficient matrix M in M·x = b·u.</summary>
    public ImmutableArray<ImmutableArray<Polynomial>> Matrix { get; }

    /// <summary>Input coefficient vector b for <see cref="InputName"/>.</summary>
    public ImmutableArray<Polynomial> InputVector { get; }

    /// <summary>Name of the selected diagram input.</summary>
    public string InputName { get; }

    internal SignalEquationSystem(
        ImmutableArray<string> unknowns,
        ImmutableArray<ImmutableArray<Polynomial>> matrix,
        ImmutableArray<Polynomial> inputVector,
        string inputName)
    {
        Unknowns = unknowns;
        Matrix = matrix;
        InputVector = inputVector;
        InputName = inputName;
    }
}
