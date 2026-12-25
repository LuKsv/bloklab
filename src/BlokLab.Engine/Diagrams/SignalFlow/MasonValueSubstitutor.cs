// Przestrzenie nazw algebry i modelu schematu.
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw grafu przepływu sygnałów.
namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>Substitutes assigned block values and parameters into a symbolic Mason result.</summary>
// Podstawianie wartości bloków do wyniku Masona; klasa statyczna.
public static class MasonValueSubstitutor
{
    /// <summary>Explanation used when the symbolic Δ is non-zero but vanishes once the block values are substituted.</summary>
    // Komunikat, gdy po podstawieniu Δ = 0.
    public const string SingularAfterSubstitutionMessage =
        "Po podstawieniu wartości bloków Δ = 0: układ jest osobliwy (pętla algebraiczna bez dynamiki), więc transmitancji z tymi wartościami nie da się wyznaczyć.";

    /// <summary>Returns the transfer with known block and parameter values substituted.</summary>
    /// <param name="symbolicResult">Transfer in block atoms, or null for a singular system.</param>
    /// <param name="diagram">Diagram containing block and parameter values.</param>
    /// <returns>
    /// The exact transfer in <c>s</c> and any remaining unassigned symbols, or null for a singular system,
    /// including one that becomes singular only after the values are substituted (docs/MATH.md: Δ ≡ 0).
    /// </returns>
    // Podstawia wartości (null, gdy osobliwy).
    public static RationalFunction? Substitute(RationalFunction? symbolicResult, Diagram diagram)
    {
        // Schemat nie może być null.
        ArgumentNullException.ThrowIfNull(diagram);
        // Brak wyniku…
        if (symbolicResult is null)
        {
            // …null.
            return null;
        }

        // Wartości.
        Dictionary<Symbol, RationalFunction> values = [];
        // Dla każdego bloku z wartością…
        foreach (BlockElement block in diagram.Elements.OfType<BlockElement>().Where(block => block.Value is not null))
        {
            // …transmitancja.
            values.Add(new Symbol(block.Name), BlockValues.Resolve(block, diagram));
        }

        // Próbujemy…
        try
        {
            // …podstawić.
            return symbolicResult.SubstituteAll(values);
        }
        // Dzielenie przez zero…
        catch (DivideByZeroException)
        {
            // …osobliwy.
            return null;
        }
    }
}
