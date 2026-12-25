// Kolekcje niezmienne; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Laplace.Time;

// Przestrzeń nazw transformaty odwrotnej.
namespace BlokLab.Engine.Laplace.Inverse;

/// <summary>
/// The choice of the method of the inverse transform as a student makes it (docs/MATH.md §12.8, docs/STYL.md, LTR-022): the table
/// directly for one entry, completing the square for a quadratic with Δ &lt; 0, the residues of F(s)e^(st) for linear factors
/// (tasks 1–2), partial fractions with every part from the table in a differential equation (tasks 4–5), complex pairs in a higher
/// degree by complex residues or quadratic factors, and numeric poles when the denominator does not factor exactly. Every choice
/// says why and which other methods the user may pick (the second one is used for the check).
/// </summary>
// Wybór metody transformaty odwrotnej z uzasadnieniem; klasa statyczna.
public static class DecompositionStrategy
{
    /// <summary>The names of the rules of docs/MATH.md §12.8, rule 1 first.</summary>
    // Nazwy reguł wyboru.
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
    // Wybiera metodę dla funkcji.
    public static DecompositionChoice Choose(RationalFunction function, LaplaceTaskKind kind = LaplaceTaskKind.Inverse)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(function);
        // Czy to zadanie z równaniem.
        bool equation = kind is LaplaceTaskKind.DifferentialEquation or LaplaceTaskKind.EquationSystem;
        // Zero…
        if (function.IsZero)
        {
            // …zero.
            return new DecompositionChoice(InverseMethod.Table, 1, "F(s) = 0, więc f(t) = 0.", null, []);
        }

        // Parametry w liczniku.
        bool letters = function.Numerator.Variables.Any(symbol => symbol != Symbol.S);
        // Parametry w mianowniku…
        if (function.Denominator.Variables.Any(symbol => symbol != Symbol.S) || (letters && function.Numerator.Degree(Symbol.S) > 0))
        {
            // …ułamki z literami.
            return new DecompositionChoice(InverseMethod.PartialFractions, 4,
                "Funkcja zależy od parametrów: rozkładamy ją na ułamki proste z literami, stałe wyznaczamy przez podstawienie, a parametry zostają w wyniku.", null, []);
        }

        // A numerator with parameters but without s is only a constant in front of the fraction.
        UnivariatePolynomial numerator = letters ? UnivariatePolynomial.FromCoefficients([BigRational.One]) : UnivariatePolynomial.FromPolynomial(function.Numerator, Symbol.S);
        // Mianownik.
        UnivariatePolynomial denominator = UnivariatePolynomial.FromPolynomial(function.Denominator, Symbol.S);
        // Dopisek przed uzasadnieniem.
        string before = string.Empty;
        // Funkcja niewłaściwa…
        if (numerator.Degree >= denominator.Degree)
        {
            // …reszta…
            _ = numerator.DivideWithRemainder(denominator, out UnivariatePolynomial rest);
            // …brak…
            if (rest.IsZero)
            {
                // …wielomian: tablica.
                return new DecompositionChoice(InverseMethod.Table, 1, "Tablica wprost: F(s) jest wielomianem, więc oryginał to same impulsy δ(t), δ′(t), … (T1 i pochodne).", 1, []);
            }

            // …dopisek o dzieleniu…
            before = "Stopień licznika nie jest mniejszy od stopnia mianownika, więc najpierw dzielimy wielomiany; część całkowita daje impulsy (T1). Dla reszty: ";
            // …reszta jako licznik.
            numerator = rest;
        }

        // Rozkład mianownika.
        ExactFactorization factorization = ExactFactorization.Of(denominator.Monic());
        // Czynniki.
        ImmutableArray<ExactFactor> factors = factorization.Factors;
        // Nie dokładny…
        if (!factorization.IsExact)
        {
            // …czynnik…
            string inexact = string.Join(", ", factors.Where(factor => !factor.IsExact).Select(factor => Text(factor.Polynomial)));
            // …przybliżenie.
            return new DecompositionChoice(InverseMethod.Approximate, 6, Capitalize(before
                + $"czynnik {inexact} nie rozkłada się dokładnie na czynniki stopnia co najwyżej 2, więc bieguny liczymy numerycznie, a wynik jest oznaczony jako przybliżony (4 cyfry znaczące)."), null, []);
        }

        // Para zespolona.
        bool complex = factors.Any(factor => factor.Kind == ExactFactorKind.ComplexPair);
        // Pierwiastki niewymierne.
        bool irrational = factors.Any(factor => factor.Kind == ExactFactorKind.IrrationalRealRoots);
        // Wielokrotna para zespolona.
        bool multipleComplex = factors.Any(factor => factor.Kind == ExactFactorKind.ComplexPair && factor.Power > 1);

        // The residue formula is used for every simple pole and for multiple real rational ones; partial fractions with the table
        // need factors with rational coefficients whose roots are rational or complex (a complex pair at most twice).
        bool residuesWork = factors.All(factor => factor.Polynomial.Degree == 1 || factor.Power == 1);
        // Czy działają ułamki proste.
        bool fractionsWork = !irrational && factors.All(factor => factor.Kind != ExactFactorKind.ComplexPair || factor.Power <= 2);

        // Pozycja tablicy…
        if (TableEntry(numerator, factors) is { } entry)
        {
            // …pozycja…
            LaplaceTableEntry row = LaplaceTable.Entry(entry);
            // …tablica.
            return Choice(InverseMethod.Table, 1,
                $"tablica wprost: po wyciągnięciu stałej F(s) jest pozycją {row.Label} tablicy ({row.Transform} ↔ {row.Original}), więc oryginał odczytujemy bez rachunku.", entry);
        }

