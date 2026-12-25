// Biblioteki: funkcje wymierne, wzory, pierwiastki, schemat i Mason.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.SignalFlow;

// Przestrzeń nazw obliczeń numerycznych.
namespace BlokLab.Engine.Numeric;

/// <summary>
/// The transfer between one input and one output in general form (block names) and after substituting the values
/// from the value panel: a reduced rational function in <c>s</c>; symbols without a value stay symbols (docs/MATH.md §11).
/// </summary>
// Transmitancja ogólna i po podstawieniu wartości bloków i parametrów.
public sealed record SubstitutedTransfer
{
    // Czynnik skrócony przy podstawieniu (do ostrzeżeń).
    private readonly UnivariatePolynomial? _cancelled;

    // Konstruktor prywatny: obiekty tylko z metody Of.
    private SubstitutedTransfer(RationalFunction? general, RationalFunction? substituted, string? message, UnivariatePolynomial? cancelled = null)
    {
        // Zapamiętujemy wynik ogólny.
        General = general;
        // Zapamiętujemy wynik po podstawieniu.
        Substituted = substituted;
        // Zapamiętujemy komunikat.
        Message = message;
        // Zapamiętujemy skrócony czynnik.
        _cancelled = cancelled;
    }

    /// <summary>The general result in block atoms, or null for a singular system.</summary>
    // Wynik ogólny (symbole bloków).
    public RationalFunction? General { get; }

    /// <summary>The result with values substituted and reduced, or null when the system is singular.</summary>
    // Wynik po podstawieniu.
    public RationalFunction? Substituted { get; }

    /// <summary>A Polish explanation when there is no result, otherwise null.</summary>
    // Komunikat, gdy wyniku nie ma.
    public string? Message { get; }

    /// <summary>Symbols other than <c>s</c> still in <see cref="Substituted"/>, sorted.</summary>
    // Parametry, które zostały bez wartości.
    public IReadOnlyList<Symbol> RemainingSymbols => Substituted?.Variables.Where(symbol => symbol != Symbol.S).ToArray() ?? [];

    /// <summary>
    /// The substituted form as a product of factors, e.g. <c>10/(s(s + 1))</c> (denominator made monic); null when there is
    /// no result or a symbol without a value is left.
    /// </summary>
    // Wynik po podstawieniu w postaci iloczynowej (zera i bieguny widać od razu).
    public MathNode? FactoredDisplay
    {
        // Liczymy przy odczycie.
        get
        {
            // Bez wyniku albo z parametrami nie ma postaci iloczynowej.
            if (Substituted is not { } substituted || RemainingSymbols.Count > 0)
            {
                // Brak.
                return null;
            }

            // Licznik.
            UnivariatePolynomial numerator = UnivariatePolynomial.FromPolynomial(substituted.Numerator, Symbol.S);
            // Mianownik.
            UnivariatePolynomial denominator = UnivariatePolynomial.FromPolynomial(substituted.Denominator, Symbol.S);
            // Zerowy licznik.
            if (numerator.IsZero)
            {
                // Zero.
                return new MathNode.Number(BigRational.Zero);
            }

            // Licznik dzielony przez wiodący współczynnik mianownika.
            numerator *= BigRational.One / denominator.LeadingCoefficient;
            // Mianownik unormowany.
            denominator = denominator.Monic();
            // Ujemny wiodący współczynnik licznika wyciągamy przed ułamek.
            bool negative = !numerator.IsZero && numerator.LeadingCoefficient.Sign < 0;
            // Licznik jako iloczyn czynników.
            MathNode top = FactoredPolynomial.Of(negative ? numerator * new BigRational(-1) : numerator).ToMathNode(Symbol.S);
            // Ułamek albo sam licznik.
            MathNode result = denominator.Degree == 0 ? top : new MathNode.Fraction(top, FactoredPolynomial.Of(denominator).ToMathNode(Symbol.S));
            // Minus z przodu, gdy trzeba.
            return negative ? MathNode.Negate(result) : result;
        }
    }

    /// <summary>The general form shown next to the substituted form, or null.</summary>
    // Wynik ogólny jako wzór.
    public MathNode? GeneralDisplay => General is null ? null : DisplayBuilder.FromRational(General);

    /// <summary>The reduced substituted form, or null.</summary>
    // Wynik po podstawieniu jako wzór.
    public MathNode? SubstitutedDisplay => Substituted is null ? null : DisplayBuilder.FromRational(Substituted);

    /// <summary><c>general = substituted</c> (just the general form when no value changes anything).</summary>
    // Równanie: ogólny = po podstawieniu (jeden wzór, gdy są równe).
    public MathNode? Equation => (GeneralDisplay, SubstitutedDisplay) switch
    {
        // Brak któregoś.
        (null, _) or (_, null) => null,
        // Równe: jeden wzór.
        ({ } general, { } substituted) when general.Equals(substituted) => general,
        // Różne: równanie.
        ({ } general, { } substituted) => MathNode.EquationOf(general, substituted),
    };


