// Biblioteki: kolekcje niezmienne, duże liczby, tekst, wyrażenia regularne; potem algebra, równania, odwrotna transformata, zapis zadań i funkcje czasu.
using System.Collections.Immutable;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;
using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;

// Przestrzeń nazw generatora zadań Laplace’a.
namespace BlokLab.Engine.Laplace.Generator;

/// <summary>
/// Practice tasks of the Laplace section (LWZ-007), built from the answer: the poles and „nice” coefficients (small integers,
/// halves) are chosen first, then F(s) is the sum of the simple fractions, or the equation is L[x] = f with f and the initial
/// conditions computed exactly from the chosen x(t). Levels: easy (simple poles), medium (multiple poles, order 2), hard
/// (complex poles, an input, a delay). The same seed, level and kind always give the same task (an explicit seed, AGENTS.md §4).
/// </summary>
// Generator zadań Laplace’a budowanych od wyniku (klasa statyczna).
public static partial class LaplaceTaskGenerator
{
    /// <summary>The largest numerator and denominator of a number in a nice task and its result (LWZ-008).</summary>
    // Największy licznik i mianownik liczby w ładnym zadaniu.
    public const int MaxNumber = 50;

    /// <summary>The most terms of the result of a nice task.</summary>
    // Najwięcej składników wyniku.
    public const int MaxTerms = 5;

    /// <summary>How many times a task that is not nice is drawn again.</summary>
    // Limit prób losowania.
    public const int MaxAttempts = 200;

    // s jako funkcja wymierna.
    private static readonly RationalFunction S = RationalFunction.Of(Symbol.S);

    // Małe współczynniki całkowite różne od zera.
    private static readonly int[] Small = [-3, -2, -1, 1, 2, 3];

    /// <summary>The task of <paramref name="seed"/>, <paramref name="level"/> and <paramref name="kind"/>.</summary>
    // Zadanie dla ziarna, poziomu i rodzaju.
    public static GeneratedLaplaceTask Generate(int seed, LaplaceTaskLevel level, GeneratedTaskKind kind)
    {
        // Losowanie z jawnym ziarnem.
        var random = new Random(seed);
        // Ostatnie zadanie.
        GeneratedLaplaceTask? task = null;
        // Do skutku (z limitem prób)…
        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            // …oryginał albo równanie…
            (string text, TimeExpr answer) = kind == GeneratedTaskKind.Original ? Original(random, level) : Equation(random, level);
            // …zadanie…
            task = new GeneratedLaplaceTask(seed, level, kind, text, answer);
            // …ładne: gotowe.
            if (IsNice(task))
            {
                // Zadanie.
                return task;
            }
        }

