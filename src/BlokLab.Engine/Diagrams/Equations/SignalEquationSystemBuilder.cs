using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Diagrams.Equations;

/// <summary>Builds a polynomial matrix from signal equations for one selected input.</summary>
public static class SignalEquationSystemBuilder
{
    /// <summary>Builds M and b for the selected input in M·x = b·u.</summary>
    /// <param name="equations">Signal equations defining the unknown signals.</param>
    /// <param name="inputName">Name of the input to retain; all other external inputs are set to zero.</param>
    /// <returns>The matrix, input vector, and unknown ordering.</returns>
    /// <exception cref="ArgumentException">The equations are empty or the input name is invalid.</exception>
    public static SignalEquationSystem Build(SignalEquations equations, string inputName)
    {
        ArgumentNullException.ThrowIfNull(equations);
        ArgumentException.ThrowIfNullOrWhiteSpace(inputName);
        if (equations.Equations.IsDefaultOrEmpty)
        {
            throw new ArgumentException("At least one signal equation is required.", nameof(equations));
        }

        ImmutableArray<SignalEquation> rows = equations.Equations;
        string[] unknowns = rows.Select(row => row.Name).ToArray();
        Dictionary<string, int> unknownIndices = new(StringComparer.Ordinal);
        for (int i = 0; i < unknowns.Length; i++)
        {
            if (!unknownIndices.TryAdd(unknowns[i], i))
            {
                throw new ArgumentException($"Signal name '{unknowns[i]}' occurs more than once.", nameof(equations));
            }
        }

        ImmutableArray<ImmutableArray<Polynomial>>.Builder matrix = ImmutableArray.CreateBuilder<ImmutableArray<Polynomial>>(rows.Length);
        ImmutableArray<Polynomial>.Builder inputVector = ImmutableArray.CreateBuilder<Polynomial>(rows.Length);
        for (int rowIndex = 0; rowIndex < rows.Length; rowIndex++)
        {
            Polynomial[] coefficients = Enumerable.Repeat(Polynomial.Zero, rows.Length).ToArray();
            coefficients[rowIndex] = Polynomial.One;
            Polynomial inputCoefficient = Polynomial.Zero;

            foreach (SignalTerm term in rows[rowIndex].Terms)
            {
                Polynomial gain = Polynomial.FromTerms([(term.Gain, BigRational.One)]);
                Polynomial signedGain = term.Sign == Sign.Plus ? gain : -gain;
                if (unknownIndices.TryGetValue(term.SourceName, out int columnIndex))
                {
                    coefficients[columnIndex] -= signedGain;
                }
                else if (term.SourceName == inputName)
                {
                    inputCoefficient += signedGain;
                }
            }

            matrix.Add([.. coefficients]);
            inputVector.Add(inputCoefficient);
        }

        return new SignalEquationSystem([.. unknowns], matrix.ToImmutable(), inputVector.ToImmutable(), inputName);
    }
}