    /// <summary>
    /// <c>general = substituted</c> with the substituted form expanded or as a product of factors; the factored form
    /// falls back to the expanded one when it is not available.
    /// </summary>
    // Równanie z postacią iloczynową albo zwykłe.
    public MathNode? EquationFor(bool factored)
    {
        // Bez postaci iloczynowej: zwykłe równanie.
        if (!factored || FactoredDisplay is not { } product || GeneralDisplay is not { } general)
        {
            // Zwykłe równanie.
            return Equation;
        }

        // Ogólny = iloczynowy (jeden wzór, gdy równe).
        return general.Equals(product) ? general : MathNode.EquationOf(general, product);
    }
    /// <summary>Solves the diagram between <paramref name="input"/> and <paramref name="output"/> and substitutes the values.</summary>
    // Liczy transmitancję ze schematu i podstawia wartości.
    public static SubstitutedTransfer Of(Diagram diagram, string input, string output)
    {
        // Schemat musi być podany.
        ArgumentNullException.ThrowIfNull(diagram);
        // Wzór Masona.
        MasonResult mason = MasonSolver.Solve(diagram, input, output);
        // Układ osobliwy.
        if (mason.IsSingular)
        {
            // Bez wyniku, z komunikatem.
            return new SubstitutedTransfer(null, null, mason.Message ?? "Układ jest osobliwy: transmitancji nie da się wyznaczyć.");
        }

        // Osobliwy po podstawieniu albo bez wyniku z podstawieniem.
        if (mason.IsSingularAfterSubstitution || mason.ValueSubstitutedResult is null)
        {
            // Tylko wynik ogólny, z komunikatem.
            return new SubstitutedTransfer(mason.Result, null, MasonValueSubstitutor.SingularAfterSubstitutionMessage);
        }

        // Pełny wynik ze skróconym czynnikiem.
        return new SubstitutedTransfer(mason.Result, mason.ValueSubstitutedResult, null, CancelledFactor(diagram, mason.Result!));
    }

    /// <summary>
    /// Poles and zeros with multiplicities and warnings about cancelled factors, or null when there is no result
    /// or a symbol without a value is left (nothing to compute numerically).
    /// </summary>
    // Bieguny i zera wyniku po podstawieniu (gdy nie ma parametrów).
    public PolesAndZeros? PolesAndZeros =>
        Substituted is { } substituted && RemainingSymbols.Count == 0 ? Numeric.PolesAndZeros.Of(substituted, _cancelled) : null;

    // The factor that cancels when numerator and denominator of the general result are substituted separately and then divided.
    private static UnivariatePolynomial? CancelledFactor(Diagram diagram, RationalFunction general)
    {
        // Błędne wartości bloków dają brak czynnika.
        try
        {
            // Wartości bloków jako ułamki nieskrócone.
            Dictionary<Symbol, UnreducedFraction> values = [];
            // Dla każdego bloku z wartością.
            foreach (BlockElement block in diagram.Elements.OfType<BlockElement>().Where(block => block.Value is not null))
            {
                // Wartość bloku.
                values.Add(new Symbol(block.Name), UnreducedFraction.Of(BlockValues.Resolve(block, diagram)));
            }

            // Licznik i mianownik wyniku ogólnego po podstawieniu, bez skracania.
            if (UnreducedFraction.Evaluate(general.Numerator, values) is not { } top
                || UnreducedFraction.Evaluate(general.Denominator, values) is not { } bottom)
            {
                // Nie da się podstawić.
                return null;
            }

            // Wspólny mianownik.
            UnivariatePolynomial common = UnreducedFraction.Lcm(top.Denominator, bottom.Denominator);
            // Licznik całości.
            UnivariatePolynomial a = top.Numerator * common.DivideWithRemainder(top.Denominator, out _);
            // Mianownik całości.
            UnivariatePolynomial b = bottom.Numerator * common.DivideWithRemainder(bottom.Denominator, out _);
            // Zero nie ma czynnika do skrócenia.
            if (a.IsZero || b.IsZero)
            {
                // Brak.
                return null;
            }

            // NWD licznika i mianownika to czynnik skrócony.
            UnivariatePolynomial gcd = UnivariatePolynomial.Gcd(a, b);
            // Unormowany, gdy ma stopień ≥ 1.
            return gcd.Degree > 0 ? gcd.Monic() : null;
        }
        // Błąd wartości bloku.
        catch (Exception exception) when (exception is ArgumentException or DivideByZeroException)
        {
            // Brak czynnika.
            return null;
        }
    }
}
