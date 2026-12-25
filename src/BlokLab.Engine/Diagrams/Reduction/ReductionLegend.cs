// Kolekcje niezmienne; potem przestrzenie nazw algebry i wzorów.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;

// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Long expressions of replacement blocks (docs/MATH.md §7, UX §4): a short expression is written inside the block,
/// a long one is replaced by the name alone and listed in a legend under the drawing of the step.
/// </summary>
// Legenda: długie transmitancje pod rysunkiem, krótkie w blokach; klasa statyczna.
public static class ReductionLegend
{
    /// <summary>The longest expression, in characters of its plain text, that is still written inside a block.</summary>
    // Największa długość w bloku.
    public const int MaxInlineLength = 24;

    /// <summary>Whether <paramref name="transfer"/> is too long to be written inside a block.</summary>
    // Czy wzór jest za długi do bloku.
    public static bool IsLong(RationalFunction transfer)
    {
        // Wzór nie może być null.
        ArgumentNullException.ThrowIfNull(transfer);
        // Długość tekstu.
        return TextFormatter.Format(DisplayBuilder.FromRational(transfer)).Length > MaxInlineLength;
    }

    /// <summary>
    /// The diagram of a state prepared for showing: replacement blocks with a short expression carry it as their value
    /// (so it is drawn inside), the others keep only the name and get an entry in the legend.
    /// </summary>
    /// <param name="state">State after a step.</param>
    /// <returns>The diagram to draw and the legend entries <c>G_z3 = …</c> in diagram order.</returns>
    // Schemat z wzorami w blokach i legenda.
    public static (Diagram Diagram, ImmutableArray<MathNode> Legend) Of(ReductionState state)
    {
        // Stan nie może być null.
        ArgumentNullException.ThrowIfNull(state);
        // Schemat.
        Diagram diagram = state.Diagram;
        // Legenda.
        ImmutableArray<MathNode>.Builder legend = ImmutableArray.CreateBuilder<MathNode>();
        // Dla każdego bloku zastępczego…
        foreach (BlockElement block in state.Diagram.Elements.OfType<BlockElement>().Where(block => block.Name.Contains("_z", StringComparison.Ordinal)))
        {
            // …transmitancja…
            RationalFunction transfer = state.TransferOf(block.Id);
            // …długa…
            if (IsLong(transfer))
            {
                // …do legendy.
                legend.Add(MathNode.EquationOf(MathNode.FromSymbol(new Symbol(block.Name)), DisplayBuilder.FromRational(transfer)));
            }
            // Krótka…
            else
            {
                // …w bloku.
                diagram = diagram.ReplaceElement(block with { Value = TextFormatter.Format(DisplayBuilder.FromRational(transfer)) });
            }
        }

        // Wynik.
        return (diagram, legend.ToImmutable());
    }
}
