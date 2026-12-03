using System.Collections.Immutable;
using BlokLab.Algebra;

namespace BlokLab.Engine.Diagrams.Equations;

/// <summary>Solves selected diagram transfers with Cramer's rule.</summary>
public static class CramerSolver
{
    /// <summary>Calculates the transfer from one input to one output using exact polynomial determinants.</summary>
    /// <param name="diagram">Diagram containing the signal equations.</param>
    /// <param name="inputName">Name of the selected input.</param>
    /// <param name="outputName">Name of the selected output signal.</param>
    /// <returns>The reduced transfer, or <see langword="null"/> when the system is singular.</returns>
    /// <exception cref="ArgumentException">The selected input or output is not part of the equation system.</exception>
    public static RationalFunction? Solve(Diagrams.Diagram diagram, string inputName, string outputName)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentException.ThrowIfNullOrWhiteSpace(inputName);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputName);
        SignalEquations equations = SignalEquations.Build(diagram);
        SignalEquationSystem system = SignalEquationSystemBuilder.Build(equations, inputName);
        int outputIndex = system.Unknowns.IndexOf(outputName);
        if (outputIndex < 0)
        {
            throw new ArgumentException($"Output signal '{outputName}' does not occur in the equation system.", nameof(outputName));
        }

        Polynomial denominator = BareissDeterminant.Calculate(system.Matrix);
        if (denominator.IsZero)
        {
            return null;
        }

        ImmutableArray<ImmutableArray<Polynomial>>.Builder numeratorMatrix = ImmutableArray.CreateBuilder<ImmutableArray<Polynomial>>(system.Matrix.Length);
        for (int row = 0; row < system.Matrix.Length; row++)
        {
            ImmutableArray<Polynomial>.Builder matrixRow = ImmutableArray.CreateBuilder<Polynomial>(system.Matrix.Length);
            for (int column = 0; column < system.Matrix.Length; column++)
            {
                matrixRow.Add(column == outputIndex ? system.InputVector[row] : system.Matrix[row][column]);
            }

            numeratorMatrix.Add(matrixRow.ToImmutable());
        }

        Polynomial numerator = BareissDeterminant.Calculate(numeratorMatrix.ToImmutable());
        return new RationalFunction(numerator, denominator);
    }
}
