// Kolekcje niezmienne, BigInteger; potem przestrzenie nazw algebry i wzorów.
using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// Exact square roots of rational numbers in the solutions of equations (D26): √d (d square-free) is a reserved symbol
/// <c>r_sqrtd</c> inside <see cref="RationalFunction"/>, so every value is a + b√d with a and b rational functions of the
/// parameters. <see cref="Reduce(RationalFunction)"/> applies (√d)² = d and frees the denominator from √d, which makes the
/// form unique, so equality and zero are exact. For display the symbol becomes the root sign (<see cref="Rewrite"/>).
/// A root of an expression with parameters (ω with ω² = k/m) is a named symbol defined by <see cref="Define"/> while an
/// equation is solved; inside that scope it is reduced the same way.
/// </summary>
// Dokładne pierwiastki (√2, √(k/m)) jako symbole r z kwadratem; klasa statyczna.
public static class Surds
{
    // Przedrostek nazwy symbolu √d.
    private const string Prefix = "sqrt";

    // Pierwiastki zdefiniowane dla bieżącego zadania (osobno w każdym wątku).
    private static readonly AsyncLocal<ImmutableDictionary<Symbol, RationalFunction>?> Defined = new();

    /// <summary>
    /// Until the returned scope is disposed, every symbol of <paramref name="roots"/> is the positive root of its square
    /// (e.g. ω with ω² = k/m): <see cref="Reduce(RationalFunction)"/> applies the square.
    /// </summary>
    // Definiuje symbole pierwiastków do końca bloku using.
    public static IDisposable Define(IEnumerable<(Symbol Root, RationalFunction Square)> roots)
    {
        // Lista nie może być null.
        ArgumentNullException.ThrowIfNull(roots);
        // Poprzedni stan.
        ImmutableDictionary<Symbol, RationalFunction>? before = Defined.Value;
        // Nowy stan.
        ImmutableDictionary<Symbol, RationalFunction> now = before ?? ImmutableDictionary<Symbol, RationalFunction>.Empty;
        // Dla każdego pierwiastka…
        foreach ((Symbol root, RationalFunction square) in roots)
        {
            // …zapisujemy kwadrat.
            now = now.SetItem(root, square);
        }

        // Ustawiamy.
        Defined.Value = now;
        // Przywrócenie przy Dispose.
        return new Scope(before);
    }

    /// <summary>The square of a root symbol (d for √d, k/m for ω defined by <see cref="Define"/>), otherwise null.</summary>
    // Kwadrat symbolu albo null.
    public static RationalFunction? SquareOf(Symbol symbol)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(symbol);
        // √d…
        if (RadicandOf(symbol) is { } d)
        {
            // …d.
            return ParamValue.Of(new BigRational(d));
        }

