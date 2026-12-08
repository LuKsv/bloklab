using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;

namespace BlokLab.Web.State;

/// <summary>Solutions of one input → output transfer by Mason's formula and by the signal equations.</summary>
/// <param name="InputName">Input name.</param>
/// <param name="OutputName">Output name.</param>
/// <param name="Mason">Solution by Mason's formula.</param>
/// <param name="Equations">Solution by the signal equations (Cramer's rule).</param>
public sealed record TransferSolutions(string InputName, string OutputName, Solution Mason, Solution Equations)
{
    /// <summary>Solves every input → output pair with both methods after checking that they agree.</summary>
    public static ImmutableArray<TransferSolutions> SolveAll(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        CrossCheck.Verify(diagram);
        ImmutableArray<TransferSolutions>.Builder transfers = ImmutableArray.CreateBuilder<TransferSolutions>();
        foreach (MasonResult result in MasonSolver.SolveAll(diagram))
        {
            Solution mason = MasonExplainer.Explain(diagram, result);
            Solution equations = CramerExplainer.Explain(diagram, result.InputName, result.OutputName);
            string[] verifiedBy = [mason.Method, equations.Method];
            transfers.Add(new TransferSolutions(
                result.InputName,
                result.OutputName,
                WithVerification(mason, verifiedBy),
                WithVerification(equations, verifiedBy)));
        }

        return transfers.ToImmutable();
    }

    private static Solution WithVerification(Solution solution, IEnumerable<string> verifiedBy) =>
        new(solution.Title, solution.Method, solution.Steps, solution.Result, solution.Warnings, verifiedBy);
}
