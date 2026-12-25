// Atrybuty null; potem przestrzenie nazw algebry.
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// The denominator of X(s) as a constant and powers of the factors <see cref="ParamFactor"/>. Numeric denominators are
/// factored exactly (<see cref="ExactFactorization"/>); with parameters the program takes out s, divides by the factors
/// known from the right side of the equation (e.g. s + a for e^(−at)) and solves what is left when it is of degree 1 or 2
/// with roots written without roots of parameters (e.g. s² + ω²). The parameters are treated as generic constants, so
/// two factors that differ as formulas are different.
/// </summary>
// Rozkład mianownika z parametrami na czynniki; klasa statyczna.
public static class ParamFactorization
{
    /// <summary>Factors <paramref name="denominator"/>; <paramref name="known"/> are factors that may divide it (from the right side).</summary>
    // Rozkład bez nowych symboli.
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
    // Rozkład; może wprowadzić symbol ω dla pierwiastka z parametrów.
    public static bool TryFactor(
        ParamPolynomial denominator,
        IEnumerable<ParamFactor> known,
        IReadOnlyCollection<string> taken,
        [NotNullWhen(true)] out RationalFunction? constant,
        [NotNullWhen(true)] out List<(ParamFactor Factor, int Power)>? factors,
        [NotNullWhen(true)] out List<(Symbol Root, RationalFunction Square)>? roots,
        [NotNullWhen(false)] out string? error)
    {
        // Zajęte nazwy nie mogą być null.
        ArgumentNullException.ThrowIfNull(taken);
        // Nowe symbole.
        roots = [];
        // Mianownik nie może być null.
        ArgumentNullException.ThrowIfNull(denominator);
        // Znane czynniki nie mogą być null.
        ArgumentNullException.ThrowIfNull(known);
        // Współczynnik wiodący.
        constant = denominator.Leading;
        // Czynniki.
        factors = [];
        // Bez błędu.
        error = null;
        // Wielomian unormowany.
        ParamPolynomial rest = denominator.Monic();
        // Z parametrami…
        if (!rest.IsNumeric)
        {
            // …liczba pierwiastków zerowych…
            int zeros = 0;
            // …wyraz wolny 0…
            while (rest.Degree > 0 && rest[0].IsZero)
            {
                // …dzielimy przez s…
                rest = rest.DivideWithRemainder(ParamPolynomial.S, out _);
                // …liczymy.
                zeros++;
            }

            // Czynnik s.
            Add(factors, ParamFactor.LinearOf(RationalFunction.Zero), zeros);
            // Dla każdego znanego czynnika…
            foreach (ParamFactor factor in known.Distinct())
            {
                // …potęga…
                int power = 0;
                // …dopóki stopień pozwala…
                while (rest.Degree >= factor.Base.Degree)
                {
                    // …dzielimy…
                    ParamPolynomial quotient = rest.DivideWithRemainder(factor.Base, out ParamPolynomial remainder);
                    // …reszta…
                    if (!remainder.IsZero)
                    {
                        // …koniec.
                        break;
                    }

                    // …iloraz…
                    rest = quotient;
                    // …potęga w górę.
                    power++;
                }

                // …dodajemy.
                Add(factors, factor, power);
            }
        }

        // Nic nie zostało…
        if (rest.Degree < 1)
        {
            // …sukces.
            return true;
        }

        // Same liczby…
        if (rest.IsNumeric)
        {
            // …rozkład dokładny.
            return TryNumeric(rest.ToNumeric(), factors, out error);
        }

        // Według stopnia reszty…
        switch (rest.Degree)
        {
            // …liniowy…
            case 1:
                // …s − p…
                Add(factors, ParamFactor.LinearOf(-rest[0]), 1);
                // …sukces.
                return true;
            // …kwadratowy…
            case 2:
                // s² + bs + c = (s − σ)² + ω² with σ = −b/2 and ω² = c − σ².
                RationalFunction sigma = -rest[1] / 2;
                // ω².
                RationalFunction square = rest[0] - (sigma * sigma);
                // ω = 0…
                if (square.IsZero)
                {
                    // …pierwiastek podwójny…
                    Add(factors, ParamFactor.LinearOf(sigma), 2);
                    // …sukces.
                    return true;
                }

                // …ω z parametrów…
                if (ParamValue.SquareRoot(square) is { } omega)
                {
                    // …czynnik kwadratowy…
                    Add(factors, ParamFactor.QuadraticOf(sigma, omega), 1);
                    // …sukces.
                    return true;
                }

                // …ω² ujemne: dwa pierwiastki rzeczywiste…
                if (ParamValue.SquareRoot(-square) is { } shift)
                {
                    // …pierwszy…
                    Add(factors, ParamFactor.LinearOf(sigma + shift), 1);
                    // …drugi…
                    Add(factors, ParamFactor.LinearOf(sigma - shift), 1);
                    // …sukces.
                    return true;
                }

                // ω = √(c − σ²) is a root of parameters: a new symbol stands for it (D26), e.g. ω = √(k/m), ω_d = ω√(1 − ζ²).
                Symbol named = NewName(sigma.IsZero ? "ω" : "ω_d", taken, rest);
                // …zapamiętujemy…
                roots.Add((named, square));
                // …czynnik…
                Add(factors, new ParamFactor(rest, sigma, RationalFunction.Of(named)), 1);
                // …sukces.
                return true;
            // …wyższy stopień…
            default:
                // …komunikat…
                error = $"Mianownik stopnia {rest.Degree} z parametrami nie rozkłada się na czynniki, które program zna. Podstaw liczby za część parametrów.";
                // …porażka.
                return false;
        }
    }

