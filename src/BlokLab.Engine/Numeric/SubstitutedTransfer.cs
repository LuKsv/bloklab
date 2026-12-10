using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Numeric;

/// <summary>
/// The transfer between one input and one output in general form (block names) and after substituting the values
/// from the value panel: a reduced rational function in <c>s</c>; symbols without a value stay symbols (docs/MATH.md §11).
/// </summary>
public sealed record SubstitutedTransfer
{
    private readonly UnivariatePolynomial? _cancelled;

    private SubstitutedTransfer(RationalFunction? general, RationalFunction? substituted, string? message, UnivariatePolynomial? cancelled = null)
    {
        General = general;
        Substituted = substituted;
        Message = message;
        _cancelled = cancelled;
    }

    /// <summary>The general result in block atoms, or null for a singular system.</summary>
    public RationalFunction? General { get; }

    /// <summary>The result with values substituted and reduced, or null when the system is singular.</summary>
    public RationalFunction? Substituted { get; }

    /// <summary>A Polish explanation when there is no result, otherwise null.</summary>
    public string? Message { get; }

    /// <summary>Symbols other than <c>s</c> still in <see cref="Substituted"/>, sorted.</summary>
    public IReadOnlyList<Symbol> RemainingSymbols => Substituted?.Variables.Where(symbol => symbol != Symbol.S).ToArray() ?? [];

    /// <summary>
    /// The substituted form as a product of factors, e.g. <c>10/(s(s + 1))</c> (denominator made monic); null when there is
    /// no result or a symbol without a value is left.
    /// </summary>
    public MathNode? FactoredDisplay
    {
        get
        {
            if (Substituted is not { } substituted || RemainingSymbols.Count > 0)
            {
                return null;
            }

            UnivariatePolynomial numerator = UnivariatePolynomial.FromPolynomial(substituted.Numerator, Symbol.S);
            UnivariatePolynomial denominator = UnivariatePolynomial.FromPolynomial(substituted.Denominator, Symbol.S);
            if (numerator.IsZero)
            {
                return new MathNode.Number(BigRational.Zero);
            }

            numerator *= BigRational.One / denominator.LeadingCoefficient;
            denominator = denominator.Monic();
            bool negative = !numerator.IsZero && numerator.LeadingCoefficient.Sign < 0;
            MathNode top = FactoredPolynomial.Of(negative ? numerator * new BigRational(-1) : numerator).ToMathNode(Symbol.S);
            MathNode result = denominator.Degree == 0 ? top : new MathNode.Fraction(top, FactoredPolynomial.Of(denominator).ToMathNode(Symbol.S));
            return negative ? MathNode.Negate(result) : result;
        }
    }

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


    /// <summary>
    /// <c>general = substituted</c> with the substituted form expanded or as a product of factors; the factored form
    /// falls back to the expanded one when it is not available.
    /// </summary>
    public MathNode? EquationFor(bool factored)
    {
        if (!factored || FactoredDisplay is not { } product || GeneralDisplay is not { } general)
        {
            return Equation;
        }

        return general.Equals(product) ? general : MathNode.EquationOf(general, product);
    }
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

        return new SubstitutedTransfer(mason.Result, mason.ValueSubstitutedResult, null, CancelledFactor(diagram, mason.Result!));
    }

    /// <summary>
    /// Poles and zeros with multiplicities and warnings about cancelled factors, or null when there is no result
    /// or a symbol without a value is left (nothing to compute numerically).
    /// </summary>
    public PolesAndZeros? PolesAndZeros =>
        Substituted is { } substituted && RemainingSymbols.Count == 0 ? Numeric.PolesAndZeros.Of(substituted, _cancelled) : null;

    // The factor that cancels when numerator and denominator of the general result are substituted separately and then divided.
    private static UnivariatePolynomial? CancelledFactor(Diagram diagram, RationalFunction general)
    {
        try
        {
            Dictionary<Symbol, UnreducedFraction> values = [];
            foreach (BlockElement block in diagram.Elements.OfType<BlockElement>().Where(block => block.Value is not null))
            {
                values.Add(new Symbol(block.Name), UnreducedFraction.Of(BlockValues.Resolve(block, diagram)));
            }

            if (UnreducedFraction.Evaluate(general.Numerator, values) is not { } top
                || UnreducedFraction.Evaluate(general.Denominator, values) is not { } bottom)
            {
                return null;
            }

            UnivariatePolynomial common = UnreducedFraction.Lcm(top.Denominator, bottom.Denominator);
            UnivariatePolynomial a = top.Numerator * common.DivideWithRemainder(top.Denominator, out _);
            UnivariatePolynomial b = bottom.Numerator * common.DivideWithRemainder(bottom.Denominator, out _);
            if (a.IsZero || b.IsZero)
            {
                return null;
            }

            UnivariatePolynomial gcd = UnivariatePolynomial.Gcd(a, b);
            return gcd.Degree > 0 ? gcd.Monic() : null;
        }
        catch (Exception exception) when (exception is ArgumentException or DivideByZeroException)
        {
            return null;
        }
    }
}
