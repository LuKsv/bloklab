// Biblioteka z dużymi liczbami całkowitymi.
using System.Numerics;

// Przestrzeń nazw wyświetlania wzorów.
namespace BlokLab.Algebra.Display;

/// <summary>
/// How all numbers of a formula are written: as fractions, or as decimals with at most <see cref="Digits"/> fraction digits
/// (rounded half up, trailing zeros dropped) and a comma or a dot. <see cref="Apply"/> rewrites a display tree, so every formatter shows it.
/// </summary>
// Sposób zapisu liczb we wzorze (ułamki albo dziesiętne z daną liczbą cyfr i separatorem); rekord z wartościami domyślnymi.
public sealed record NumberFormat(NumberStyle Style = NumberStyle.Fraction, int Digits = 3, char Separator = ',')
{
    /// <summary>Exact fractions (<c>1/3</c>).</summary>
    // Gotowy format: dokładne ułamki.
    public static NumberFormat Fractions { get; } = new();

    /// <summary>Decimals with <paramref name="digits"/> fraction digits and a comma (<c>0,333</c>).</summary>
    // Format dziesiętny z daną liczbą cyfr po przecinku.
    public static NumberFormat Decimals(int digits = 3, char separator = ',') => new(NumberStyle.Decimal, digits, separator);

    /// <summary>The tree with every number written in this format.</summary>
    // Przepisuje drzewo wzoru tak, żeby każda liczba miała ten format.
    public MathNode Apply(MathNode node)
    {
        // Drzewo nie może być null.
        ArgumentNullException.ThrowIfNull(node);
        // Liczba cyfr musi być w rozsądnym zakresie…
        if (Digits is < 0 or > 30)
        {
            // …inaczej zgłaszamy błąd.
            throw new ArgumentOutOfRangeException(nameof(Digits), "Between 0 and 30 digits.");
        }

        // Przepisujemy drzewo rekurencyjnie.
        return Rewrite(node);
    }

    // Przepisuje jeden węzeł drzewa; switch po typie węzła (dopasowanie wzorców, polimorfizm danych).
    private MathNode Rewrite(MathNode node) => node switch
    {
        // Liczba: zmieniamy jej zapis.
        MathNode.Number n => RewriteNumber(n),
        // Suma: przepisujemy każdy składnik (with tworzy kopię rekordu z innym polem).
        MathNode.Sum s => new MathNode.Sum(new ValueList<MathNode.SumTerm>(s.Terms.Select(t => t with { Node = Rewrite(t.Node) }))),
        // Iloczyn: przepisujemy czynniki.
        MathNode.Product p => new MathNode.Product(Map(p.Factors)),
        // Ułamek: przepisujemy licznik i mianownik.
        MathNode.Fraction f => new MathNode.Fraction(Rewrite(f.Numerator), Rewrite(f.Denominator)),
        // Potęga: przepisujemy podstawę (wykładnik zostaje).
        MathNode.Power p => new MathNode.Power(Rewrite(p.Base), p.Exponent),
        // Nawias: przepisujemy wnętrze.
        MathNode.Group g => new MathNode.Group(Rewrite(g.Inner)),
        // Macierz: przepisujemy każdy wiersz.
        MathNode.Matrix m => m with { Rows = new ValueList<ValueList<MathNode>>(m.Rows.Select(Map)) },
        // Równanie: przepisujemy strony.
        MathNode.Equation e => new MathNode.Equation(Map(e.Sides)),
        // Wiersz elementów: przepisujemy elementy.
        MathNode.Row r => new MathNode.Row(Map(r.Items)),
        // Inne węzły (symbole, tekst) zostają bez zmian.
        _ => node,
    };

    // Przepisuje listę węzłów.
    private ValueList<MathNode> Map(IEnumerable<MathNode> nodes) => new(nodes.Select(Rewrite));

    // Zmienia zapis jednej liczby.
    private MathNode.Number RewriteNumber(MathNode.Number number)
    {
        // Liczby całkowite się nie zmieniają.
        if (number.Value.IsInteger)
        {
            // Zwracamy bez zmian.
            return number;
        }

        // Format ułamkowy…
        if (Style != NumberStyle.Decimal)
        {
            // …zapisujemy liczbę jako zwykły ułamek.
            return new MathNode.Number(number.Value);
        }

        // 10 do potęgi liczby cyfr.
        BigInteger scale = BigInteger.Pow(10, Digits);
        // Zaokrąglenie „połówki w górę”: (2·p·10^k + q)/(2q), dzielenie całkowite.
        BigInteger scaled = ((number.Value.Numerator * scale * 2) + number.Value.Denominator) / (number.Value.Denominator * 2);
        // Nowa liczba: zaokrąglona wartość, zapisywana dziesiętnie z wybranym separatorem.
        return new MathNode.Number(new BigRational(scaled, scale), NumberStyle.Decimal, Separator);
    }
}
