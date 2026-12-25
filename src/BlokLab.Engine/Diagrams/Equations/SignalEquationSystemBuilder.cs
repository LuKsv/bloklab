// Kolekcje niezmienne; potem przestrzenie nazw algebry i modelu schematu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw metody równań.
namespace BlokLab.Engine.Diagrams.Equations;

/// <summary>Builds a polynomial matrix from signal equations for one selected input.</summary>
// Budowa macierzy układu równań sygnałów; klasa statyczna.
public static class SignalEquationSystemBuilder
{
    /// <summary>Builds M and b for the selected input in M·x = b·u.</summary>
    /// <param name="equations">Signal equations defining the unknown signals.</param>
    /// <param name="inputName">Name of the input to retain; all other external inputs are set to zero.</param>
    /// <returns>The matrix, input vector, and unknown ordering.</returns>
    /// <exception cref="ArgumentException">The equations are empty or the input name is invalid.</exception>
    // Buduje układ A·x = b·U z równań.
    public static SignalEquationSystem Build(SignalEquations equations, string inputName)
    {
        // Równania nie mogą być null.
        ArgumentNullException.ThrowIfNull(equations);
        // Wejście nie może być puste.
        ArgumentException.ThrowIfNullOrWhiteSpace(inputName);
        // Brak równań…
        if (equations.Equations.IsDefaultOrEmpty)
        {
            // …błąd.
            throw new ArgumentException("At least one signal equation is required.", nameof(equations));
        }

        // Wiersze.
        ImmutableArray<SignalEquation> rows = equations.Equations;
        // Niewiadome.
        string[] unknowns = rows.Select(row => row.Name).ToArray();
        // Numery niewiadomych.
        Dictionary<string, int> unknownIndices = new(StringComparer.Ordinal);
        // Dla każdej…
        for (int i = 0; i < unknowns.Length; i++)
        {
            // …powtórzona…
            if (!unknownIndices.TryAdd(unknowns[i], i))
            {
                // …błąd.
                throw new ArgumentException($"Signal name '{unknowns[i]}' occurs more than once.", nameof(equations));
            }
        }

        // Macierz.
        ImmutableArray<ImmutableArray<Polynomial>>.Builder matrix = ImmutableArray.CreateBuilder<ImmutableArray<Polynomial>>(rows.Length);
        // Wektor wejścia.
        ImmutableArray<Polynomial>.Builder inputVector = ImmutableArray.CreateBuilder<Polynomial>(rows.Length);
        // Dla każdego wiersza…
        for (int rowIndex = 0; rowIndex < rows.Length; rowIndex++)
        {
            // …współczynniki…
            Polynomial[] coefficients = Enumerable.Repeat(Polynomial.Zero, rows.Length).ToArray();
            // …1 na przekątnej…
            coefficients[rowIndex] = Polynomial.One;
            // …współczynnik wejścia…
            Polynomial inputCoefficient = Polynomial.Zero;

            // …dla każdego składnika…
            foreach (SignalTerm term in rows[rowIndex].Terms)
            {
                // …wzmocnienie…
                Polynomial gain = Polynomial.FromTerms([(term.Gain, BigRational.One)]);
                // …ze znakiem…
                Polynomial signedGain = term.Sign == Sign.Plus ? gain : -gain;
                // …niewiadoma…
                if (unknownIndices.TryGetValue(term.SourceName, out int columnIndex))
                {
                    // …przenosimy na lewą stronę…
                    coefficients[columnIndex] -= signedGain;
                }
                // …wejście…
                else if (term.SourceName == inputName)
                {
                    // …do wektora.
                    inputCoefficient += signedGain;
                }
            }

            // …wiersz…
            matrix.Add([.. coefficients]);
            // …wektor.
            inputVector.Add(inputCoefficient);
        }

        // Układ.
        return new SignalEquationSystem([.. unknowns], matrix.ToImmutable(), inputVector.ToImmutable(), inputName);
    }
}
