using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Laplace.Time;

namespace BlokLab.Engine.Laplace.Inverse;

/// <summary>
/// The choice of the method of the inverse transform as a student makes it (docs/MATH.md §12.8, docs/STYL.md, LTR-022): the table
/// directly for one entry, completing the square for a quadratic with Δ &lt; 0, the residues of F(s)e^(st) for linear factors
/// (tasks 1–2), partial fractions with every part from the table in a differential equation (tasks 4–5), complex pairs in a higher
/// degree by complex residues or quadratic factors, and numeric poles when the denominator does not factor exactly. Every choice
/// says why and which other methods the user may pick (the second one is used for the check).
/// </summary>
public static class DecompositionStrategy
{
    /// <summary>The names of the rules of docs/MATH.md §12.8, rule 1 first.</summary>
    public static ImmutableArray<string> RuleNames { get; } =
    [
        "Tablica wprost",
        "Dopełnienie do kwadratu",
        "Residua z e^(st)",
        "Rozkład na ułamki proste",
        "Mianownik wyższego stopnia z parami zespolonymi",
        "Gdy dokładny rozkład nie istnieje",
    ];

    /// <summary>The method for F(s) in a task of the given kind; in a differential equation F(s) is X(s) or one of its parts.</summary>
    public static DecompositionChoice Choose(RationalFunction function, LaplaceTaskKind kind = LaplaceTaskKind.Inverse)
    {
        ArgumentNullException.ThrowIfNull(function);
        bool equation = kind is LaplaceTaskKind.DifferentialEquation or LaplaceTaskKind.EquationSystem;
        if (function.IsZero)
        {
            return new DecompositionChoice(InverseMethod.Table, 1, "F(s) = 0, więc f(t) = 0.", null, []);
        }

        bool letters = function.Numerator.Variables.Any(symbol => symbol != Symbol.S);
        if (function.Denominator.Variables.Any(symbol => symbol != Symbol.S) || (letters && function.Numerator.Degree(Symbol.S) > 0))
        {
            return new DecompositionChoice(InverseMethod.PartialFractions, 4,
                "Funkcja zależy od parametrów: rozkładamy ją na ułamki proste z literami, stałe wyznaczamy przez podstawienie, a parametry zostają w wyniku.", null, []);
        }

        // A numerator with parameters but without s is only a constant in front of the fraction.
        UnivariatePolynomial numerator = letters ? UnivariatePolynomial.FromCoefficients([BigRational.One]) : UnivariatePolynomial.FromPolynomial(function.Numerator, Symbol.S);
        UnivariatePolynomial denominator = UnivariatePolynomial.FromPolynomial(function.Denominator, Symbol.S);
        string before = string.Empty;
        if (numerator.Degree >= denominator.Degree)
        {
            _ = numerator.DivideWithRemainder(denominator, out UnivariatePolynomial rest);
            if (rest.IsZero)
            {
                return new DecompositionChoice(InverseMethod.Table, 1, "Tablica wprost: F(s) jest wielomianem, więc oryginał to same impulsy δ(t), δ′(t), … (T1 i pochodne).", 1, []);
            }

            before = "Stopień licznika nie jest mniejszy od stopnia mianownika, więc najpierw dzielimy wielomiany; część całkowita daje impulsy (T1). Dla reszty: ";
            numerator = rest;
        }

        ExactFactorization factorization = ExactFactorization.Of(denominator.Monic());
        ImmutableArray<ExactFactor> factors = factorization.Factors;
        if (!factorization.IsExact)
        {
            string inexact = string.Join(", ", factors.Where(factor => !factor.IsExact).Select(factor => Text(factor.Polynomial)));
            return new DecompositionChoice(InverseMethod.Approximate, 6, Capitalize(before
                + $"czynnik {inexact} nie rozkłada się dokładnie na czynniki stopnia co najwyżej 2, więc bieguny liczymy numerycznie, a wynik jest oznaczony jako przybliżony (4 cyfry znaczące)."), null, []);
        }

        bool complex = factors.Any(factor => factor.Kind == ExactFactorKind.ComplexPair);
        bool irrational = factors.Any(factor => factor.Kind == ExactFactorKind.IrrationalRealRoots);
        bool multipleComplex = factors.Any(factor => factor.Kind == ExactFactorKind.ComplexPair && factor.Power > 1);

        // The residue formula is used for every simple pole and for multiple real rational ones; partial fractions with the table
        // need factors with rational coefficients whose roots are rational or complex (a complex pair at most twice).
        bool residuesWork = factors.All(factor => factor.Polynomial.Degree == 1 || factor.Power == 1);
        bool fractionsWork = !irrational && factors.All(factor => factor.Kind != ExactFactorKind.ComplexPair || factor.Power <= 2);

        if (TableEntry(numerator, factors) is { } entry)
        {
            LaplaceTableEntry row = LaplaceTable.Entry(entry);
            return Choice(InverseMethod.Table, 1,
                $"tablica wprost: po wyciągnięciu stałej F(s) jest pozycją {row.Label} tablicy ({row.Transform} ↔ {row.Original}), więc oryginał odczytujemy bez rachunku.", entry);
        }

        if (factors is [{ Kind: ExactFactorKind.ComplexPair, Power: 1 } quadratic])
        {
            return Choice(InverseMethod.CompletingSquare, 2,
                $"mianownik {Text(quadratic.Polynomial)} to trójmian z Δ < 0 (bieguny zespolone), więc dopełniamy go do kwadratu i korzystamy z tablicy (T9, T10 z W2), jak w zadaniu 6.", null);
        }

        if (complex && (equation || multipleComplex))
        {
            return Choice(InverseMethod.CompletingSquare, 5, multipleComplex
                ? "mianownik ma wielokrotną parę biegunów zespolonych, więc rozkładamy go na trójmiany i korzystamy z tablicy (T13, T14 z W2)."
                : "mianownik wyższego stopnia ma parę biegunów zespolonych; w równaniu X(s) rozkładamy na ułamki proste, trójmian dopełniamy do kwadratu, a każdą część bierzemy z tablicy.", null);
        }

        if (complex)
        {
            return Choice(InverseMethod.Residues, 5,
                "mianownik wyższego stopnia ma parę biegunów zespolonych, więc liczymy residua także w biegunach zespolonych (para sprzężona daje 2·Re), z dokładnymi liczbami.", null);
        }

        if (equation && !irrational)
        {
            string how = factors is [{ Power: > 1 } single] && numerator.Degree >= 1
                ? $"licznik przepisujemy pod mianownik (potęgi {Text(single.Polynomial)}), więc X(s) rozpada się na ułamki z tablicy (T5, T6), jak w zadaniu 5."
                : "najpierw postać ogólna z literami (A/(s − s₁) + …), stałe metodą residuów z podstawieniem, potem każdy ułamek z tablicy (T5, T6), jak w zadaniu 4.";
            return Choice(InverseMethod.PartialFractions, 4, "w równaniu różniczkowym X(s) rozkładamy na proste części: " + how, null);
        }

        return Choice(InverseMethod.Residues, 3, irrational
            ? "mianownik rozkłada się na czynniki liniowe z pierwiastkami niewymiernymi a ± b√d, więc liczymy residua funkcji F(s)·e^(st) w Q(√d), jak w zadaniach 1–2."
            : "mianownik jest iloczynem czynników liniowych (bieguny rzeczywiste, także wielokrotne), więc liczymy residua funkcji F(s)·e^(st), jak w zadaniach 1–2.", null);

        DecompositionChoice Choice(InverseMethod method, int rule, string reason, int? table)
        {
            List<InverseMethod> others = [];
            if (residuesWork && method != InverseMethod.Residues)
            {
                others.Add(InverseMethod.Residues);
            }

            if (fractionsWork && method is not (InverseMethod.PartialFractions or InverseMethod.CompletingSquare))
            {
                others.Add(complex ? InverseMethod.CompletingSquare : InverseMethod.PartialFractions);
            }

            return new DecompositionChoice(method, rule, Capitalize(before + reason), table, [.. others]);
        }
    }

