// Kolekcje niezmienne; potem przestrzeń nazw grafu sygnałów.
using System.Collections.Immutable;
using BlokLab.Engine.Diagrams.SignalFlow;

// Przestrzeń nazw sprawdzania rozwiązań.
namespace BlokLab.Engine.Diagrams.Checking;

/// <summary>Decides whether two diagrams describe the same system (docs/UX.md §5, "Sprawdź mój krok").</summary>
// Porównanie dwóch schematów (te same transmitancje); klasa statyczna.
public static class EquivalenceChecker
{
    /// <summary>
    /// Compares the transfer functions of every input → output pair that exists, by name, in both diagrams.
    /// Inputs and outputs present in only one diagram are listed, but do not make the diagrams different.
    /// </summary>
    /// <param name="first">The earlier diagram.</param>
    /// <param name="second">The diagram to check against it.</param>
    /// <exception cref="DiagramException">One of the diagrams is invalid (for example an unconnected port).</exception>
    // Porównuje schematy dla wspólnych par wejście–wyjście.
    public static EquivalenceResult Compare(Diagram first, Diagram second)
    {
        // Pierwszy nie może być null.
        ArgumentNullException.ThrowIfNull(first);
        // Drugi nie może być null.
        ArgumentNullException.ThrowIfNull(second);
        // Wejścia pierwszego.
        string[] firstInputs = Names<InputElement>(first);
        // Wejścia drugiego.
        string[] secondInputs = Names<InputElement>(second);
        // Wyjścia pierwszego.
        string[] firstOutputs = Names<OutputElement>(first);
        // Wyjścia drugiego.
        string[] secondOutputs = Names<OutputElement>(second);
        // Pary.
        ImmutableArray<PairComparison>.Builder pairs = ImmutableArray.CreateBuilder<PairComparison>();
        // Dla każdego wspólnego wejścia…
        foreach (string input in firstInputs.Intersect(secondInputs, StringComparer.Ordinal))
        {
            // …i wspólnego wyjścia…
            foreach (string output in firstOutputs.Intersect(secondOutputs, StringComparer.Ordinal))
            {
                // …porównanie transmitancji (wzór Masona).
                pairs.Add(new PairComparison(
                    input,
                    output,
                    MasonSolver.Solve(first, input, output).ValueSubstitutedResult,
                    MasonSolver.Solve(second, input, output).ValueSubstitutedResult));
            }
        }

        // Wynik z nazwami tylko w jednym.
        return new EquivalenceResult(
            pairs.ToImmutable(),
            [.. firstInputs.Concat(firstOutputs).Except(secondInputs.Concat(secondOutputs), StringComparer.Ordinal)],
            [.. secondInputs.Concat(secondOutputs).Except(firstInputs.Concat(firstOutputs), StringComparer.Ordinal)]);
    }

    // Posortowane nazwy elementów danego rodzaju.
    private static string[] Names<T>(Diagram diagram)
        where T : Element => [.. diagram.Elements.OfType<T>().Select(element => element.Name).Order(StringComparer.Ordinal)];
}
