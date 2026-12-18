using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// The denominator of X(s) as a constant and powers of the factors <see cref="ParamFactor"/>. Numeric denominators are
/// factored exactly (<see cref="ExactFactorization"/>); with parameters the program takes out s, divides by the factors
/// known from the right side of the equation (e.g. s + a for e^(−at)) and solves what is left when it is of degree 1 or 2
/// with roots written without roots of parameters (e.g. s² + ω²). The parameters are treated as generic constants, so
/// two factors that differ as formulas are different.
/// </summary>
public static class ParamFactorization
{
    /// <summary>Factors <paramref name="denominator"/>; <paramref name="known"/> are factors that may divide it (from the right side).</summary>
    public static bool TryFactor(
        ParamPolynomial denominator,
        IEnumerable<ParamFactor> known,
        [NotNullWhen(true)] out RationalFunction? constant,
        [NotNullWhen(true)] out List<(ParamFactor Factor, int Power)>? factors,
        [NotNullWhen(false)] out string? error) =>
        TryFactor(denominator, known, [], out constant, out factors, out _, out error);

    /// <summary>
    /// Like the other overload; when a quadratic factor has a frequency that is a root of parameters (ω² = k/m), a new
    /// symbol (ω, ω_d, not one of <paramref name="taken"/>) stands for it and is returned in <paramref name="roots"/> with
    /// its square, to be defined by <see cref="Surds.Define"/> while the task is solved (the oscillating case is assumed).
    /// </summary>
    public static bool TryFactor(
        ParamPolynomial denominator,
        IEnumerable<ParamFactor> known,
        IReadOnlyCollection<string> taken,
        [NotNullWhen(true)] out RationalFunction? constant,
        [NotNullWhen(true)] out List<(ParamFactor Factor, int Power)>? factors,
        [NotNullWhen(true)] out List<(Symbol Root, RationalFunction Square)>? roots,
        [NotNullWhen(false)] out string? error)
    {
        ArgumentNullException.ThrowIfNull(taken);
        roots = [];
        ArgumentNullException.ThrowIfNull(denominator);
        ArgumentNullException.ThrowIfNull(known);
        constant = denominator.Leading;
        factors = [];
        error = null;
        ParamPolynomial rest = denominator.Monic();
        if (!rest.IsNumeric)
        {
            int zeros = 0;
            while (rest.Degree > 0 && rest[0].IsZero)
            {
                rest = rest.DivideWithRemainder(ParamPolynomial.S, out _);
                zeros++;
            }

            Add(factors, ParamFactor.LinearOf(RationalFunction.Zero), zeros);
            foreach (ParamFactor factor in known.Distinct())
            {
                int power = 0;
                while (rest.Degree >= factor.Base.Degree)
                {
                    ParamPolynomial quotient = rest.DivideWithRemainder(factor.Base, out ParamPolynomial remainder);
                    if (!remainder.IsZero)
                    {
                        break;
                    }

                    rest = quotient;
                    power++;
                }

                Add(factors, factor, power);
            }
        }

        if (rest.Degree < 1)
        {
            return true;
        }

        if (rest.IsNumeric)
        {
            return TryNumeric(rest.ToNumeric(), factors, out error);
        }

        switch (rest.Degree)
        {
            case 1:
                Add(factors, ParamFactor.LinearOf(-rest[0]), 1);
                return true;
            case 2:
                // s² + bs + c = (s − σ)² + ω² with σ = −b/2 and ω² = c − σ².
                RationalFunction sigma = -rest[1] / 2;
                RationalFunction square = rest[0] - (sigma * sigma);
                if (square.IsZero)
                {
                    Add(factors, ParamFactor.LinearOf(sigma), 2);
                    return true;
                }

                if (ParamValue.SquareRoot(square) is { } omega)
                {
                    Add(factors, ParamFactor.QuadraticOf(sigma, omega), 1);
                    return true;
                }

                if (ParamValue.SquareRoot(-square) is { } shift)
                {
                    Add(factors, ParamFactor.LinearOf(sigma + shift), 1);
                    Add(factors, ParamFactor.LinearOf(sigma - shift), 1);
                    return true;
                }

                // ω = √(c − σ²) is a root of parameters: a new symbol stands for it (D26), e.g. ω = √(k/m), ω_d = ω√(1 − ζ²).
                Symbol named = NewName(sigma.IsZero ? "ω" : "ω_d", taken, rest);
                roots.Add((named, square));
                Add(factors, new ParamFactor(rest, sigma, RationalFunction.Of(named)), 1);
                return true;
            default:
                error = $"Mianownik stopnia {rest.Degree} z parametrami nie rozkłada się na czynniki, które program zna. Podstaw liczby za część parametrów.";
                return false;
        }
    }

