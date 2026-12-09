using System.Collections.Immutable;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Diagrams.Checking;

/// <summary>Decides whether two diagrams describe the same system (docs/UX.md §5, "Sprawdź mój krok").</summary>
public static class EquivalenceChecker
{
    /// <summary>
    /// Compares the transfer functions of every input → output pair that exists, by name, in both diagrams.
    /// Inputs and outputs present in only one diagram are listed, but do not make the diagrams different.
    /// </summary>
    /// <param name="first">The earlier diagram.</param>
    /// <param name="second">The diagram to check against it.</param>
    /// <exception cref="DiagramException">One of the diagrams is invalid (for example an unconnected port).</exception>
    public static EquivalenceResult Compare(Diagram first, Diagram second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        string[] firstInputs = Names<InputElement>(first);
        string[] secondInputs = Names<InputElement>(second);
        string[] firstOutputs = Names<OutputElement>(first);
        string[] secondOutputs = Names<OutputElement>(second);
        ImmutableArray<PairComparison>.Builder pairs = ImmutableArray.CreateBuilder<PairComparison>();
        foreach (string input in firstInputs.Intersect(secondInputs, StringComparer.Ordinal))
        {
            foreach (string output in firstOutputs.Intersect(secondOutputs, StringComparer.Ordinal))
            {
                pairs.Add(new PairComparison(
                    input,
                    output,
                    MasonSolver.Solve(first, input, output).ValueSubstitutedResult,
                    MasonSolver.Solve(second, input, output).ValueSubstitutedResult));
            }
        }

        return new EquivalenceResult(
            pairs.ToImmutable(),
            [.. firstInputs.Concat(firstOutputs).Except(secondInputs.Concat(secondOutputs), StringComparer.Ordinal)],
            [.. secondInputs.Concat(secondOutputs).Except(firstInputs.Concat(firstOutputs), StringComparer.Ordinal)]);
    }

    private static string[] Names<T>(Diagram diagram)
        where T : Element => [.. diagram.Elements.OfType<T>().Select(element => element.Name).Order(StringComparer.Ordinal)];
}