        // Jeden trójmian…
        if (factors is [{ Kind: ExactFactorKind.ComplexPair, Power: 1 } quadratic])
        {
            // …dopełnienie do kwadratu.
            return Choice(InverseMethod.CompletingSquare, 2,
                $"mianownik {Text(quadratic.Polynomial)} to trójmian z Δ < 0 (bieguny zespolone), więc dopełniamy go do kwadratu i korzystamy z tablicy (T9, T10 z W2), jak w zadaniu 6.", null);
        }

        // Para zespolona w równaniu albo wielokrotna…
        if (complex && (equation || multipleComplex))
        {
            // …dopełnienie.
            return Choice(InverseMethod.CompletingSquare, 5, multipleComplex
                ? "mianownik ma wielokrotną parę biegunów zespolonych, więc rozkładamy go na trójmiany i korzystamy z tablicy (T13, T14 z W2)."
                : "mianownik wyższego stopnia ma parę biegunów zespolonych; w równaniu X(s) rozkładamy na ułamki proste, trójmian dopełniamy do kwadratu, a każdą część bierzemy z tablicy.", null);
        }

        // Para zespolona…
        if (complex)
        {
            // …residua.
            return Choice(InverseMethod.Residues, 5,
                "mianownik wyższego stopnia ma parę biegunów zespolonych, więc liczymy residua także w biegunach zespolonych (para sprzężona daje 2·Re), z dokładnymi liczbami.", null);
        }

        // Równanie bez niewymiernych…
        if (equation && !irrational)
        {
            // …opis…
            string how = factors is [{ Power: > 1 } single] && numerator.Degree >= 1
                ? $"licznik przepisujemy pod mianownik (potęgi {Text(single.Polynomial)}), więc X(s) rozpada się na ułamki z tablicy (T5, T6), jak w zadaniu 5."
                : "najpierw postać ogólna z literami (A/(s − s₁) + …), stałe metodą residuów z podstawieniem, potem każdy ułamek z tablicy (T5, T6), jak w zadaniu 4.";
            // …ułamki proste.
            return Choice(InverseMethod.PartialFractions, 4, "w równaniu różniczkowym X(s) rozkładamy na proste części: " + how, null);
        }

        // Inaczej residua.
        return Choice(InverseMethod.Residues, 3, irrational
            ? "mianownik rozkłada się na czynniki liniowe z pierwiastkami niewymiernymi a ± b√d, więc liczymy residua funkcji F(s)·e^(st) w Q(√d), jak w zadaniach 1–2."
            : "mianownik jest iloczynem czynników liniowych (bieguny rzeczywiste, także wielokrotne), więc liczymy residua funkcji F(s)·e^(st), jak w zadaniach 1–2.", null);

        // Funkcja lokalna: wybór z innymi możliwymi metodami.
        DecompositionChoice Choice(InverseMethod method, int rule, string reason, int? table)
        {
            // Inne metody.
            List<InverseMethod> others = [];
            // Residua działają…
            if (residuesWork && method != InverseMethod.Residues)
            {
                // …dodajemy.
                others.Add(InverseMethod.Residues);
            }

            // Ułamki działają…
            if (fractionsWork && method is not (InverseMethod.PartialFractions or InverseMethod.CompletingSquare))
            {
                // …dodajemy.
                others.Add(complex ? InverseMethod.CompletingSquare : InverseMethod.PartialFractions);
            }

            // Wybór.
            return new DecompositionChoice(method, rule, Capitalize(before + reason), table, [.. others]);
        }
    }

    /// <summary>The methods for the parts of X(s) that came from the transformations of an equation, each inverted on its own (task 4).</summary>
    // Wybór dla kilku części.
    public static ImmutableArray<DecompositionChoice> ChooseParts(IEnumerable<RationalFunction> parts)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(parts);
        // Każda część.
        return [.. parts.Select(part => Choose(part, LaplaceTaskKind.DifferentialEquation))];
    }

    // T2…T8: one linear factor (s − a)ⁿ over a constant, or s² + ω² over a constant or c·s.
    private static int? TableEntry(UnivariatePolynomial numerator, ImmutableArray<ExactFactor> factors)
    {
        // Nie jeden czynnik…
        if (factors is not [ExactFactor only])
        {
            // …brak.
            return null;
        }

        // Czy biegun w zerze.
        bool atZero = only.Polynomial.Coefficients[1].IsZero;
        // Liniowy…
        if (only.Polynomial.Degree == 1)
        {
            // …T2–T6.
            return numerator.Degree != 0 ? null : atZero ? only.Power switch { 1 => 2, 2 => 3, _ => 4 } : only.Power == 1 ? 5 : 6;
        }

        // Nie s² + ω²…
        if (only.Kind != ExactFactorKind.ComplexPair || only.Power != 1 || !atZero)
        {
            // …brak.
            return null;
        }

        // T7 albo T8.
        return numerator.Degree == 0 ? 7 : numerator.Degree == 1 && numerator.Coefficients[1].IsZero ? 8 : null;
    }

    // Wielomian jako tekst.
    private static string Text(UnivariatePolynomial polynomial) => UnicodeFormatter.Format(DisplayBuilder.FromPolynomial(polynomial.ToPolynomial(Symbol.S)));

    // Wielka litera na początku.
    private static string Capitalize(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];
}
