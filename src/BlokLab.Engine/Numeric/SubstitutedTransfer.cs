using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Numeric;

/// <summary>
/// The transfer between one input and one output in general form (block names) and after substituting the values
/// from the value panel: a reduced rational function in <c>s</c>; symbols without a value stay symbols (docs/MATH.md §11).
/// </summary>
public sealed record SubstitutedTransfer
{
    private SubstitutedTransfer(RationalFunction? general, RationalFunction? substituted, string? message)
    {
        General = general;
        Substituted = substituted;
        Message = message;
    }

    /// <summary>The general result in block atoms, or null for a singular system.</summary>
    public RationalFunction? General { get; }

    /// <summary>The result with values substituted and reduced, or null when the system is singular.</summary>
    public RationalFunction? Substituted { get; }

    /// <summary>A Polish explanation when there is no result, otherwise null.</summary>
    public string? Message { get; }

    /// <summary>Symbols other than <c>s</c> still in <see cref="Substituted"/>, sorted.</summary>
    public IReadOnlyList<Symbol> RemainingSymbols => Substituted?.Variables.Where(symbol => symbol != Symbol.S).ToArray() ?? [];

    /// <summary>The general form shown next to the substituted form, or null.</summary>
    public MathNode? GeneralDisplay => General is null ? null : DisplayBuilder.FromRational(General);

    /// <summary>The reduced substituted form, or null.</summary>
    public MathNode? SubstitutedDisplay => Substituted is null ? null : DisplayBuilder.FromRational(Substituted);

    /// <summary><c>general = substituted</c> (just the general form when no value changes anything).</summary>
    public MathNode? Equation => (GeneralDisplay, SubstitutedDisplay) switch
    {
        (null, _) or (_, null) => null,
        ({ } general, { } substituted) when general.Equals(substituted) => general,
        ({ } general, { } substituted) => MathNode.EquationOf(general, substituted),
    };

    /// <summary>Solves the diagram between <paramref name="input"/> and <paramref name="output"/> and substitutes the values.</summary>
    public static SubstitutedTransfer Of(Diagram diagram, string input, string output)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        MasonResult mason = MasonSolver.Solve(diagram, input, output);
        if (mason.IsSingular)
        {
            return new SubstitutedTransfer(null, null, mason.Message ?? "Układ jest osobliwy: transmitancji nie da się wyznaczyć.");
        }

        if (mason.IsSingularAfterSubstitution || mason.ValueSubstitutedResult is null)
        {
            return new SubstitutedTransfer(mason.Result, null, MasonValueSubstitutor.SingularAfterSubstitutionMessage);
        }

        return new SubstitutedTransfer(mason.Result, mason.ValueSubstitutedResult, null);
    }
}
