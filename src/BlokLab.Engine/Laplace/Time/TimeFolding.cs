// Biblioteki: liczby wymierne, wzory i wartości z parametrami.
using System.Numerics;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;

// Przestrzeń nazw funkcji czasu.
namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// The folded form of a result, as in the box of a hand-written solution (LTR-027, docs/MATH.md §12): a rational constant
/// taken out in front and the terms with the same e^(at) written together as e^(at)(…), e.g. <c>6(⅓t − 1 + e^(−t/3))</c>,
/// <c>(2/25)(e^(−2t) + e^(3t)(5t − 1))</c>, <c>2e^(−t)(t + 1)</c>. The folded form is rebuilt as a function of time and
/// compared with the original, so both are always equal.
/// </summary>
// Postać zwinięta wyniku: stała przed nawias i wspólne e^(at).
public static class TimeFolding
{
    /// <summary>
    /// The folded form, or null when there is nothing to fold: fewer than two terms, a delay, an impulse, a coefficient with a
    /// parameter, or a form that would not be simpler than the expanded one.
    /// </summary>
    // Zwraca postać zwiniętą albo null.
    public static MathNode? Of(TimeExpr function)
    {
        // Funkcja musi być podana.
        ArgumentNullException.ThrowIfNull(function);
        // Składniki jako fale bez opóźnienia z liczbowymi współczynnikami.
        List<TimeWave> waves = [.. function.Terms.OfType<TimeWave>().Where(wave => wave.Delay.IsZero && ParamValue.IsNumber(wave.Coefficient))];
        // Za mało składników albo coś, czego nie zwijamy (impuls, opóźnienie, parametr).
        if (waves.Count < 2 || waves.Count != function.Terms.Length)
        {
            // Nic do zwinięcia.
            return null;
        }

        // Grupy składników z tym samym e^(at), w kolejności postaci rozwiniętej.
        List<List<TimeWave>> groups = Groups(waves);
        // Czy jakaś grupa ma co najmniej dwa składniki z e^(at), a ≠ 0.
        bool anyGroup = groups.Any(IsFolded);
        // Współczynniki jako liczby.
        BigRational[] coefficients = [.. waves.Select(wave => ParamValue.AsNumber(wave.Coefficient)!.Value)];
        // Wszystkie ujemne: przed nawias idzie minus.
        bool negative = coefficients.All(value => value.Sign < 0);
        // Najlepsza stała przed nawias.
        BigRational factor = BestFactor(coefficients);
        // Ile współczynników w nawiasie będzie równych ±1.
        int ones = coefficients.Count(value => (value / factor).Abs() == BigRational.One);
        // Zwijamy, gdy powstaje wspólne e^(at) albo stała daje co najmniej dwie jedynki.
        if (!anyGroup && (factor == BigRational.One || ones < 2))
        {
            // Postać rozwinięta jest prostsza.
            return null;
        }

        // Stała ze znakiem.
        BigRational signedFactor = negative ? -factor : factor;
        // Wnętrze nawiasu.
        MathNode inner = Inner(groups, signedFactor);
        // Wzór z wyciągniętą stałą.
        MathNode folded = Outer(inner, factor, negative);
        // Sprawdzenie: postać zwinięta to ta sama funkcja.
        if (Rebuild(groups, signedFactor) != function)
        {
            // Nie pokazujemy niczego, co nie jest równe wynikowi.
            return null;
        }

        // Wzór zwinięty, ale tylko gdy różni się od rozwiniętego.
        return TextFormatter.Format(folded) == TextFormatter.Format(function.ToMathNode()) ? null : folded;
    }

    // Grupy po wykładniku: kolejne składniki z tym samym e^(at) (kolejność postaci kanonicznej je łączy).
    private static List<List<TimeWave>> Groups(List<TimeWave> waves)
    {
        // Lista grup.
        List<List<TimeWave>> groups = [];
        // Każdy składnik.
        foreach (TimeWave wave in waves)
        {
            // Ten sam wykładnik co w poprzedniej grupie.
            if (groups.Count > 0 && groups[^1][0].Rate == wave.Rate)
            {
                // Dopisujemy do grupy.
                groups[^1].Add(wave);
            }
            // Nowy wykładnik.
            else
            {
                // Nowa grupa.
                groups.Add([wave]);
            }
        }

        // Grupy.
        return groups;
    }

    // Grupa zwijana do e^(at)(…): co najmniej dwa składniki i a ≠ 0.
    private static bool IsFolded(List<TimeWave> group) => group.Count >= 2 && !group[0].Rate.IsZero;

    // Stała przed nawias: najwięcej jedynek w nawiasie, potem całkowite współczynniki, potem 1, potem najmniejsza.
    private static BigRational BestFactor(BigRational[] coefficients)
    {
        // Kandydaci: moduły współczynników i ich największy wspólny dzielnik.
        List<BigRational> candidates = [.. coefficients.Select(value => value.Abs()).Append(Gcd(coefficients)).Distinct().Order()];
        // Kandydat z najlepszą oceną (kolejność rosnąca daje stabilny wybór przy remisie).
        return candidates
            .OrderByDescending(candidate => coefficients.Count(value => (value / candidate).Abs() == BigRational.One))
            .ThenByDescending(candidate => coefficients.All(value => (value / candidate).Denominator.IsOne))
            .ThenByDescending(candidate => candidate == BigRational.One)
            .First();
    }

