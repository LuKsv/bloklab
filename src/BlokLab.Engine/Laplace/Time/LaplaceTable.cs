// Kolekcje niezmienne, BigInteger; potem przestrzenie nazw projektu.
using System.Collections.Immutable;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// The table of transforms T1…T20 (docs/MATH.md §12.2, the only source of the numbers): the entries as written in the document,
/// the transform of each entry for given parameters, and the search of a term of a function of time in the table (LTR-006).
/// </summary>
// Tablica transformat T1–T20 i dopasowanie wyrazów; klasa statyczna.
public static class LaplaceTable
{
    // s.
    private static readonly RationalFunction S = RationalFunction.Of(Symbol.S);

    /// <summary>The entries T1…T20 in order, with the texts of the document.</summary>
    // Pozycje tablicy (oryginał i transformata).
    public static ImmutableArray<LaplaceTableEntry> Entries { get; } =
    [
        new(1, "δ(t)", "1"),
        new(2, "1(t)", "1/s"),
        new(3, "t", "1/s²"),
        new(4, "tⁿ", "n!/sⁿ⁺¹"),
        new(5, "e^(at)", "1/(s − a)"),
        new(6, "tⁿ·e^(at)", "n!/(s − a)ⁿ⁺¹"),
        new(7, "sin ωt", "ω/(s² + ω²)"),
        new(8, "cos ωt", "s/(s² + ω²)"),
        new(9, "e^(at)·sin ωt", "ω/((s − a)² + ω²)"),
        new(10, "e^(at)·cos ωt", "(s − a)/((s − a)² + ω²)"),
        new(11, "sinh bt", "b/(s² − b²)"),
        new(12, "cosh bt", "s/(s² − b²)"),
        new(13, "t·sin ωt", "2ωs/(s² + ω²)²"),
        new(14, "t·cos ωt", "(s² − ω²)/(s² + ω²)²"),
        new(15, "1(t − τ)", "e^(−τs)/s"),
        new(16, "δ(t − τ)", "e^(−τs)"),
        new(17, "sin ωt − ωt·cos ωt", "2ω³/(s² + ω²)²"),
        new(18, "e^(at)·sinh bt", "b/((s − a)² − b²)"),
        new(19, "e^(at)·cosh bt", "(s − a)/((s − a)² − b²)"),
        new(20, "(e^(at) − e^(bt))/(a − b), a ≠ b", "1/((s − a)(s − b))"),
    ];

