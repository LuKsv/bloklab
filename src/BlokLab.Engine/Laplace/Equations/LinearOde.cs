// Kolekcje niezmienne; potem przestrzenie nazw algebry i wzorów.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// A linear differential equation with constant coefficients as the user typed it: the terms of both sides kept in their
/// order (for showing the work) and the equation in the normal form <c>aₙx⁽ⁿ⁾ + … + a₀x = f(t)</c> (for solving).
/// The coefficients may hold parameters (constants such as R, L, ω).
/// </summary>
// Liniowe równanie różniczkowe o stałych współczynnikach (lewa = prawa strona).
public sealed class LinearOde
{
    /// <summary>Creates the equation.</summary>
    /// <param name="unknown">The name of the unknown function (<c>x</c>, <c>y</c>, <c>i_L</c>).</param>
    /// <param name="left">The terms of the left side.</param>
    /// <param name="right">The terms of the right side.</param>
    /// <param name="notation">How the derivatives were written (primes or Leibniz).</param>
    /// <exception cref="ArgumentException">There is no derivative of the unknown after combining the sides.</exception>
    // Konstruktor: zbiera współczynniki, wymuszenie i sygnały przesunięte.
    public LinearOde(string unknown, IEnumerable<OdeTerm> left, IEnumerable<OdeTerm> right, DerivativeNotation notation = DerivativeNotation.Prime)
    {
        // Niewiadoma niepusta.
        ArgumentException.ThrowIfNullOrEmpty(unknown);
        // Lewa strona nie może być null.
        ArgumentNullException.ThrowIfNull(left);
        // Prawa strona nie może być null.
        ArgumentNullException.ThrowIfNull(right);
        // Niewiadoma.
        Unknown = unknown;
        // Lewa strona.
        Left = [.. left];
        // Prawa strona.
        Right = [.. right];
        // Zapis pochodnych.
        Notation = notation;
        // Najwyższy rząd pochodnej niewiadomej.
        int highest = Left.Concat(Right).Where(t => t.IsUnknown).Select(t => t.Order).DefaultIfEmpty(-1).Max();
        // Tablica współczynników…
        var coefficients = new RationalFunction[Math.Max(0, highest + 1)];
        // …na zero.
        Array.Fill(coefficients, RationalFunction.Zero);
        // Wyrazy z niewiadomą po lewej…
        foreach (OdeTerm term in Left.Where(t => t.IsUnknown && !t.IsIntegral))
        {
            // …dodajemy.
            coefficients[term.Order] += term.Coefficient;
        }

        // Po prawej…
        foreach (OdeTerm term in Right.Where(t => t.IsUnknown && !t.IsIntegral))
        {
            // …odejmujemy (przenosimy na lewo).
            coefficients[term.Order] -= term.Coefficient;
        }

        // Współczynnik przy całce ∫₀ᵗ x dτ (lewa minus prawa).
        Integral = Left.Where(t => t.IsIntegral).Aggregate(RationalFunction.Zero, (sum, t) => sum + t.Coefficient)
            - Right.Where(t => t.IsIntegral).Aggregate(RationalFunction.Zero, (sum, t) => sum + t.Coefficient);
        // Rząd równania.
        int order = Array.FindLastIndex(coefficients, c => !c.IsZero);
        // Brak pochodnej (z całką wystarczy sama niewiadoma)…
        if (order < (Integral.IsZero ? 1 : 0))
        {
            // …błąd.
            throw new ArgumentException("The equation has no derivative of the unknown.", nameof(left));
        }

        // Współczynniki do rzędu.
        Coefficients = [.. coefficients.Take(order + 1)];
        // Parametry równania (posortowane).
        Parameters = [.. Left.Concat(Right)
            .SelectMany(t => t.Known is { } known ? [t.Coefficient, known.Rate, known.Frequency] : new[] { t.Coefficient })
            .SelectMany(v => v.Variables)
            .Distinct()
            .Order(SymbolOrder.Comparer)
            .Select(v => v.Name)];
        // Wymuszenie: znane sygnały prawej minus lewej strony.
        Forcing = TimeCalculus.Combine(
            Right.Where(t => !t.IsUnknown && !t.IsShifted).Select(t => t.KnownWithCoefficient!)
                .Concat(Left.Where(t => !t.IsUnknown && !t.IsShifted).Select(t => Negate(t.KnownWithCoefficient!))));
        // Sygnały przesunięte w czasie.
        var shifted = new List<ShiftedInput>();
        // Dla każdego takiego wyrazu (lewa ze znakiem minus)…
        foreach ((OdeTerm term, RationalFunction sign) in Right.Select(t => (t, RationalFunction.One)).Concat(Left.Select(t => (t, -RationalFunction.One))).Where(p => p.Item1.IsShifted))
        {
            // …już jest z tym opóźnieniem…
            int index = shifted.FindIndex(s => s.Delay == term.Delay!.Value && s.Impulse == term.Impulse);
            // …wartość ze znakiem…
            RationalFunction value = term.Coefficient * sign;
            // …nowy…
            if (index < 0)
            {
                // …dodajemy…
                shifted.Add(new ShiftedInput(value, term.Delay!.Value, term.Impulse));
            }
            // …albo…
            else
            {
                // …sumujemy.
                shifted[index] = shifted[index] with { Coefficient = shifted[index].Coefficient + value };
            }
        }

        // Niezerowe, posortowane.
        Shifted = [.. shifted.Where(s => !s.Coefficient.IsZero).OrderBy(s => s.Delay).ThenBy(s => s.Impulse)];
    }

