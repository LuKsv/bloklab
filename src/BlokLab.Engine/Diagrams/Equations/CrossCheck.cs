using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Diagrams.Equations;

/// <summary>Checks each transfer independently with Mason's method and Cramer's rule.</summary>
public static class CrossCheck
{
    /// <summary>Verifies that Mason and Cramer produce equivalent results for every input-output pair.</summary>
    /// <param name="diagram">Diagram whose transfers are checked.</param>
    /// <exception cref="InternalConsistencyException">The two methods disagree for a transfer.</exception>
    public static void Verify(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        Verify(diagram, MasonSolver.Solve, CramerSolver.Solve);
    }

    internal static void Verify(
        Diagram diagram,
        Func<Diagram, string, string, MasonResult> masonSolver,
        Func<Diagram, string, string, RationalFunction?> cramerSolver)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentNullException.ThrowIfNull(masonSolver);
        ArgumentNullException.ThrowIfNull(cramerSolver);
        foreach (InputElement input in diagram.Elements.OfType<InputElement>())
        {
            foreach (OutputElement output in diagram.Elements.OfType<OutputElement>())
            {
                MasonResult mason = masonSolver(diagram, input.Name, output.Name);
                RationalFunction? cramer = cramerSolver(diagram, input.Name, output.Name);
                if (!Equivalent(mason.Result, cramer))
                {
                    throw new InternalConsistencyException(input.Name, output.Name, mason.Result, cramer);
                }
            }
        }
    }

    private static bool Equivalent(RationalFunction? left, RationalFunction? right) =>
        left is null ? right is null : right is not null && RationalFunction.IsEquivalent(left, right);
}
