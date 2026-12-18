using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// A linear differential equation with constant coefficients as the user typed it: the terms of both sides kept in their
/// order (for showing the work) and the equation in the normal form <c>aₙx⁽ⁿ⁾ + … + a₀x = f(t)</c> (for solving).
/// The coefficients may hold parameters (constants such as R, L, ω).
/// </summary>
public sealed class LinearOde
{
    /// <summary>Creates the equation.</summary>
    /// <param name="unknown">The name of the unknown function (<c>x</c>, <c>y</c>, <c>i_L</c>).</param>
    /// <param name="left">The terms of the left side.</param>
    /// <param name="right">The terms of the right side.</param>
    /// <param name="notation">How the derivatives were written (primes or Leibniz).</param>
    /// <exception cref="ArgumentException">There is no derivative of the unknown after combining the sides.</exception>
    public LinearOde(string unknown, IEnumerable<OdeTerm> left, IEnumerable<OdeTerm> right, DerivativeNotation notation = DerivativeNotation.Prime)
    {
        ArgumentException.ThrowIfNullOrEmpty(unknown);
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        Unknown = unknown;
        Left = [.. left];
        Right = [.. right];
        Notation = notation;
        int highest = Left.Concat(Right).Where(t => t.IsUnknown).Select(t => t.Order).DefaultIfEmpty(-1).Max();
        var coefficients = new RationalFunction[Math.Max(0, highest + 1)];
        Array.Fill(coefficients, RationalFunction.Zero);
        foreach (OdeTerm term in Left.Where(t => t.IsUnknown))
        {
            coefficients[term.Order] += term.Coefficient;
        }

        foreach (OdeTerm term in Right.Where(t => t.IsUnknown))
        {
            coefficients[term.Order] -= term.Coefficient;
        }

        int order = Array.FindLastIndex(coefficients, c => !c.IsZero);
        if (order < 1)
        {
            throw new ArgumentException("The equation has no derivative of the unknown.", nameof(left));
        }

        Coefficients = [.. coefficients.Take(order + 1)];
        Parameters = [.. Left.Concat(Right)
            .SelectMany(t => t.Known is { } known ? [t.Coefficient, known.Rate, known.Frequency] : new[] { t.Coefficient })
            .SelectMany(v => v.Variables)
            .Distinct()
            .Order(SymbolOrder.Comparer)
            .Select(v => v.Name)];
        Forcing = TimeCalculus.Combine(
            Right.Where(t => !t.IsUnknown && !t.IsShifted).Select(t => t.KnownWithCoefficient!)
                .Concat(Left.Where(t => !t.IsUnknown && !t.IsShifted).Select(t => Negate(t.KnownWithCoefficient!))));
        var shifted = new List<ShiftedInput>();
        foreach ((OdeTerm term, RationalFunction sign) in Right.Select(t => (t, RationalFunction.One)).Concat(Left.Select(t => (t, -RationalFunction.One))).Where(p => p.Item1.IsShifted))
        {
            int index = shifted.FindIndex(s => s.Delay == term.Delay!.Value && s.Impulse == term.Impulse);
            RationalFunction value = term.Coefficient * sign;
            if (index < 0)
            {
                shifted.Add(new ShiftedInput(value, term.Delay!.Value, term.Impulse));
            }
            else
            {
                shifted[index] = shifted[index] with { Coefficient = shifted[index].Coefficient + value };
            }
        }

        Shifted = [.. shifted.Where(s => !s.Coefficient.IsZero).OrderBy(s => s.Delay).ThenBy(s => s.Impulse)];
    }

    /// <summary>The name of the unknown function.</summary>
    public string Unknown { get; }

    /// <summary>The trigonometric identities used to turn products into sums while reading (<c>sin t·cos t = ½ sin 2t</c>).</summary>
    public ImmutableArray<MathNode> Identities { get; init; } = [];

    /// <summary>The terms of the left side as typed.</summary>
    public ImmutableArray<OdeTerm> Left { get; }

    /// <summary>The terms of the right side as typed.</summary>
    public ImmutableArray<OdeTerm> Right { get; }

    /// <summary>How the derivatives were written.</summary>
    public DerivativeNotation Notation { get; }

    /// <summary>The coefficients <c>a₀ … aₙ</c> of the normal form (index = order of the derivative); the last is not zero.</summary>
    public ImmutableArray<RationalFunction> Coefficients { get; }