        // Inaczej zdefiniowany albo null.
        return Defined.Value is { } defined && defined.TryGetValue(symbol, out RationalFunction? square) ? square : null;
    }

    /// <summary>The symbol of √<paramref name="radicand"/> (radicand square-free, at least 2).</summary>
    // Symbol √d.
    public static Symbol Of(BigInteger radicand) => new($"r_{Prefix}{radicand}");

    /// <summary>The radicand when <paramref name="symbol"/> is a square root, otherwise null.</summary>
    // d z symbolu √d albo null.
    public static BigInteger? RadicandOf(Symbol symbol)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(symbol);
        // Nazwa r_sqrt<d>.
        return symbol.Letter == 'r' && symbol.Number is null && symbol.Subscript is { } subscript && subscript.StartsWith(Prefix, StringComparison.Ordinal)
            && BigInteger.TryParse(subscript.AsSpan(Prefix.Length), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out BigInteger d) && d > 1
            ? d
            : null;
    }

    /// <summary>True when <paramref name="symbol"/> is a square root of a number, not a parameter.</summary>
    // Czy to √d.
    public static bool IsSurd(Symbol symbol) => RadicandOf(symbol) is not null;

    /// <summary>True when <paramref name="symbol"/> is a root: of a number or defined by <see cref="Define"/>.</summary>
    // Czy to pierwiastek (√d albo zdefiniowany).
    public static bool IsRoot(Symbol symbol) => SquareOf(symbol) is not null;

    /// <summary>√<paramref name="square"/> for a non-negative rational: rational when it is a square, otherwise k·√d with d square-free.</summary>
    // Dokładny pierwiastek liczby: k√d.
    public static RationalFunction Sqrt(BigRational square)
    {
        // Nieujemna.
        ArgumentOutOfRangeException.ThrowIfNegative(square.Sign);
        // √(p/q) = √(pq)/q, √(pq) = k√d.
        BigInteger product = square.Numerator * square.Denominator;
        // k i d.
        (BigInteger k, BigInteger d) = SquareFree(product);
        // k/q.
        RationalFunction outside = ParamValue.Of(new BigRational(k, square.Denominator));
        // Z √d albo bez.
        return d.IsOne ? outside : outside * RationalFunction.Of(Of(d));
    }

    /// <summary>The value with (√d)² = d applied and no root in the denominator; unchanged when it has no roots.</summary>
    // Usuwa pierwiastki z mianownika i potęgi z licznika.
    public static RationalFunction Reduce(RationalFunction value)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(value);
        // Pierwiastki w wartości.
        (Symbol Root, RationalFunction Square)[] roots = [.. value.Variables.Select(v => (Root: v, Square: SquareOf(v))).Where(p => p.Square is not null).Select(p => (p.Root, p.Square!))];
        // Brak…
        if (roots.Length == 0)
        {
            // …bez zmian.
            return value;
        }

        // Dla każdego pierwiastka…
        foreach ((Symbol root, RationalFunction square) in roots)
        {
            // (N)/(a + b·r) · (a − b·r)/(a − b·r) = N(a − b·r)/(a² − b²·r²).
            (RationalFunction a, RationalFunction b) = Split(value.Denominator, root, square);
            // …jest w mianowniku…
            if (!b.IsZero)
            {
                // …sprzężenie…
                RationalFunction conjugate = a - (b * RationalFunction.Of(root));
                // …mnożymy licznik i mianownik.
                value = (RationalFunction.FromPolynomial(value.Numerator) * conjugate) / ((a * a) - (b * b * square));
            }
        }

        // Dla każdego pierwiastka…
        foreach ((Symbol root, RationalFunction square) in roots)
        {
            // …części parzysta i nieparzysta…
            (RationalFunction even, RationalFunction odd) = Split(value.Numerator, root, square);
            // …r² zamienione na kwadrat.
            value = (even + (odd * RationalFunction.Of(root))) / RationalFunction.FromPolynomial(value.Denominator);
        }

        // Wynik.
        return value;
    }

    /// <summary>
    /// The value for display: B·r with r a root defined by <see cref="Define"/> is shown as (B·r²)/r when that is
    /// simpler, e.g. ζω_d/(ω(1 − ζ²)) as ζω/ω_d. Not for computing (the result is not reduced).
    /// </summary>
    // Postać do pokazania (pierwiastek przeniesiony do mianownika, gdy krócej).
    public static RationalFunction ForDisplay(RationalFunction value)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(value);
        // Brak definicji…
        if (Defined.Value is not { } defined)
        {
            // …bez zmian.
            return value;
        }

        // Dla każdego zdefiniowanego…
        foreach ((Symbol root, RationalFunction square) in defined)
        {
            // …części…
            (RationalFunction even, RationalFunction odd) = Split(value.Numerator, root, RationalFunction.One);
            // …nie sam składnik z r…
            if (!even.IsZero || odd.IsZero || value.Denominator.Degree(root) > 0)
            {
                // …pomijamy.
                continue;
            }

            // …współczynnik…
            RationalFunction b = odd / RationalFunction.FromPolynomial(value.Denominator);
            // …odwrotna postać…
            RationalFunction inverse = b * square;
            // …krótsza…
            if (Size(inverse) < Size(b))
            {
                // …b·q/r.
                return new RationalFunction(inverse.Numerator, inverse.Denominator * Polynomial.Of(root));
            }
        }

        // Bez zmian.
        return value;
    }

    // Rozmiar wartości (liczba wyrazów).
    private static int Size(RationalFunction value) => value.Numerator.Terms.Count + value.Denominator.Terms.Count;

    /// <summary>The polynomial in s with every coefficient reduced.</summary>
    // Upraszcza współczynniki wielomianu.
    public static ParamPolynomial Reduce(ParamPolynomial polynomial)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Tylko gdy są pierwiastki.
        return polynomial.Ascending.Any(c => c.Variables.Any(IsRoot)) ? ParamPolynomial.FromAscending(polynomial.Ascending.Select(Reduce)) : polynomial;
    }

    /// <summary>True when the value has only roots and numbers (√2, 1 + √3): it is never zero unless it is 0.</summary>
    // Czy wielomian to liczba z pierwiastkami.
    public static bool IsNumberWithRoots(Polynomial polynomial)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Same pierwiastki.
        return polynomial.Variables.All(IsRoot);
    }

    /// <summary>The display tree with every root symbol shown as √d.</summary>
    // Zamienia symbole √d na znak pierwiastka we wzorze.
    public static MathNode Rewrite(MathNode node) =>
        MathNodeMap.Map(node, leaf => leaf is MathNode.Symbol { Letter: "r", Subscript: { } sub } && sub.StartsWith(Prefix, StringComparison.Ordinal)
            && BigInteger.TryParse(sub.AsSpan(Prefix.Length), System.Globalization.CultureInfo.InvariantCulture, out BigInteger d)
                ? new MathNode.Root(new MathNode.Number(new BigRational(d)))
                : null);

    // Σ cₖ·rᵏ = (Σ c₂ⱼ·qʲ) + (Σ c₂ⱼ₊₁·qʲ)·r with q = r².
    private static (RationalFunction Even, RationalFunction Odd) Split(Polynomial polynomial, Symbol root, RationalFunction square)
    {
        // Współczynniki przy potęgach r.
        IReadOnlyList<Polynomial> parts = [.. polynomial.CoefficientsIn(root).Reverse()];
        // Brak…
        if (parts.Count == 0)
        {
            // …zero.
            return (RationalFunction.Zero, RationalFunction.Zero);
        }

        // Parzysta.
        RationalFunction even = RationalFunction.Zero;
        // Nieparzysta.
        RationalFunction odd = RationalFunction.Zero;
        // Potęga kwadratu.
        RationalFunction power = RationalFunction.One;
        // Co dwie potęgi…
        for (int k = 0; k < parts.Count; k += 2)
        {
            // …parzysta…
            even += RationalFunction.FromPolynomial(parts[k]) * power;
            // …jest nieparzysta…
            if (k + 1 < parts.Count)
            {
                // …dodajemy.
                odd += RationalFunction.FromPolynomial(parts[k + 1]) * power;
            }

            // …następna potęga.
            power *= square;
        }

        // Wynik.
        return (even, odd);
    }

    // n = k²·d with d square-free (trial division; a large prime factor left over stays in d).
    private static (BigInteger K, BigInteger D) SquareFree(BigInteger n)
    {
        // k.
        BigInteger k = BigInteger.One;
        // d.
        BigInteger d = BigInteger.One;
        // Reszta.
        BigInteger rest = n;
        // Dla dzielników do miliona…
        for (BigInteger p = 2; p * p <= rest && p < 1_000_000; p += p == 2 ? 1 : 2)
        {
            // …krotność…
            int count = 0;
            // …dzielimy…
            while ((rest % p).IsZero)
            {
                // …ile razy…
                rest /= p;
                // …liczymy.
                count++;
            }

            // …połowa do k…
            k *= BigInteger.Pow(p, count / 2);
            // …nieparzysta…
            if (count % 2 == 1)
            {
                // …do d.
                d *= p;
            }
        }

        // Pierwiastek reszty.
        BigInteger root = IntegerSquareRoot(rest);
        // Kwadrat…
        if (root * root == rest)
        {
            // …do k…
            k *= root;
        }
        // …inaczej…
        else
        {
            // …do d.
            d *= rest;
        }

        // Wynik.
        return (k, d);
    }

    // Całkowity pierwiastek kwadratowy.
    private static BigInteger IntegerSquareRoot(BigInteger n)
    {
        // 0 albo 1…
        if (n < 2)
        {
            // …ona sama.
            return n;
        }

        // Newton's method on integers (no floating point in the symbolic part).
        BigInteger x = n;
        // Przybliżenie.
        BigInteger y = (x + 1) / 2;
        // Dopóki maleje…
        while (y < x)
        {
            // …dalej…
            x = y;
            // …krok.
            y = (x + (n / x)) / 2;
        }

        // Wynik.
        return x;
    }

    // Zakres definicji; przywraca poprzedni stan.
    private sealed class Scope(ImmutableDictionary<Symbol, RationalFunction>? before) : IDisposable
    {
        // Przywrócenie.
        public void Dispose() => Defined.Value = before;
    }
}