    /// <summary>The methods for the parts of X(s) that came from the transformations of an equation, each inverted on its own (task 4).</summary>
    public static ImmutableArray<DecompositionChoice> ChooseParts(IEnumerable<RationalFunction> parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        return [.. parts.Select(part => Choose(part, LaplaceTaskKind.DifferentialEquation))];
    }

    // T2…T8: one linear factor (s − a)ⁿ over a constant, or s² + ω² over a constant or c·s.
    private static int? TableEntry(UnivariatePolynomial numerator, ImmutableArray<ExactFactor> factors)
    {
        if (factors is not [ExactFactor only])
        {
            return null;
        }

        bool atZero = only.Polynomial.Coefficients[1].IsZero;
        if (only.Polynomial.Degree == 1)
        {
            return numerator.Degree != 0 ? null : atZero ? only.Power switch { 1 => 2, 2 => 3, _ => 4 } : only.Power == 1 ? 5 : 6;
        }

        if (only.Kind != ExactFactorKind.ComplexPair || only.Power != 1 || !atZero)
        {
            return null;
        }

        return numerator.Degree == 0 ? 7 : numerator.Degree == 1 && numerator.Coefficients[1].IsZero ? 8 : null;
    }

    private static string Text(UnivariatePolynomial polynomial) => UnicodeFormatter.Format(DisplayBuilder.FromPolynomial(polynomial.ToPolynomial(Symbol.S)));

    private static string Capitalize(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];
}