    private static Symbol NewName(string preferred, IReadOnlyCollection<string> taken, ParamPolynomial rest)
    {
        var used = new HashSet<string>(taken, StringComparer.Ordinal);
        used.UnionWith(rest.Ascending.SelectMany(c => c.Variables).Select(v => v.Name));
        string stem = preferred.Contains('_', StringComparison.Ordinal) ? preferred : preferred + "_";
        string name = preferred;
        for (int i = 0; used.Contains(name); i++)
        {
            name = stem + i.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        return new Symbol(name);
    }

    private static bool TryNumeric(UnivariatePolynomial polynomial, List<(ParamFactor Factor, int Power)> factors, [NotNullWhen(false)] out string? error)
    {
        ExactFactorization factorization = ExactFactorization.Of(polynomial);
        foreach (ExactFactor factor in factorization.Factors)
        {
            switch (factor.Kind)
            {
                case ExactFactorKind.RationalRoot:
                    Add(factors, ParamFactor.LinearOf(ParamValue.Of(-factor.Polynomial.Coefficients[1])), factor.Power);
                    break;
                case ExactFactorKind.ComplexPair:
                    BigRational sigma = -factor.Polynomial.Coefficients[1] / 2;
                    RationalFunction square = ParamValue.Of(factor.Polynomial.Coefficients[2] - (sigma * sigma));
                    // ω may be irrational: ω = k√d, exact (D26).
                    RationalFunction omega = Surds.Sqrt(ParamValue.AsNumber(square)!.Value);
                    Add(factors, ParamFactor.QuadraticOf(ParamValue.Of(sigma), omega), factor.Power);
                    break;
                case ExactFactorKind.IrrationalRealRoots when factor.Polynomial.Degree == 2:
                    // s² + bs + c = (s − σ − h)(s − σ + h) with σ = −b/2 and h = √(σ² − c) irrational.
                    BigRational middle = -factor.Polynomial.Coefficients[1] / 2;
                    RationalFunction shift = Surds.Sqrt((middle * middle) - factor.Polynomial.Coefficients[2]);
                    Add(factors, ParamFactor.LinearOf(ParamValue.Of(middle) + shift), factor.Power);
                    Add(factors, ParamFactor.LinearOf(ParamValue.Of(middle) - shift), factor.Power);
                    break;
                default:
                    error = Irrational;
                    return false;
            }
        }

        error = null;
        return true;
    }

    private const string Irrational = "Mianownik ma czynnik stopnia wyższego niż 2 bez pierwiastków wymiernych, więc jego bieguny nie dają się zapisać przez pierwiastki kwadratowe. Spróbuj innych współczynników.";

    private static void Add(List<(ParamFactor Factor, int Power)> factors, ParamFactor factor, int power)
    {
        if (power == 0)
        {
            return;
        }

        int index = factors.FindIndex(f => f.Factor.Base == factor.Base);
        if (index < 0)
        {
            factors.Add((factor, power));
        }
        else
        {
            factors[index] = (factors[index].Factor, factors[index].Power + power);
        }
    }
}
