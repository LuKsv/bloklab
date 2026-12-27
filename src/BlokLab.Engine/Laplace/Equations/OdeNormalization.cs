// Biblioteki: liczby całkowite, atrybuty analizy null, algebra, wzory i kroki rozwiązania.
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>
/// Puts an equation in order before the transform, only when needed (LRR-023): terms without the unknown go to the right
/// and terms with it to the left (3x′ + e^(−t) + x = 4 → 3x′ + x = 4 − e^(−t)), and both sides are multiplied so that the
/// coefficients are whole (½(z′ + z) = e^(−t) → z′ + z = 2e^(−t), „mnożę obie strony przez 2”).
/// </summary>
// Porządkowanie równania jak na kartce; klasa statyczna.
public static class OdeNormalization
{
    /// <summary>
    /// True when <paramref name="ode"/> needs putting in order; then <paramref name="normalized"/> is the ordered equation
    /// and <paramref name="step"/> shows the way there with a comment. Otherwise the equation itself and no step.
    /// </summary>
    // Porządkuje równanie; false, gdy nie trzeba.
    public static bool TryExplain(LinearOde ode, int number, out LinearOde normalized, [NotNullWhen(true)] out SolutionStep? step)
    {
        // Równanie nie może być null.
        ArgumentNullException.ThrowIfNull(ode);
        // Wyrazy po złej stronie: wymuszenie po lewej albo niewiadoma po prawej.
        bool moved = ode.Left.Any(term => !term.IsUnknown || term.IsShifted) || ode.Right.Any(term => term.IsUnknown && !term.IsShifted);
        // Mnożnik do całkowitych współczynników.
        BigInteger multiplier = Multiplier(ode);
        // Nic do zrobienia…
        if (!moved && multiplier.IsOne)
        {
            // …to samo równanie, bez kroku.
            (normalized, step) = (ode, null);
            // …nie trzeba.
            return false;
        }

        // Wzory: równanie wpisane…
        var formulas = new List<MathNode> { ode.ToMathNode() };
        // …opis.
        var body = new RichTextBuilder();
        // Równanie uporządkowane bez mnożenia.
        LinearOde ordered = Ordered(ode, BigInteger.One);
        // Przeniesione wyrazy…
        if (moved)
        {
            // …wzór…
            formulas.Add(ordered.ToMathNode());
            // …komentarz.
            body.AddText("Wyrazy bez niewiadomej przenoszę na prawą stronę, a wyrazy z niewiadomą na lewą (ze zmianą znaku).");
        }

        // Mnożenie obu stron…
        if (!multiplier.IsOne)
        {
            // …wzór…
            formulas.Add(Ordered(ode, multiplier).ToMathNode());
            // …komentarz.
            body.AddText((moved ? " " : "") + $"Mnożę obie strony przez {multiplier}, żeby współczynniki były liczbami całkowitymi.");
        }

        // Równanie po porządkach.
        normalized = Ordered(ode, multiplier);
        // Krok.
        step = new SolutionStep(number, "Porządkujemy równanie", "porzadek", body.Build(), formulas);
        // Trzeba było.
        return true;
    }

    /// <summary>The smallest whole number that makes every coefficient of <paramref name="ode"/> whole; 1 with parameters.</summary>
    // Najmniejsza wspólna wielokrotność mianowników współczynników.
    public static BigInteger Multiplier(LinearOde ode)
    {
        // Równanie nie może być null.
        ArgumentNullException.ThrowIfNull(ode);
        // Wynik.
        BigInteger multiple = BigInteger.One;
        // Każdy współczynnik…
        foreach (RationalFunction coefficient in ode.Coefficients)
        {
            // …liczba albo nic…
            if (Number(coefficient) is not { } value)
            {
                // …z parametrem: bez mnożenia.
                return BigInteger.One;
            }

            // …wspólna wielokrotność mianowników.
            multiple = multiple / BigInteger.GreatestCommonDivisor(multiple, value.Denominator) * value.Denominator;
        }

        // Wynik.
        return multiple;
    }

    // Liczba, gdy wartość nie ma parametrów; inaczej null.
    private static BigRational? Number(RationalFunction value)
    {
        // Z parametrami…
        if (!value.Numerator.IsConstant || !value.Denominator.IsConstant)
        {
            // …nie.
            return null;
        }

        // Puste podstawienie.
        var none = new Dictionary<Symbol, BigRational>();
        // Wartość liczbowa.
        return value.Numerator.Evaluate(none) / value.Denominator.Evaluate(none);
    }

    // Równanie uporządkowane: pochodne po lewej od najwyższej, wymuszenie po prawej, wszystko razy mnożnik.
    private static LinearOde Ordered(LinearOde ode, BigInteger multiplier)
    {
        // Mnożnik jako wartość.
        RationalFunction factor = RationalFunction.Constant(new BigRational(multiplier));
        // Lewa: pochodne od najwyższej.
        List<OdeTerm> left = [.. Enumerable.Range(0, ode.Order + 1).Reverse()
            .Where(k => !ode.Coefficients[k].IsZero)
            .Select(k => new OdeTerm(ode.Coefficients[k] * factor, k, null))];
        // Prawa: wymuszenie (znak we współczynniku wyrazu, jak w odczycie)…
        List<OdeTerm> right = [.. ode.Forcing.Select(term => new OdeTerm(term.Coefficient * factor, 0, term.WithCoefficient(RationalFunction.One)))];
        // …i sygnały przesunięte.
        right.AddRange(ode.Shifted.Select(input => new OdeTerm(input.Coefficient * factor, 0, new ParamTimeTerm(RationalFunction.One, 0, RationalFunction.Zero)) { Delay = input.Delay, Impulse = input.Impulse }));
        // Równanie w tym samym zapisie pochodnych.
        return new LinearOde(ode.Unknown, left, right, ode.Notation) { Identities = ode.Identities };
    }
}