    /// <summary>The coefficient of the integral ∫₀ᵗ x(τ)dτ moved to the left side; zero for a differential equation (LRR-016).</summary>
    // Współczynnik przy całce (zero: zwykłe równanie różniczkowe).
    public RationalFunction Integral { get; }

    /// <summary>The name of the unknown function.</summary>
    // Nazwa niewiadomej.
    public string Unknown { get; }

    /// <summary>The trigonometric identities used to turn products into sums while reading (<c>sin t·cos t = ½ sin 2t</c>).</summary>
    // Tożsamości do pokazania.
    public ImmutableArray<MathNode> Identities { get; init; } = [];

    /// <summary>The named input signals used on the right side (<c>u = 1(t)</c> with <c>u′ + u</c>), sorted by name (LRR-014).</summary>
    // Sygnały wejściowe (posortowane po nazwie).
    public ImmutableArray<OdeInput> Inputs { get; init; } = [];

    /// <summary>The terms of the left side as typed.</summary>
    // Wyrazy lewej strony.
    public ImmutableArray<OdeTerm> Left { get; }

    /// <summary>The terms of the right side as typed.</summary>
    // Wyrazy prawej strony.
    public ImmutableArray<OdeTerm> Right { get; }

    /// <summary>How the derivatives were written.</summary>
    // Zapis pochodnych.
    public DerivativeNotation Notation { get; }

    /// <summary>The coefficients <c>a₀ … aₙ</c> of the normal form (index = order of the derivative); the last is not zero.</summary>
    // Współczynniki przy pochodnych.
    public ImmutableArray<RationalFunction> Coefficients { get; }

    /// <summary>The right side <c>f(t)</c> of the normal form (known terms moved to the right), without delayed steps and impulses.</summary>
    // Wymuszenie.
    public ImmutableArray<ParamTimeTerm> Forcing { get; }

    /// <summary>The delayed steps <c>c·1(t − τ)</c> and impulses <c>c·δ(t − τ)</c> of the right side, by growing τ.</summary>
    // Sygnały przesunięte.
    public ImmutableArray<ShiftedInput> Shifted { get; }

    /// <summary>The same equation without delayed steps and impulses (the part solved by the table).</summary>
    // Równanie bez sygnałów przesuniętych.
    public LinearOde WithoutShifted() =>
        Shifted.IsEmpty ? this : new LinearOde(Unknown, Left.Where(t => !t.IsShifted), Right.Where(t => !t.IsShifted), Notation) { Identities = Identities, Inputs = Inputs };

    /// <summary>The names of the parameters (letters other than the unknown and t), in the symbolic order.</summary>
    // Parametry.
    public ImmutableArray<string> Parameters { get; }

    /// <summary>
    /// The parameters named like a function of time (one small letter x, y, z, u, v, w, i, q): in <c>x' + y = 0</c> the y is
    /// taken as a constant, though the student usually meant a second unknown.
    /// </summary>
    // Parametry o nazwach jak funkcje.
    public ImmutableArray<string> FunctionLikeParameters => [.. Parameters.Where(name => name is "x" or "y" or "z" or "u" or "v" or "w" or "i" or "q")];

    /// <summary>The order of the equation (the highest derivative).</summary>
    // Rząd.
    public int Order => Coefficients.Length - 1;

