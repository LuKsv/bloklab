// Kolekcje niezmienne; potem przestrzeń nazw algebry.
using System.Collections.Immutable;
using BlokLab.Algebra;

// Przestrzeń nazw metody równań.
namespace BlokLab.Engine.Diagrams.Equations;

/// <summary>Solves selected diagram transfers with Cramer's rule.</summary>
// Wzory Cramera: x_k = det(A_k) / det(A); klasa statyczna.
public static class CramerSolver
{
    /// <summary>Calculates the transfer from one input to one output using exact polynomial determinants.</summary>
    /// <param name="diagram">Diagram containing the signal equations.</param>
    /// <param name="inputName">Name of the selected input.</param>
    /// <param name="outputName">Name of the selected output signal.</param>
    /// <returns>The reduced transfer, or <see langword="null"/> when the system is singular.</returns>
    /// <exception cref="ArgumentException">The selected input or output is not part of the equation system.</exception>
    // Transmitancja metodą równań i wzorów Cramera.
    public static RationalFunction? Solve(Diagrams.Diagram diagram, string inputName, string outputName)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Wejście nie może być puste.
        ArgumentException.ThrowIfNullOrWhiteSpace(inputName);
        // Wyjście nie może być puste.
        ArgumentException.ThrowIfNullOrWhiteSpace(outputName);
        // Równania sygnałów.
        SignalEquations equations = SignalEquations.Build(diagram);
        // Układ równań.
        SignalEquationSystem system = SignalEquationSystemBuilder.Build(equations, inputName);
        // Numer niewiadomej wyjścia.
        int outputIndex = system.Unknowns.IndexOf(outputName);
        // Brak…
        if (outputIndex < 0)
        {
            // …błąd programu.
            throw new ArgumentException($"Output signal '{outputName}' does not occur in the equation system.", nameof(outputName));
        }

        // det(A).
        Polynomial denominator = BareissDeterminant.Calculate(system.Matrix);
        // Zero…
        if (denominator.IsZero)
        {
            // …osobliwy.
            return null;
        }

        // Macierz A_k.
        ImmutableArray<ImmutableArray<Polynomial>>.Builder numeratorMatrix = ImmutableArray.CreateBuilder<ImmutableArray<Polynomial>>(system.Matrix.Length);
        // Dla każdego wiersza…
        for (int row = 0; row < system.Matrix.Length; row++)
        {
            // …wiersz…
            ImmutableArray<Polynomial>.Builder matrixRow = ImmutableArray.CreateBuilder<Polynomial>(system.Matrix.Length);
            // …dla każdej kolumny…
            for (int column = 0; column < system.Matrix.Length; column++)
            {
                // …kolumna wyjścia zastąpiona wektorem b.
                matrixRow.Add(column == outputIndex ? system.InputVector[row] : system.Matrix[row][column]);
            }

            // …dodajemy.
            numeratorMatrix.Add(matrixRow.ToImmutable());
        }

        // det(A_k).
        Polynomial numerator = BareissDeterminant.Calculate(numeratorMatrix.ToImmutable());
        // Wynik.
        return new RationalFunction(numerator, denominator);
    }
}
