// Biblioteki: algebra i wyświetlanie wzorów.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Electrical;

// Przestrzeń nazw działu mechanicznego.
namespace BlokLab.Engine.Mechanical;

/// <summary>
/// The names of the signals of a mechanical system in formulas: h₂, ḣ₂, ḧ₂, v_h, φ, F_k in time and H₂(s), V_h(s), Φ(s) in s,
/// and the operator polynomials applied to a signal (m·ḧ + b·ḣ + k·h).
/// </summary>
// Nazwy sygnałów układu mechanicznego we wzorach.
internal static class MechanicalSignals
{
    /// <summary>The variable s.</summary>
    // Symbol s.
    public static MathNode SNode { get; } = new MathNode.Symbol("s");

    /// <summary>G(s).</summary>
    // G(s).
    public static MathNode G { get; } = new MathNode.Function("G", SNode);

    /// <summary>A symbol written with its subscript (h2 → h₂); dots: 0 the signal, 1 the first, 2 the second derivative.</summary>
    // Symbol z kropkami pochodnych.
    public static MathNode Dotted(string name, int dots = 0)
    {
        // Symbol z nazwy (h2 → h₂), inaczej sama nazwa.
        MathNode.Symbol symbol = Symbol.TryCreate(name, out Symbol? parsed, out _) ? MathNode.FromSymbol(parsed) : new MathNode.Symbol(name);
        // Rodzaj pochodnej.
        return dots switch
        {
            // Sam sygnał.
            0 => symbol,
            // Kropka.
            1 => symbol with { Letter = WithMark(symbol.Letter, "ȧḃċḋėḟġḣṁṅȯṗṙṡṫẇẋẏż", "abcdefghmnoprstwxyz", '̇') },
            // Dwie kropki.
            2 => symbol with { Letter = WithMark(symbol.Letter, "äëḧïöẗüẅẍÿ", "aehiotuwxy", '̈') },
            // Wyższe pochodne w zapisie Leibniza.
            _ => new MathNode.Derivative(symbol, dots, DerivativeNotation.Leibniz),
        };
    }

    // Litera z kropką: gotowy znak, gdy istnieje, inaczej znak łączący.
    private static string WithMark(string letter, string marked, string plain, char mark) =>
        // Jedna litera z tabeli albo litera ze znakiem łączącym.
        letter.Length == 1 && plain.IndexOf(letter[0], StringComparison.Ordinal) is var index and >= 0 ? marked[index].ToString() : letter + mark;

    /// <summary>The name of the transform of a point: h2 → H_2, y → Y.</summary>
    // Nazwa transformaty punktu.
    public static string Capital(string name) => name.Length > 1 ? $"{char.ToUpperInvariant(name[0])}_{name[1..].TrimStart('_')}" : char.ToUpperInvariant(name[0]).ToString();

    /// <summary>The transform of a signal: H_2(s).</summary>
    // Transformata sygnału.
    public static MathNode Transform(string name) => new MathNode.Function(name, SNode);

    /// <summary>The time signal of the input with its derivatives.</summary>
    // Sygnał wejścia w czasie.
    public static MathNode InputSignal(MechanicalInput input, int dots = 0) => input.Kind switch
    {
        // Przemieszczenie punktu.
        MechanicalInputKind.Displacement => Dotted(input.Point, dots),
        // Prędkość punktu.
        MechanicalInputKind.Velocity => Dotted("v_" + input.Point, dots),
        // Siła.
        _ => Dotted(input.Name, dots),
    };

    /// <summary>The name of the transform of the input: X, V_u, F.</summary>
    // Nazwa transformaty wejścia.
    public static string InputName(MechanicalInput input) => input.Kind switch
    {
        // Przemieszczenie.
        MechanicalInputKind.Displacement => Capital(input.Point),
        // Prędkość.
        MechanicalInputKind.Velocity => "V_" + input.Point,
        // Siła.
        _ => input.Name,
    };

    /// <summary>The time signal of the output with its derivatives.</summary>
    // Sygnał wyjścia w czasie.
    public static MathNode OutputSignal(MechanicalOutput output, int dots = 0) => output.Kind switch
    {
        // Przemieszczenie.
        MechanicalOutputKind.Displacement => Dotted(output.Target, dots),
        // Prędkość.
        MechanicalOutputKind.Velocity => Dotted("v_" + output.Target, dots),
        // Kąt.
        MechanicalOutputKind.Angle => Dotted("φ", dots),
        // Siła w elemencie.
        _ => Dotted("F_" + output.Target, dots),
    };

    /// <summary>The name of the transform of the output: Y, V_h, Φ, F_k.</summary>
    // Nazwa transformaty wyjścia.
    public static string OutputName(MechanicalOutput output) => output.Kind switch
    {
        // Przemieszczenie.
        MechanicalOutputKind.Displacement => Capital(output.Target),
        // Prędkość.
        MechanicalOutputKind.Velocity => "V_" + output.Target,
        // Kąt.
        MechanicalOutputKind.Angle => "Φ",
        // Siła.
        _ => "F_" + output.Target,
    };

    /// <summary>The name of the force of a part: F_k1.</summary>
    // Siła elementu.
    public static MathNode ForceOf(MechanicalPart part) => new MathNode.Symbol("F", part.Name);

    /// <summary>The value of a part as a factor (k, 2b, 1/2).</summary>
    // Wartość elementu jako czynnik.
    public static MathNode Times(RationalFunction value, MathNode node) => CircuitLoopTransfer.Times(value, node);

    /// <summary>The operator polynomial P(s) applied to a signal: Σ pₙ·y⁽ⁿ⁾, the highest derivative first.</summary>
    // Wielomian operatorowy działający na sygnał.
    public static MathNode Apply(RationalFunction polynomial, Func<int, MathNode> signal)
    {
        // Wspólny mianownik współczynników.
        Polynomial common = polynomial.Denominator;
        // Współczynniki od najwyższej potęgi s.
        IReadOnlyList<Polynomial> coefficients = polynomial.Numerator.CoefficientsIn(Symbol.S);
        // Wyrazy.
        List<MathNode.SumTerm> terms = [];
        // Każda potęga.
        for (int index = 0; index < coefficients.Count; index++)
        {
            // Potęga s.
            int power = coefficients.Count - 1 - index;
            // Współczynnik.
            RationalFunction value = RationalFunction.FromPolynomial(coefficients[index]) / RationalFunction.FromPolynomial(common);
            // Pomijamy zera.
            if (value.IsZero)
            {
                // Następny wyraz.
                continue;
            }

            // Wyraz z pochodną.
            terms.Add(new MathNode.SumTerm(false, Times(value, signal(power))));
        }

        // Jeden wyraz albo suma (zero, gdy brak).
        return terms switch
        {
            // Brak wyrazów.
            [] => new MathNode.Number(BigRational.Zero),
            // Jeden wyraz.
            [var single] => single.Node,
            // Suma.
            _ => MathNode.SumOf(terms),
        };
    }

    /// <summary>The leading coefficient of a polynomial in s.</summary>
    // Współczynnik przy najwyższej potędze s.
    public static RationalFunction Leading(RationalFunction polynomial) =>
        // Pierwszy współczynnik przez mianownik.
        RationalFunction.FromPolynomial(polynomial.Numerator.CoefficientsIn(Symbol.S)[0]) / RationalFunction.FromPolynomial(polynomial.Denominator);
}