    /// <summary>The name of the transform of the unknown: <c>x</c> → <c>X</c>, <c>i_L</c> → <c>I_L</c>.</summary>
    // Nazwa transformaty (wielka litera).
    public string TransformName => char.ToUpperInvariant(Unknown[0]) + Unknown[1..];

    /// <summary>The unknown as a symbol (<c>i_L</c> gets the subscript L).</summary>
    // Symbol niewiadomej.
    public MathNode UnknownSymbol => SymbolOf(Unknown);

    /// <summary>The transform as a symbol <c>X</c>.</summary>
    // Symbol transformaty.
    public MathNode TransformSymbol => SymbolOf(TransformName);

    /// <summary>The derivative of the given order of the unknown as written in the task (<c>x″</c>, <c>d²x/dt²</c>, <c>x</c>).</summary>
    // Wzór pochodnej danego rzędu.
    public MathNode DerivativeNode(int order) => order switch
    {
        // Całka ∫₀ᵗ x(τ)dτ.
        < 0 => IntegralNode(UnknownSymbol),
        // Sama niewiadoma.
        0 => UnknownSymbol,
        // Pochodna.
        _ => new MathNode.Derivative(UnknownSymbol, order, Notation),
    };

    /// <summary>The integral <c>∫₀ᵗ x(τ)dτ</c> of a function given by its symbol.</summary>
    // Wzór całki od 0 do t.
    public static MathNode IntegralNode(MathNode symbol) =>
        MathNode.RowOf(new MathNode.Text("∫₀ᵗ"), new MathNode.Evaluated(symbol, new MathNode.Symbol("τ")), new MathNode.Text("dτ"));

    /// <summary>The equation as typed: <c>3x′ + e^(−t) + x = 4</c>.</summary>
    // Równanie jako wzór.
    public MathNode ToMathNode() => MathNode.EquationOf(SideNode(Left), SideNode(Right));

    /// <summary>One term in display form, without its sign.</summary>
    // Wartość bezwzględna wyrazu jako wzór.
    public MathNode TermMagnitude(OdeTerm term)
    {
        // Wyraz nie może być null.
        ArgumentNullException.ThrowIfNull(term);
        // Moduł współczynnika.
        RationalFunction magnitude = ParamValue.Abs(term.Coefficient);
        // Przesunięty…
        if (term.Delay is { } delay)
        {
            // …współczynnik razy skok lub impuls.
            return ParamValue.Times(magnitude, ShiftedNode(delay, term.Impulse));
        }

        // Znany sygnał…
        if (term.Known is { } known)
        {
            // …jego wzór.
            return TimeDisplay.Magnitude(known.WithCoefficient(magnitude * known.Coefficient));
        }

        // Współczynnik razy pochodna.
        return ParamValue.Times(magnitude, DerivativeNode(term.Order));
    }

    /// <summary><c>1(t − τ)</c> or <c>δ(t − τ)</c>.</summary>
    // Skok 1(t − τ) albo impuls δ(t − τ).
    public static MathNode ShiftedNode(BigRational delay, bool impulse)
    {
        // t.
        MathNode time = new MathNode.Symbol("t");
        // Argument.
        MathNode argument = delay.IsZero ? time : MathNode.SumOf(MathNode.Plus(time), MathNode.Minus(new MathNode.Number(delay)));
        // Impuls albo skok.
        return impulse ? new MathNode.Delta(argument) : new MathNode.Step(argument);
    }

    // Strona równania jako wzór.
    private MathNode SideNode(ImmutableArray<OdeTerm> terms) =>
        terms.IsEmpty
            ? new MathNode.Number(BigRational.Zero)
            : terms is [var single] && !ParamValue.IsNegative(single.Coefficient)
                ? TermMagnitude(single)
                : MathNode.SumOf(terms.Select(t => new MathNode.SumTerm(ParamValue.IsNegative(t.Coefficient), TermMagnitude(t))));

    // Wyraz z przeciwnym znakiem.
    private static ParamTimeTerm Negate(ParamTimeTerm term) => term.WithCoefficient(-term.Coefficient);

    /// <summary>A name as a symbol: the first letter, the rest (after an optional „_”) as the subscript.</summary>
    // Symbol z indeksem (x_1 → x₁).
    public static MathNode SymbolOf(string name)
    {
        // Nazwa niepusta.
        ArgumentException.ThrowIfNullOrEmpty(name);
        // Reszta po pierwszej literze.
        string rest = name[1..].TrimStart('_');
        // Symbol.
        return new MathNode.Symbol(name[..1], rest.Length == 0 ? null : rest);
    }
}