    /// <summary>The entry with the given number (1…20).</summary>
    // Pozycja o numerze.
    public static LaplaceTableEntry Entry(int number)
    {
        // Numer co najmniej 1…
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);
        // …i najwyżej ostatni.
        ArgumentOutOfRangeException.ThrowIfGreaterThan(number, Entries.Length);
        // Pozycja.
        return Entries[number - 1];
    }

    /// <summary>
    /// The transform of entry <paramref name="number"/> written from the table for the given parameters (n, a, b, ω; τ only
    /// gives the delay). Without the factor e^(−τs).
    /// </summary>
    // Transformata pozycji z parametrami.
    public static RationalFunction TransformOf(int number, IReadOnlyList<TableParameter> parameters)
    {
        // Parametry nie null.
        ArgumentNullException.ThrowIfNull(parameters);
        // Funkcja lokalna: wartość parametru.
        RationalFunction P(string name) => parameters.FirstOrDefault(p => p.Name == name)?.Value
            ?? throw new ArgumentException($"T{number} needs the parameter {name}.", nameof(parameters));
        // Funkcja lokalna: n.
        int n() => (int)(ParamValue.AsNumber(P("n")) ?? throw new ArgumentException("n is a number.", nameof(parameters))).Numerator;
        // s − a.
        RationalFunction shifted() => S - P("a");
        // x² + ω².
        RationalFunction oscillating(RationalFunction x) => (x * x) + (P("ω") * P("ω"));
        // x² − b².
        RationalFunction hyperbolic(RationalFunction x) => (x * x) - (P("b") * P("b"));
        // Według numeru…
        RationalFunction result = number switch
        {
            // …δ: 1…
            1 or 16 => RationalFunction.One,
            // …skok: 1/s…
            2 or 15 => S.Inverse(),
            // …t: 1/s²…
            3 => S.Pow(2).Inverse(),
            // …tⁿ…
            4 => ParamValue.Of(Factorial(n())) / S.Pow(n() + 1),
            // …e^(at)…
            5 => shifted().Inverse(),
            // …tⁿe^(at)…
            6 => ParamValue.Of(Factorial(n())) / shifted().Pow(n() + 1),
            // …sin…
            7 => P("ω") / oscillating(S),
            // …cos…
            8 => S / oscillating(S),
            // …e·sin…
            9 => P("ω") / oscillating(shifted()),
            // …e·cos…
            10 => shifted() / oscillating(shifted()),
            // …sinh…
            11 => P("b") / hyperbolic(S),
            // …cosh…
            12 => S / hyperbolic(S),
            // …t·sin…
            13 => ParamValue.Of(2) * P("ω") * S / oscillating(S).Pow(2),
            // …t·cos…
            14 => ((S * S) - (P("ω") * P("ω"))) / oscillating(S).Pow(2),
            // …sin − ωt·cos…
            17 => ParamValue.Of(2) * P("ω").Pow(3) / oscillating(S).Pow(2),
            // …e·sinh…
            18 => P("b") / hyperbolic(shifted()),
            // …e·cosh…
            19 => shifted() / hyperbolic(shifted()),
            // …dwa bieguny…
            20 => ((S - P("a")) * (S - P("b"))).Inverse(),
            // …inne: błąd.
            _ => throw new ArgumentOutOfRangeException(nameof(number), "The table has entries T1…T20."),
        };
        // Uproszczona.
        return Surds.Reduce(result);
    }

    /// <summary>
    /// The entry that the term is directly (T1…T16, T18, T19; T17 and T20 are sums, used backwards) with its parameters and the
    /// transform of the term; null when the term needs a property first (e.g. t²·sin ωt, a delayed e^(a(t − τ)), δ′).
    /// </summary>
    // Dopasowanie wyrazu do tablicy albo null.
    public static TableMatch? Match(TimeExprTerm term)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(term);
        // Pozycja i parametry…
        (int Number, TableParameter[] Parameters)? found = term switch
        {
            // …impuls…
            TimeImpulse { Order: 0 } impulse => impulse.Delay.IsZero ? (1, []) : (16, [Tau(impulse.Delay)]),
            // …skok przesunięty…
            TimeWave { Delay.IsZero: false } wave => wave is { Power: 0, Shape: WaveShape.Plain } && wave.Rate.IsZero ? (15, [Tau(wave.Delay)]) : null,
            // …fala…
            TimeWave wave => MatchWave(wave),
            // …inne: brak.
            _ => null,
        };
        // Brak…
        if (found is not { } entry)
        {
            // …null.
            return null;
        }

        // Transformata razy współczynnik.
        RationalFunction transform = Surds.Reduce(term.Coefficient * TransformOf(entry.Number, entry.Parameters));
        // Dopasowanie.
        return new TableMatch(term, Entry(entry.Number), [.. entry.Parameters], new DelayedImage(transform, term.Delay));
    }

    // Pozycja dla fali.
    private static (int, TableParameter[])? MatchWave(TimeWave wave)
    {
        // Czy z e^(at).
        bool decaying = !wave.Rate.IsZero;
        // a.
        TableParameter a = new("a", wave.Rate);
        // n.
        TableParameter n = new("n", ParamValue.Of(wave.Power));
        // ω.
        TableParameter omega = new("ω", wave.Frequency);
        // b.
        TableParameter b = new("b", wave.Frequency);
        // Według kształtu, potęgi i e…
        return (wave.Shape, wave.Power, decaying) switch
        {
            // …T2…
            (WaveShape.Plain, 0, false) => (2, []),
            // …T3…
            (WaveShape.Plain, 1, false) => (3, []),
            // …T4…
            (WaveShape.Plain, _, false) => (4, [n]),
            // …T5…
            (WaveShape.Plain, 0, true) => (5, [a]),
            // …T6…
            (WaveShape.Plain, _, true) => (6, [n, a]),
            // …T7…
            (WaveShape.Sine, 0, false) => (7, [omega]),
            // …T8…
            (WaveShape.Cosine, 0, false) => (8, [omega]),
            // …T9…
            (WaveShape.Sine, 0, true) => (9, [a, omega]),
            // …T10…
            (WaveShape.Cosine, 0, true) => (10, [a, omega]),
            // …T11…
            (WaveShape.HyperbolicSine, 0, false) => (11, [b]),
            // …T12…
            (WaveShape.HyperbolicCosine, 0, false) => (12, [b]),
            // …T13…
            (WaveShape.Sine, 1, false) => (13, [omega]),
            // …T14…
            (WaveShape.Cosine, 1, false) => (14, [omega]),
            // …T18…
            (WaveShape.HyperbolicSine, 0, true) => (18, [a, b]),
            // …T19…
            (WaveShape.HyperbolicCosine, 0, true) => (19, [a, b]),
            // …inne: brak.
            _ => null,
        };
    }

    // Parametr τ.
    private static TableParameter Tau(BigRational delay) => new("τ", ParamValue.Of(delay));

    // n!.
    private static BigRational Factorial(int n) => new(Enumerable.Range(2, Math.Max(0, n - 1)).Aggregate(BigInteger.One, (product, k) => product * k));
}