    // Wolna nazwa symbolu (ω, ω_0…).
    private static Symbol NewName(string preferred, IReadOnlyCollection<string> taken, ParamPolynomial rest)
    {
        // Zajęte.
        var used = new HashSet<string>(taken, StringComparer.Ordinal);
        // Plus zmienne mianownika.
        used.UnionWith(rest.Ascending.SelectMany(c => c.Variables).Select(v => v.Name));
        // Rdzeń.
        string stem = preferred.Contains('_', StringComparison.Ordinal) ? preferred : preferred + "_";
        // Pierwsza próba.
        string name = preferred;
        // Zajęta…
        for (int i = 0; used.Contains(name); i++)
        {
            // …następny numer.
            name = stem + i.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        // Symbol.
        return new Symbol(name);
    }

    // Rozkład wielomianu liczbowego.
    private static bool TryNumeric(UnivariatePolynomial polynomial, List<(ParamFactor Factor, int Power)> factors, [NotNullWhen(false)] out string? error)
    {
        // Rozkład dokładny.
        ExactFactorization factorization = ExactFactorization.Of(polynomial);
        // Dla każdego czynnika…
        foreach (ExactFactor factor in factorization.Factors)
        {
            // …według rodzaju…
            switch (factor.Kind)
            {
                // …pierwiastek wymierny…
                case ExactFactorKind.RationalRoot:
                    // …s − p…
                    Add(factors, ParamFactor.LinearOf(ParamValue.Of(-factor.Polynomial.Coefficients[1])), factor.Power);
                    // …dalej.
                    break;
                // …para zespolona…
                case ExactFactorKind.ComplexPair:
                    // …σ…
                    BigRational sigma = -factor.Polynomial.Coefficients[1] / 2;
                    // …ω²…
                    RationalFunction square = ParamValue.Of(factor.Polynomial.Coefficients[2] - (sigma * sigma));
                    // ω may be irrational: ω = k√d, exact (D26).
                    RationalFunction omega = Surds.Sqrt(ParamValue.AsNumber(square)!.Value);
                    // …czynnik kwadratowy…
                    Add(factors, ParamFactor.QuadraticOf(ParamValue.Of(sigma), omega), factor.Power);
                    // …dalej.
                    break;
                // …dwa pierwiastki niewymierne…
                case ExactFactorKind.IrrationalRealRoots when factor.Polynomial.Degree == 2:
                    // s² + bs + c = (s − σ − h)(s − σ + h) with σ = −b/2 and h = √(σ² − c) irrational.
                    BigRational middle = -factor.Polynomial.Coefficients[1] / 2;
                    // …h…
                    RationalFunction shift = Surds.Sqrt((middle * middle) - factor.Polynomial.Coefficients[2]);
                    // …pierwszy…
                    Add(factors, ParamFactor.LinearOf(ParamValue.Of(middle) + shift), factor.Power);
                    // …drugi…
                    Add(factors, ParamFactor.LinearOf(ParamValue.Of(middle) - shift), factor.Power);
                    // …dalej.
                    break;
                // …inne…
                default:
                    // …błąd…
                    error = Irrational;
                    // …porażka.
                    return false;
            }
        }

        // Bez błędu.
        error = null;
        // Sukces.
        return true;
    }

    // Komunikat o czynniku nie do rozłożenia.
    private const string Irrational = "Mianownik ma czynnik stopnia wyższego niż 2 bez pierwiastków wymiernych, więc jego bieguny nie dają się zapisać przez pierwiastki kwadratowe. Spróbuj innych współczynników.";

    // Dodaje czynnik z potęgą (łączy powtórzenia).
    private static void Add(List<(ParamFactor Factor, int Power)> factors, ParamFactor factor, int power)
    {
        // Potęga 0…
        if (power == 0)
        {
            // …nic.
            return;
        }

        // Szukamy tego samego.
        int index = factors.FindIndex(f => f.Factor.Base == factor.Base);
        // Brak…
        if (index < 0)
        {
            // …dodajemy…
            factors.Add((factor, power));
        }
        // …albo…
        else
        {
            // …zwiększamy potęgę.
            factors[index] = (factors[index].Factor, factors[index].Power + power);
        }
    }
}