    /// <summary>The right side <c>f(t)</c> of the normal form (known terms moved to the right), without delayed steps and impulses.</summary>
    public ImmutableArray<ParamTimeTerm> Forcing { get; }

    /// <summary>The delayed steps <c>c·1(t − τ)</c> and impulses <c>c·δ(t − τ)</c> of the right side, by growing τ.</summary>
    public ImmutableArray<ShiftedInput> Shifted { get; }

    /// <summary>The same equation without delayed steps and impulses (the part solved by the table).</summary>
    public LinearOde WithoutShifted() =>
        Shifted.IsEmpty ? this : new LinearOde(Unknown, Left.Where(t => !t.IsShifted), Right.Where(t => !t.IsShifted), Notation) { Identities = Identities };

    /// <summary>The names of the parameters (letters other than the unknown and t), in the symbolic order.</summary>
    public ImmutableArray<string> Parameters { get; }

    /// <summary>
    /// The parameters named like a function of time (one small letter x, y, z, u, v, w, i, q): in <c>x' + y = 0</c> the y is
    /// taken as a constant, though the student usually meant a second unknown.
    /// </summary>
    public ImmutableArray<string> FunctionLikeParameters => [.. Parameters.Where(name => name is "x" or "y" or "z" or "u" or "v" or "w" or "i" or "q")];

    /// <summary>The order of the equation (the highest derivative).</summary>
    public int Order => Coefficients.Length - 1;

    /// <summary>The name of the transform of the unknown: <c>x</c> → <c>X</c>, <c>i_L</c> → <c>I_L</c>.</summary>
    public string TransformName => char.ToUpperInvariant(Unknown[0]) + Unknown[1..];

    /// <summary>The unknown as a symbol (<c>i_L</c> gets the subscript L).</summary>
    public MathNode UnknownSymbol => SymbolOf(Unknown);

    /// <summary>The transform as a symbol <c>X</c>.</summary>
    public MathNode TransformSymbol => SymbolOf(TransformName);

    /// <summary>The derivative of the given order of the unknown as written in the task (<c>x″</c>, <c>d²x/dt²</c>, <c>x</c>).</summary>
    public MathNode DerivativeNode(int order) =>
        order == 0 ? UnknownSymbol : new MathNode.Derivative(UnknownSymbol, order, Notation);

    /// <summary>The equation as typed: <c>3x′ + e^(−t) + x = 4</c>.</summary>
    public MathNode ToMathNode() => MathNode.EquationOf(SideNode(Left), SideNode(Right));

    /// <summary>One term in display form, without its sign.</summary>
    public MathNode TermMagnitude(OdeTerm term)
    {
        ArgumentNullException.ThrowIfNull(term);
        RationalFunction magnitude = ParamValue.Abs(term.Coefficient);
        if (term.Delay is { } delay)
        {
            return ParamValue.Times(magnitude, ShiftedNode(delay, term.Impulse));
        }

        if (term.Known is { } known)
        {
            return TimeDisplay.Magnitude(known.WithCoefficient(magnitude * known.Coefficient));
        }

        return ParamValue.Times(magnitude, DerivativeNode(term.Order));
    }

    /// <summary><c>1(t − τ)</c> or <c>δ(t − τ)</c>.</summary>
    public static MathNode ShiftedNode(BigRational delay, bool impulse)
    {
        MathNode time = new MathNode.Symbol("t");
        MathNode argument = delay.IsZero ? time : MathNode.SumOf(MathNode.Plus(time), MathNode.Minus(new MathNode.Number(delay)));
        return impulse ? new MathNode.Delta(argument) : new MathNode.Step(argument);
    }

    private MathNode SideNode(ImmutableArray<OdeTerm> terms) =>
        terms.IsEmpty
            ? new MathNode.Number(BigRational.Zero)
            : terms is [var single] && !ParamValue.IsNegative(single.Coefficient)
                ? TermMagnitude(single)
                : MathNode.SumOf(terms.Select(t => new MathNode.SumTerm(ParamValue.IsNegative(t.Coefficient), TermMagnitude(t))));

    private static ParamTimeTerm Negate(ParamTimeTerm term) => term.WithCoefficient(-term.Coefficient);

    /// <summary>A name as a symbol: the first letter, the rest (after an optional „_”) as the subscript.</summary>
    public static MathNode SymbolOf(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        string rest = name[1..].TrimStart('_');
        return new MathNode.Symbol(name[..1], rest.Length == 0 ? null : rest);
    }
}
