using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Criteria;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;

namespace BlokLab.Editing;

/// <summary>Solutions of one input → output transfer by Mason's formula and by the signal equations.</summary>
/// <param name="InputName">Input name.</param>
/// <param name="OutputName">Output name.</param>
/// <param name="Mason">Solution by Mason's formula.</param>
/// <param name="Equations">Solution by the signal equations (Cramer's rule).</param>
public sealed record TransferSolutions(string InputName, string OutputName, Solution Mason, Solution Equations)
{
    /// <summary>The result as an equation in block symbols, such as <c>Y/U = G1/(1+G1H1)</c>; null for a singular system.</summary>
    public MathNode? Equation { get; init; }

    /// <summary>Solution by step-by-step substitution of the signal equations; null for a singular system.</summary>
    public Solution? Substitution { get; init; }

    /// <summary>Step-by-step solution by transforming the diagram, with a diagram snapshot in every step; null for a singular system.</summary>
    public Solution? Reduction { get; init; }

    /// <summary>
    /// True when a step of the reduction failed its automatic check (a bug in a rule): no steps are shown, and the result rests on
    /// Mason and the equations, which agree.
    /// </summary>
    public bool ReductionFailed { get; init; }

    /// <summary>
    /// Names of the independent methods that gave this result: Mason and the equations, and the reduction of the diagram
    /// when it finished by itself (not by the Mason fallback).
    /// </summary>
    public ImmutableArray<string> VerifiedMethods { get; init; } = [];

    /// <summary>Mason's analysis (paths, loops, determinants) behind <see cref="Mason"/>.</summary>
    public MasonResult? Analysis { get; init; }

    /// <summary>The same equation after substituting block and parameter values; null when no value changes it.</summary>
    public MathNode? EquationWithValues { get; init; }

    /// <summary>
    /// The denominator of the result with the values put in (or of the symbolic result when no value changes it), written so that the stability
    /// task reads it back; null for a singular system or a result without a denominator in <c>s</c>. A parameter without a value stays a symbol,
    /// so the stability study gives a condition on it.
    /// </summary>
    public string? StabilityInput
    {
        get
        {
            RationalFunction? function = Analysis?.ValueSubstitutedResult ?? Analysis?.Result;
            if (function is null || function.IsZero)
            {
                return null;
            }

            CharacteristicInput input = CharacteristicPolynomial.FromTransfer(function);
            return input.Polynomial is { } characteristic ? TextFormatter.Format(DisplayBuilder.FromPolynomial(characteristic.Polynomial)) : null;
        }
    }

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
            Solution? reduction = null;
            bool reductionFailed = false;
            if (!result.IsSingular)
            {
                try
                {
                    reduction = ReductionSolution.Build(diagram, result.InputName, result.OutputName);
                }
                catch (ReductionCheckException)
                {
                    // Correctness first: a step that changed the transfer is not shown; Mason and Cramer already agree on the result.
                    reductionFailed = true;
                }
            }

            bool reductionAgrees = reduction is not null && reduction.Warnings.IsEmpty && reduction.VerifiedBy.Length > 0;
            if (reduction is not null && reduction.Warnings.IsEmpty && !reductionAgrees)
            {
                throw new InternalConsistencyException(result.InputName, result.OutputName, result.Result, null);
            }

            string[] verifiedBy = reductionAgrees ? [reduction!.Method, mason.Method, equations.Method] : [mason.Method, equations.Method];
            MathNode transfer = new MathNode.Fraction(
                MathNode.FromSymbol(new Symbol(result.OutputName)),
                MathNode.FromSymbol(new Symbol(result.InputName)));
            bool hasValues = result.ValueSubstitutedResult is not null && result.ValueSubstitutedResult != result.Result;
            transfers.Add(new TransferSolutions(
                result.InputName,
                result.OutputName,
                WithVerification(mason, verifiedBy),
                WithVerification(equations, verifiedBy))
            {
                Analysis = result,
                Reduction = reduction,
                ReductionFailed = reductionFailed,
                VerifiedMethods = [.. verifiedBy],
                Substitution = result.IsSingular ? null : SubstitutionSolver.Solve(diagram, result.InputName, result.OutputName),
                Equation = result.Result is null ? null : MathNode.EquationOf(transfer, DisplayBuilder.FromRational(result.Result)),
                EquationWithValues = hasValues ? MathNode.EquationOf(transfer, DisplayBuilder.FromRational(result.ValueSubstitutedResult!)) : null,
            });
        }

        return transfers.ToImmutable();
    }

    private static Solution WithVerification(Solution solution, IEnumerable<string> verifiedBy) =>
        new(solution.Title, solution.Method, solution.Steps, solution.Result, solution.Warnings, verifiedBy);
}