        // Limit wyczerpany: ostatnie (testy pilnują, by się nie zdarzało).
        return task!;
    }

    /// <summary>
    /// True when <paramref name="task"/> is nice (LWZ-008): every number in its text and in its result has a numerator and a
    /// denominator of at most <see cref="MaxNumber"/>, the result has at most <see cref="MaxTerms"/> terms, and the initial
    /// conditions are whole numbers.
    /// </summary>
    // Czy zadanie jest ładne.
    public static bool IsNice(GeneratedLaplaceTask task)
    {
        // Zadanie nie może być null.
        ArgumentNullException.ThrowIfNull(task);
        // Liczby w tekście zadania (to, co widzi student)…
        foreach (Match number in Number().Matches(task.Text))
        {
            // …licznik i mianownik…
            if (!IsSmall(BigRational.Parse(number.Groups["top"].Value), number.Groups["bottom"].Success ? BigRational.Parse(number.Groups["bottom"].Value) : BigRational.One))
            {
                // …za duże.
                return false;
            }
        }

        // Warunki początkowe całkowite.
        if (Condition().Matches(task.Text).Any(condition => condition.Value.Contains('/', StringComparison.Ordinal)))
        {
            // Ułamek w warunku.
            return false;
        }

        // Za dużo składników wyniku.
        if (task.Answer.Terms.Length > MaxTerms)
        {
            // Nieładne.
            return false;
        }

        // Liczby wyniku: współczynnik, wykładnik, częstość, opóźnienie.
        return task.Answer.Terms.All(term => IsSmallValue(term.Coefficient) && IsSmall(term.Delay)
            && (term is not TimeWave wave || (IsSmallValue(wave.Rate) && IsSmallValue(wave.Frequency))));
    }

    // Liczba (współczynnik bez parametrów) o małym liczniku i mianowniku.
    private static bool IsSmallValue(RationalFunction value) => ParamValue.AsNumber(value) is { } number && IsSmall(number);

    // Mały licznik i mianownik liczby.
    private static bool IsSmall(BigRational value) => BigInteger.Abs(value.Numerator) <= MaxNumber && value.Denominator <= MaxNumber;

    // Mały licznik i mianownik ułamka a/b.
    private static bool IsSmall(BigRational top, BigRational bottom) => IsSmall(top) && IsSmall(bottom);

    // Liczba w tekście: 12 albo 3/4.
    [GeneratedRegex(@"(?<top>\d+)(?:/(?<bottom>\d+))?")]
    private static partial Regex Number();

    // Warunek początkowy: „(0+) = wartość”.
    [GeneratedRegex(@"\(0\+\) = [^,]+")]
    private static partial Regex Condition();

    // Zadanie „znajdź oryginał”: części F(s), ich oryginały, tekst; trudne czasem z opóźnieniem.
    private static (string Text, TimeExpr Answer) Original(Random random, LaplaceTaskLevel level)
    {
        // Części: ułamek, oryginał i czynnik mianownika (z krotnością).
        var fractions = new List<RationalFunction>();
        // Oryginały części.
        var originals = new List<ParamTimeTerm>();
        // Czynniki mianownika: tekst, wielomian i potęga.
        var factors = new List<(RationalFunction Factor, int Power)>();
        // Według poziomu…
        switch (level)
        {
            // Łatwy: 2–3 różne bieguny pojedyncze.
            case LaplaceTaskLevel.Easy:
                // Bieguny.
                foreach (BigRational pole in Distinct(random, random.Next(2, 4), [-4, -3, -2, -1, new BigRational(-1, 2), 0, 1, 2]))
                {
                    // Pojedynczy z małym współczynnikiem.
                    AddReal(fractions, originals, factors, pole, Pick(random, Small), 1);
                }

                // Koniec.
                break;
            // Średni: biegun 2- albo 3-krotny i jeden pojedynczy.
            case LaplaceTaskLevel.Medium:
                // Dwa różne bieguny.
                BigRational[] poles = Distinct(random, 2, [-3, -2, -1, 0, 1]);
                // Krotność.
                int multiplicity = random.Next(2, 4);
                // Każda potęga ułamka (najwyższa niezerowa)…
                for (int power = 1; power <= multiplicity; power++)
                {
                    // …współczynnik (dla niższych potęg może być zero).
                    int c = power == multiplicity ? Pick(random, Small) : random.Next(-2, 3);
                    // Niezerowy…
                    if (c != 0)
                    {
                        // …część.
                        AddReal(fractions, originals, null, poles[0], c, power);
                    }
                }

                // Czynnik wielokrotny.
                factors.Add((Linear(poles[0]), multiplicity));
                // Biegun pojedynczy.
                AddReal(fractions, originals, factors, poles[1], Pick(random, Small), 1);
                // Koniec.
                break;
            // Trudny: para zespolona, czasem biegun rzeczywisty.
            default:
                // σ, ω, A, B (A i B nie oba zero).
                (int sigma, int omega) = (random.Next(-3, 1), random.Next(1, 4));
                // Współczynniki.
                (int a, int b) = (random.Next(-3, 4), Pick(random, Small));
                // (s − σ)² + ω².
                RationalFunction quadratic = ((S - sigma) * (S - sigma)) + (omega * omega);
                // (A(s − σ) + Bω)/((s − σ)² + ω²).
                fractions.Add(((a * (S - sigma)) + (b * omega)) / quadratic);
                // e^(σt)·A cos ωt.
                originals.Add(new ParamTimeTerm(Constant(a), 0, Constant(sigma), TimeShape.Cosine, Constant(omega)));
                // e^(σt)·B sin ωt.
                originals.Add(new ParamTimeTerm(Constant(b), 0, Constant(sigma), TimeShape.Sine, Constant(omega)));
                // Trójmian w mianowniku.
                factors.Add((quadratic, 1));
                // Połowa zadań z biegunem rzeczywistym.
                if (random.Next(2) == 0)
                {
                    // Biegun pojedynczy.
                    AddReal(fractions, originals, factors, random.Next(-3, 1), Pick(random, Small), 1);
                }

                // Koniec.
                break;
        }

        // F(s) jako suma ułamków.
        RationalFunction function = fractions.Aggregate(RationalFunction.Zero, (sum, part) => sum + part);
        // Mianownik jako iloczyn czynników.
        RationalFunction denominator = factors.Aggregate(RationalFunction.One, (product, factor) => product * Power(factor.Factor, factor.Power));
        // Licznik: F·mianownik (wielomian).
        RationalFunction product = function * denominator;
        // Mianownik iloczynu to stała (czynniki są całkowite, więc zwykle 1).
        Polynomial numerator = product.Numerator * (BigRational.One / product.Denominator.Evaluate(new Dictionary<Symbol, BigRational>()));
        // Opóźnienie tylko w trudnych, co drugie.
        BigRational delay = level == LaplaceTaskLevel.Hard && random.Next(2) == 0 ? random.Next(1, 3) : BigRational.Zero;
        // Tekst: e^(−τs) przed ułamkiem, licznik rozwinięty, mianownik z czynników.
        string top = Descending(numerator);
        // Czynnik s na początku (inaczej „(s - 1)^3s” czyta się źle).
        string bottom = string.Join("", factors.OrderBy(factor => factor.Factor == S ? 0 : 1).Select(Text));
        // Opóźnienie: e^(-s) albo e^(-2s).
        string shift = delay.IsZero ? "" : delay == BigRational.One ? "e^(-s)*" : $"e^(-{delay}s)*";
        // Licznik w nawiasie tylko, gdy ma kilka wyrazów; mianownik bez podwójnego nawiasu.
        string text = "F(s) = " + shift + (numerator.Terms.Count == 1 ? top : $"({top})") + (bottom.StartsWith('(') && bottom.EndsWith(')') && factors.Count == 1 && factors[0].Power == 1 ? $"/{bottom}" : $"/({bottom})");
        // Odpowiedź (przesunięta o τ).
        TimeExpr answer = DelayedInverse.Shift(TimeExpr.From(originals), delay);
        // Tekst musi dać to samo zadanie (inaczej błąd programu).
        if (!TaskSFunctionParser.TryParse(text, out SFunctionTask? read, out _) || !(read.Function - function).IsZero || read.Delay != delay)
        {
            // Błąd generatora.
            throw new InvalidOperationException($"The generated text {text} does not give the task back.");
        }

        // Zadanie.
        return (text, answer);
    }

    // Równanie: pierwiastki, x(t) (część jednorodna i szczególna), wymuszenie L[x] i warunki x⁽ᵏ⁾(0).
    private static (string Text, TimeExpr Answer) Equation(Random random, LaplaceTaskLevel level)
    {
        // Współczynniki a₀…aₙ.
        RationalFunction[] coefficients;
        // Wynik x(t).
        var x = new List<ParamTimeTerm>();
        // Według poziomu…
        switch (level)
        {
            // Łatwy: rząd 1 albo rząd 2 z różnymi pierwiastkami rzeczywistymi, stała po prawej.
            case LaplaceTaskLevel.Easy:
                // Rząd 1…
                if (random.Next(2) == 0)
                {
                    // …pierwiastek r.
                    int r = random.Next(-4, 0);
                    // x′ − r·x.
                    coefficients = [Constant(-r), RationalFunction.One];
                    // c·e^(rt).
                    x.Add(Wave(Pick(random, Small), 0, r));
                }
                // Rząd 2…
                else
                {
                    // …dwa różne pierwiastki.
                    BigRational[] roots = Distinct(random, 2, [-4, -3, -2, -1]);
                    // (s − r₁)(s − r₂).
                    coefficients = [Constant(roots[0] * roots[1]), Constant(-(roots[0] + roots[1])), RationalFunction.One];
                    // c₁e^(r₁t).
                    x.Add(Wave(Pick(random, Small), 0, roots[0]));
                    // c₂e^(r₂t).
                    x.Add(Wave(Pick(random, Small), 0, roots[1]));
                }

                // Stała (wymuszenie stałe) albo nic.
                AddConstant(random, x);
                // Koniec.
                break;
            // Średni: rząd 2 z pierwiastkiem podwójnym.
            case LaplaceTaskLevel.Medium:
                // Pierwiastek.
                int root = random.Next(-3, 0);
                // (s − r)².
                coefficients = [Constant(root * root), Constant(-2 * root), RationalFunction.One];
                // c₀e^(rt) (może być zero).
                x.Add(Wave(random.Next(-2, 3), 0, root));
                // c₁te^(rt).
                x.Add(Wave(Pick(random, Small), 1, root));
                // Stała albo nic.
                AddConstant(random, x);
                // Koniec.
                break;
            // Trudny: pierwiastki zespolone i wymuszenie.
            default:
                // σ i ω.
                (int sigma, int omega) = (random.Next(-2, 1), random.Next(1, 4));
                // s² − 2σs + σ² + ω².
                coefficients = [Constant((sigma * sigma) + (omega * omega)), Constant(-2 * sigma), RationalFunction.One];
                // e^(σt)·A cos ωt.
                x.Add(new ParamTimeTerm(Constant(random.Next(-3, 4)), 0, Constant(sigma), TimeShape.Cosine, Constant(omega)));
                // e^(σt)·B sin ωt.
                x.Add(new ParamTimeTerm(Constant(Pick(random, Small)), 0, Constant(sigma), TimeShape.Sine, Constant(omega)));
                // Część szczególna: stała, wykładnicza albo sinus (bez rezonansu).
                int which = random.Next(3);
                // Stała…
                if (which == 0)
                {
                    // …K.
                    x.Add(Wave(Pick(random, Small), 0, 0));
                }
                // Wykładnicza…
                else if (which == 1)
                {
                    // …D·e^(qt).
                    x.Add(Wave(Pick(random, Small), 0, Pick(random, [-4, -3, 1])));
                }
                // Sinus…
                else
                {
                    // …o częstości innej niż ω przy σ = 0.
                    int nu = sigma == 0 ? Pick(random, [.. new[] { 1, 2, 3, 4 }.Where(value => value != omega)]) : random.Next(1, 4);
                    // E·sin νt.
                    x.Add(new ParamTimeTerm(Constant(Pick(random, Small)), 0, RationalFunction.Zero, TimeShape.Sine, Constant(nu)));
                }

                // Koniec.
                break;
        }

        // Wynik bez zer.
        ImmutableArray<ParamTimeTerm> answer = TimeCalculus.Combine(x);
        // Rząd.
        int order = coefficients.Length - 1;
        // Pochodne wyniku.
        ImmutableArray<ImmutableArray<ParamTimeTerm>> derivatives = TimeCalculus.Derivatives(answer, order);
        // Wymuszenie: L[x] = Σ aₖx⁽ᵏ⁾ (część jednorodna znika dokładnie).
        ImmutableArray<ParamTimeTerm> forcing = TimeCalculus.Combine(Enumerable.Range(0, order + 1).SelectMany(k => derivatives[k].Select(term => term.WithCoefficient(term.Coefficient * coefficients[k]))));
        // Tekst równania.
        var text = new StringBuilder(LeftSide(coefficients)).Append(" = ").Append(forcing.IsEmpty ? "0" : TimeExpr.From(forcing).ToString());
        // Warunki x⁽ᵏ⁾(0⁺).
        for (int k = 0; k < order; k++)
        {
            // „, x′(0+) = v”.
            text.Append(", x").Append('\'', k).Append("(0+) = ").Append(TimeCalculus.ValueAtZero(derivatives[k]));
        }

        // Tekst musi dać to samo równanie (inaczej błąd programu).
        if (!OdeParser.TryParse(text.ToString(), out OdeTask? read, out _) || !read.Equation.Coefficients.SequenceEqual(coefficients)
            || !TimeCalculus.Combine(read.Equation.Forcing.Concat(forcing.Select(term => term.WithCoefficient(-term.Coefficient)))).IsEmpty)
        {
            // Błąd generatora.
            throw new InvalidOperationException($"The generated text {text} does not give the equation back.");
        }

        // Zadanie.
        return (text.ToString(), TimeExpr.From(answer));
    }

    // Lewa strona: x‴ + 6x″ + 11x′ + 6x (od najwyższej pochodnej, współczynnik 1 bez liczby).
    private static string LeftSide(RationalFunction[] coefficients)
    {
        // Tekst.
        var text = new StringBuilder();
        // Od najwyższej pochodnej…
        for (int k = coefficients.Length - 1; k >= 0; k--)
        {
            // …liczba…
            BigRational value = ParamValue.AsNumber(coefficients[k]) ?? throw new InvalidOperationException("A coefficient is not a number.");
            // …zero pomijamy…
            if (value.IsZero)
            {
                // …dalej.
                continue;
            }

            // …znak (pierwszy bez plusa)…
            text.Append(text.Length == 0 ? (value.Sign < 0 ? "-" : "") : value.Sign < 0 ? " - " : " + ");
            // …moduł (jedynka bez liczby)…
            BigRational magnitude = value.Sign < 0 ? -value : value;
            // …liczba przed x…
            text.Append(magnitude == BigRational.One ? "" : magnitude.ToString());
            // …x z primami.
            text.Append('x').Append('\'', k);
        }

        // Lewa strona.
        return text.ToString();
    }

    // Dodaje część c/(s − p)ⁿ z oryginałem c·tⁿ⁻¹e^(pt)/(n − 1)! (i czynnik mianownika, gdy podana lista).
    private static void AddReal(List<RationalFunction> fractions, List<ParamTimeTerm> originals, List<(RationalFunction Factor, int Power)>? factors, BigRational pole, int c, int power)
    {
        // Ułamek.
        fractions.Add(Constant(c) / Power(S - Constant(pole), power));
        // Oryginał.
        originals.Add(new ParamTimeTerm(Constant(new BigRational(c) / Factorial(power - 1)), power - 1, Constant(pole)));
        // Czynnik pojedynczy…
        factors?.Add((Linear(pole), power));
    }

    // Czynnik o współczynnikach całkowitych z zerem w p = a/b: b·s − a.
    private static RationalFunction Linear(BigRational pole) => (Constant(new BigRational(pole.Denominator)) * S) - Constant(new BigRational(pole.Numerator));

    // Stała po prawej stronie w co drugim zadaniu.
    private static void AddConstant(Random random, List<ParamTimeTerm> x)
    {
        // Co drugie…
        if (random.Next(2) == 0)
        {
            // …stała K (wymuszenie a₀K).
            x.Add(Wave(Pick(random, Small), 0, 0));
        }
    }

    // c·tᵖ·e^(rt).
    private static ParamTimeTerm Wave(BigRational c, int power, BigRational rate) => new(Constant(c), power, Constant(rate));

    // Tekst czynnika: s, (s + 2), (s - 1/2)^2, (s^2 + 2*s + 5).
    private static string Text((RationalFunction Factor, int Power) factor)
    {
        // Wielomian czynnika od najwyższej potęgi.
        string inside = Descending(factor.Factor.Numerator);
        // s bez nawiasu, inne w nawiasie.
        string text = inside == "s" ? "s" : $"({inside})";
        // Potęga.
        return factor.Power == 1 ? text : $"{text}^{factor.Power}";
    }

    // Wielomian zmiennej s od najwyższej potęgi: 2*s^2 - 3*s + 1.
    private static string Descending(Polynomial polynomial)
    {
        // Współczynniki od najwyższej potęgi.
        IReadOnlyList<Polynomial> coefficients = polynomial.CoefficientsIn(Symbol.S);
        // Tekst.
        var text = new StringBuilder();
        // Każda potęga…
        for (int i = 0; i < coefficients.Count; i++)
        {
            // …liczba i potęga…
            (BigRational value, int power) = (coefficients[i].Evaluate(new Dictionary<Symbol, BigRational>()), coefficients.Count - 1 - i);
            // …zero pomijamy…
            if (value.IsZero)
            {
                // …dalej.
                continue;
            }

            // …znak (pierwszy bez plusa)…
            text.Append(text.Length == 0 ? (value.Sign < 0 ? "-" : "") : value.Sign < 0 ? " - " : " + ");
            // …moduł (jedynka przy s bez liczby)…
            BigRational magnitude = value.Abs();
            // …liczba…
            text.Append(power > 0 && magnitude == BigRational.One ? "" : power > 0 ? $"{magnitude}*" : magnitude.ToString());
            // …i s z potęgą.
            text.Append(power == 0 ? "" : power == 1 ? "s" : $"s^{power}");
        }

        // Zero, gdy pusto.
        return text.Length == 0 ? "0" : text.ToString();
    }

    // Różne wartości z listy (kolejność losowa).
    private static BigRational[] Distinct(Random random, int count, BigRational[] values) =>
        // Tasowanie z ziarnem i pierwsze.
        [.. values.OrderBy(_ => random.Next()).Take(count)];

    // Jedna wartość z listy.
    private static T Pick<T>(Random random, T[] values) => values[random.Next(values.Length)];

    // Stała jako funkcja wymierna.
    private static RationalFunction Constant(BigRational value) => RationalFunction.Constant(value);

    // Potęga funkcji wymiernej.
    private static RationalFunction Power(RationalFunction value, int power) => Enumerable.Repeat(value, power).Aggregate(RationalFunction.One, (product, factor) => product * factor);

    // n!.
    private static BigRational Factorial(int n) => Enumerable.Range(1, Math.Max(0, n)).Aggregate(BigRational.One, (product, k) => product * k);
}
