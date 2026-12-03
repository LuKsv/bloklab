using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Diagrams.SignalFlow;

/// <summary>Substitutes assigned block values and parameters into a symbolic Mason result.</summary>
public static class MasonValueSubstitutor
{
    /// <summary>Returns the transfer with known block and parameter values substituted.</summary>
    /// <param name="symbolicResult">Transfer in block atoms, or null for a singular system.</param>
    /// <param name="diagram">Diagram containing block and parameter values.</param>
    /// <returns>The exact transfer in <c>s</c> and any remaining unassigned symbols, or null for a singular system.</returns>
    public static RationalFunction? Substitute(RationalFunction? symbolicResult, Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        if (symbolicResult is null)
        {
            return null;
        }

        Dictionary<Symbol, RationalFunction> values = [];
        foreach (BlockElement block in diagram.Elements.OfType<BlockElement>().Where(block => block.Value is not null))
        {
            values.Add(new Symbol(block.Name), BlockValues.Resolve(block, diagram));
        }

        return symbolicResult.SubstituteAll(values);
    }
}
