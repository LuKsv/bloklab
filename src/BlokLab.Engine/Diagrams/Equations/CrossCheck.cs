// Przestrzenie nazw algebry, modelu schematu i grafu sygnałów.
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.SignalFlow;

// Przestrzeń nazw metody równań.
namespace BlokLab.Engine.Diagrams.Equations;

/// <summary>Checks each transfer independently with Mason's method and Cramer's rule.</summary>
// Sprawdzenie krzyżowe: Mason i Cramer muszą dać to samo; klasa statyczna.
public static class CrossCheck
{
    /// <summary>Verifies that Mason and Cramer produce equivalent results for every input-output pair.</summary>
    /// <param name="diagram">Diagram whose transfers are checked.</param>
    /// <exception cref="InternalConsistencyException">The two methods disagree for a transfer.</exception>
    // Sprawdza wszystkie pary wejście–wyjście.
    public static void Verify(Diagram diagram)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Mason i Cramer.
        Verify(diagram, MasonSolver.Solve, CramerSolver.Solve);
    }

    // Sprawdza z podanymi metodami (do testów).
    internal static void Verify(
        Diagram diagram,
        Func<Diagram, string, string, MasonResult> masonSolver,
        Func<Diagram, string, string, RationalFunction?> cramerSolver)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Mason nie może być null.
        ArgumentNullException.ThrowIfNull(masonSolver);
        // Cramer nie może być null.
        ArgumentNullException.ThrowIfNull(cramerSolver);
        // Dla każdego wejścia…
        foreach (InputElement input in diagram.Elements.OfType<InputElement>())
        {
            // …i wyjścia…
            foreach (OutputElement output in diagram.Elements.OfType<OutputElement>())
            {
                // …Mason…
                MasonResult mason = masonSolver(diagram, input.Name, output.Name);
                // …Cramer…
                RationalFunction? cramer = cramerSolver(diagram, input.Name, output.Name);
                // …różne…
                if (!Equivalent(mason.Result, cramer))
                {
                    // …błąd spójności.
                    throw new InternalConsistencyException(input.Name, output.Name, mason.Result, cramer);
                }
            }
        }
    }

    // Czy równoważne (obie osobliwe też).
    private static bool Equivalent(RationalFunction? left, RationalFunction? right) =>
        left is null ? right is null : right is not null && RationalFunction.IsEquivalent(left, right);
}