    // Największy wspólny dzielnik liczb wymiernych: NWD liczników przez NWW mianowników.
    private static BigRational Gcd(BigRational[] values)
    {
        // NWD liczników.
        BigInteger top = values.Aggregate(BigInteger.Zero, (gcd, value) => BigInteger.GreatestCommonDivisor(gcd, value.Numerator));
        // NWW mianowników.
        BigInteger bottom = values.Aggregate(BigInteger.One, (lcm, value) => lcm / BigInteger.GreatestCommonDivisor(lcm, value.Denominator) * value.Denominator);
        // Iloraz.
        return new BigRational(BigInteger.Abs(top), bottom);
    }

    // Wnętrze nawiasu: najpierw pojedyncze składniki, potem grupy e^(at)(…), każdy podzielony przez stałą.
    private static MathNode Inner(List<List<TimeWave>> groups, BigRational factor)
    {
        // Pojedyncze składniki.
        List<MathNode.SumTerm> parts = [];
        // Grupy zwijane.
        List<MathNode.SumTerm> folded = [];
        // Każda grupa.
        foreach (List<TimeWave> group in groups)
        {
            // Grupa e^(at)(…).
            if (IsFolded(group))
            {
                // Dopisujemy na koniec.
                folded.Add(GroupTerm(group, factor));
            }
            // Zwykłe składniki.
            else
            {
                // Każdy podzielony przez stałą.
                parts.AddRange(group.Select(wave => Scaled(wave, factor)).Select(wave => new MathNode.SumTerm(ParamValue.IsNegative(wave.Coefficient), wave.Magnitude())));
            }
        }

        // Pojedyncze, potem grupy (jak u użytkownika: e^(−2t) + e^(3t)(5t − 1)).
        List<MathNode.SumTerm> all = [.. parts, .. folded];
        // Jeden składnik bez minusa to sam węzeł, inaczej suma.
        return all is [{ Negative: false } single] ? single.Node : MathNode.SumOf(all);
    }

    // Grupa jako e^(at)(…); minus przed grupą, gdy pierwszy składnik w nawiasie byłby ujemny.
    private static MathNode.SumTerm GroupTerm(List<TimeWave> group, BigRational factor)
    {
        // Składniki bez e^(at), podzielone przez stałą.
        TimeExpr rest = TimeExpr.Of(group.Select(wave => new TimeWave(wave.Coefficient / ParamValue.Of(factor), wave.Power, RationalFunction.Zero, wave.Shape, wave.Frequency)));
        // Pierwszy składnik ujemny: minus wyłączamy przed grupę.
        bool negative = ParamValue.IsNegative(rest.Terms[0].Coefficient);
        // Wnętrze bez tego minusa.
        TimeExpr inner = negative ? -rest : rest;
        // e^(at)·(…).
        MathNode product = MathNode.ProductOf(TimeDisplay.Exponential(group[0].Rate), new MathNode.Group(inner.ToMathNode()));
        // Składnik sumy.
        return new MathNode.SumTerm(negative, product);
    }

    // Stała przed nawiasem: 6(…), (2/25)(…), −(…); bez stałej sama suma.
    private static MathNode Outer(MathNode inner, BigRational factor, bool negative)
    {
        // Stała przed nawiasem.
        MathNode constant = ParamValue.Factor(ParamValue.Of(factor));
        // Stała 1: bez stałej; jedna grupa e^(at)(…): stała dopisana do iloczynu; inaczej stała razy nawias.
        MathNode product = (factor == BigRational.One, inner) switch
        {
            // Bez stałej.
            (true, _) => inner,
            // 2e^(−t)(t + 1), a nie 2(e^(−t)(t + 1)).
            (false, MathNode.Product single) => MathNode.ProductOf([constant, .. single.Factors]),
            // 6(⅓t − 1 + e^(−t/3)).
            _ => MathNode.ProductOf(constant, new MathNode.Group(inner)),
        };
        // Minus przed całością, gdy wszystkie współczynniki były ujemne.
        MathNode signed = negative ? MathNode.Negate(factor == BigRational.One && inner is MathNode.Sum ? new MathNode.Group(inner) : product) : product;
        // Pierwiastki zapisane jak w wyniku rozwiniętym.
        return Surds.Rewrite(signed);
    }

    // Postać zwinięta z powrotem jako funkcja czasu: stała razy (składniki + e^(at)·(…)).
    private static TimeExpr? Rebuild(List<List<TimeWave>> groups, BigRational factor)
    {
        // Suma.
        TimeExpr sum = TimeExpr.Zero;
        // Każda grupa.
        foreach (List<TimeWave> group in groups)
        {
            // Wnętrze grupy bez e^(at), podzielone przez stałą.
            TimeExpr inner = TimeExpr.Of(group.Select(wave => new TimeWave(wave.Coefficient / ParamValue.Of(factor), wave.Power, RationalFunction.Zero, wave.Shape, wave.Frequency)));
            // Mnożymy przez e^(at).
            TimeExpr? product = inner.TryMultiply(TimeExpr.Of(new TimeWave(RationalFunction.One, 0, group[0].Rate)));
            // Iloczyn się nie udał.
            if (product is null)
            {
                // Brak sprawdzenia.
                return null;
            }

            // Dodajemy.
            sum += product;
        }

        // Razy stała.
        return sum.Times(ParamValue.Of(factor));
    }

    // Składnik podzielony przez stałą.
    private static TimeWave Scaled(TimeWave wave, BigRational factor) =>
        new(wave.Coefficient / ParamValue.Of(factor), wave.Power, wave.Rate, wave.Shape, wave.Frequency);
}
