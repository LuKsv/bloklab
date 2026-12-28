// Biblioteki: liczby i wzory.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;

// Przestrzeń nazw działu Laplace’a.
namespace BlokLab.WinForms.Laplace;

/// <summary>
/// The form of the shown result (Widok → Postać wyniku, LDZ-021): fractions or decimals, and nothing, „·1(t)” or „t ≥ 0” after
/// it. Only the display changes: the solution and its steps stay as they are, and complex poles always give
/// e^(σt)(A cos ωt + B sin ωt) (D28).
/// </summary>
// Postać wyświetlanego wyniku.
public sealed record ResultDisplay(ResultNumbers Numbers = ResultNumbers.Fractions, ResultDomain Domain = ResultDomain.Plain, char Separator = ',')
{
    /// <summary>The form of the classes: exact fractions, no note.</summary>
    // Postać domyślna.
    public static ResultDisplay Default { get; } = new();

    /// <summary>The result in this form; the default form gives back <paramref name="result"/> itself.</summary>
    // Wynik w tej postaci.
    public MathNode Apply(MathNode result)
    {
        // Wynik nie może być null.
        ArgumentNullException.ThrowIfNull(result);
        // Liczby: dziesiętne albo bez zmian.
        MathNode numbers = Numbers == ResultNumbers.Decimals ? Decimal(result) : result;
        // Dopisek o czasie.
        return Domain == ResultDomain.Plain ? numbers : WithDomain(numbers);
    }

    // Dopisek: każde równanie x(t) = … z 1(t) albo z „t ≥ 0”.
    private MathNode WithDomain(MathNode node) => node switch
    {
        // Wiersz równań (układ): każde osobno.
        MathNode.Row row when row.Items.Any(item => item is MathNode.Equation) => new MathNode.Row(new ValueList<MathNode>(row.Items.Select(WithDomain))),
        // Równanie z 1(t): prawa strona w nawiasie razy skok.
        MathNode.Equation { Sides.Count: 2 } equation when Domain == ResultDomain.WithStep => new MathNode.Equation(new ValueList<MathNode>([equation.Sides[0], new MathNode.Product(new ValueList<MathNode>([Grouped(equation.Sides[1]), new MathNode.Step(new MathNode.Symbol("t"))]))])),
        // Równanie z „t ≥ 0”.
        MathNode.Equation equation => new MathNode.Row(new ValueList<MathNode>([equation, new MathNode.Text(",  t ≥ 0")])),
        // Reszta bez zmian.
        _ => node,
    };

    // Suma (albo inny złożony wzór) w nawiasie, prosty czynnik bez.
    private static MathNode Grouped(MathNode node) => node is MathNode.Sum or MathNode.Fraction ? new MathNode.Group(node) : node;

    // Every number as a decimal, also in the exponents and the arguments of the functions (e^(−t/2) → e^(−0,5t)).
    private MathNode Decimal(MathNode node) => node switch
    {
        // Liczba.
        MathNode.Number number => NumberFormat.Decimals(3, Separator).Apply(number),
        // Ułamek dwóch liczb: jedna liczba dziesiętna.
        MathNode.Fraction { Numerator: MathNode.Number top, Denominator: MathNode.Number bottom } when bottom.Value.Sign > 0 => Decimal(new MathNode.Number(top.Value / bottom.Value)),
        // Inny ułamek.
        MathNode.Fraction fraction => new MathNode.Fraction(Decimal(fraction.Numerator), Decimal(fraction.Denominator)),
        // Suma: każdy składnik.
        MathNode.Sum sum => new MathNode.Sum(new ValueList<MathNode.SumTerm>(sum.Terms.Select(term => term with { Node = Decimal(term.Node) }))),
        // Iloczyn: każdy czynnik.
        MathNode.Product product => new MathNode.Product(Map(product.Factors)),
        // Potęga: podstawa i wykładnik.
        MathNode.Power power => new MathNode.Power(Decimal(power.Base), Decimal(power.Exponent)),
        // Nawias.
        MathNode.Group group => new MathNode.Group(Decimal(group.Inner)),
        // Funkcja: argument.
        MathNode.Function function => function with { Argument = Decimal(function.Argument) },
        // Równanie: obie strony.
        MathNode.Equation equation => new MathNode.Equation(Map(equation.Sides)),
        // Wiersz: każdy element.
        MathNode.Row row => new MathNode.Row(Map(row.Items)),
        // Ramka: wnętrze.
        MathNode.Boxed boxed => new MathNode.Boxed(Decimal(boxed.Inner)),
        // Skok: argument.
        MathNode.Step step => new MathNode.Step(Decimal(step.Argument)),
        // Reszta bez zmian.
        _ => node,
    };

    // Lista węzłów po zamianie liczb.
    private ValueList<MathNode> Map(IEnumerable<MathNode> nodes) => new(nodes.Select(Decimal));
}
