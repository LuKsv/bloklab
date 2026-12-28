// Biblioteki: liczby całkowite i tekst.
using System.Numerics;
using System.Text;

// Przestrzeń nazw wyświetlania wzorów.
namespace BlokLab.Algebra.Display;

/// <summary>
/// A <see cref="MathNode"/> as Polish spoken words for screen readers (LDZ-027): <c>x(t) = 2e^(−2t)</c> is
/// „x od t równa się dwa e do potęgi minus dwa t”, <c>y″</c> is „y bis”, <c>s²</c> is „s kwadrat”, a fraction
/// of more than two plain parts is „ułamek, licznik: …, mianownik: …”. Integers up to twenty are words, larger
/// ones digits (screen readers say them), decimals use the decimal comma.
/// </summary>
// Zamienia drzewo wzoru na zapis mówiony po polsku (dla czytników ekranu).
public static class SpokenFormatter
{
    // Słowa liczb od zera do dwudziestu.
    private static readonly string[] NumberWords =
    [
        "zero", "jeden", "dwa", "trzy", "cztery", "pięć", "sześć", "siedem", "osiem", "dziewięć", "dziesięć",
        "jedenaście", "dwanaście", "trzynaście", "czternaście", "piętnaście", "szesnaście", "siedemnaście", "osiemnaście", "dziewiętnaście", "dwadzieścia",
    ];

    // Nazwy liter greckich (litera albo jej nazwa łacińska).
    private static readonly Dictionary<string, string> GreekNames = new(StringComparer.Ordinal)
    {
        ["α"] = "alfa",
        ["β"] = "beta",
        ["γ"] = "gamma",
        ["δ"] = "delta",
        ["ε"] = "epsilon",
        ["ζ"] = "dzeta",
        ["η"] = "eta",
        ["θ"] = "theta",
        ["λ"] = "lambda",
        ["μ"] = "mi",
        ["ξ"] = "ksi",
        ["π"] = "pi",
        ["ρ"] = "ro",
        ["σ"] = "sigma",
        ["τ"] = "tau",
        ["φ"] = "fi",
        ["ω"] = "omega",
        ["Ω"] = "omega",
    };

    /// <summary>The spoken Polish words of <paramref name="node"/>.</summary>
    // Zapis mówiony wzoru.
    public static string Format(MathNode node)
    {
        // Wzór nie może być null.
        ArgumentNullException.ThrowIfNull(node);
        // Słowa bez podwójnych spacji.
        return string.Join(' ', Say(node).Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    // Słowa jednego węzła.
    private static string Say(MathNode node) => node switch
    {
        // Liczba.
        MathNode.Number number => SayNumber(number),
        // Symbol (z indeksem).
        MathNode.Symbol symbol => SaySymbol(symbol),
        // Suma.
        MathNode.Sum sum => SaySum(sum),
        // Iloczyn.
        MathNode.Product product => SayProduct(product),
        // Ułamek.
        MathNode.Fraction fraction => SayFraction(fraction.Numerator, fraction.Denominator),
        // Potęga.
        MathNode.Power power => $"{SayBase(power.Base)} {SayExponent(power.Exponent)}",
        // Nawias.
        MathNode.Group group => $"nawias {Say(group.Inner)} zamknij nawias",
        // Równanie.
        MathNode.Equation equation => string.Join(" równa się ", equation.Sides.Select(Say)),
        // Tekst.
        MathNode.Text text => text.Value,
        // Funkcja zapisana wierszem „Y(s)”: „Y od s”.
        MathNode.Row { Items: [MathNode.Symbol name, MathNode.Group group] } => $"{Say(name)} od {Say(group.Inner)}",
        // Wiersz.
        MathNode.Row row => string.Join(' ', row.Items.Select(Say)),
        // Macierz: wiersze po kolei.
        MathNode.Matrix matrix => "macierz: " + string.Join("; ", matrix.Rows.Select((cells, i) => $"wiersz {SayInteger(i + 1)}: {string.Join(", ", cells.Select(Say))}")),
        // Pierwiastek.
        MathNode.Root root => root.Index is null ? $"pierwiastek z {Say(root.Radicand)}" : $"pierwiastek stopnia {Say(root.Index)} z {Say(root.Radicand)}",
        // Funkcja.
        MathNode.Function function => SayFunction(function),
        // Pochodna.
        MathNode.Derivative derivative => SayDerivative(derivative),
        // Wartość w punkcie.
        MathNode.Evaluated evaluated => evaluated.Variable is null ? $"{Say(evaluated.Expression)} od {Say(evaluated.Point)}" : $"{Say(evaluated.Expression)} dla {Say(evaluated.Variable)} równego {Say(evaluated.Point)}",
        // Granica jednostronna.
        MathNode.OneSided side => $"{Say(side.Value)} {(side.FromRight ? "plus" : "minus")}",
        // Skok jednostkowy.
        MathNode.Step step => $"skok jednostkowy od {Say(step.Argument)}",
        // Impuls Diraca.
        MathNode.Delta delta => $"delta Diraca od {Say(delta.Argument)}",
        // Wyróżnienie: sama treść.
        MathNode.Highlight highlight => Say(highlight.Inner),
        // Skreślenie.
        MathNode.Cancel cancel => $"skreślone {Say(cancel.Inner)}",
        // Granica.
        MathNode.Limit limit => $"granica przy {Say(limit.Variable)} dążącym do {Say(limit.Target)} z {Say(limit.Expression)}",
        // Ramka wyniku.
        MathNode.Boxed boxed => $"w ramce: {Say(boxed.Inner)}",
        // Ciąg równości: wiersze po przecinku.
        MathNode.AlignedChain chain => string.Join(", ", chain.Rows.Select(row => row.Left is null ? $"równa się {Say(row.Right)}" : $"{Say(row.Left)} równa się {Say(row.Right)}")),
        // Inny węzeł: błąd programu.
        _ => throw new InvalidOperationException($"Unknown display node {node.GetType().Name}."),
    };

    // Liczba: całkowita słowem, dziesiętna z przecinkiem, ułamek „a przez b”.
    private static string SayNumber(MathNode.Number number)
    {
        // Wartość.
        BigRational value = number.Value;
        // Całkowita (liczby wzoru są nieujemne, znak jest w sumie)…
        if (value.IsInteger)
        {
            // …słowem albo cyframi.
            return SayInteger(value.Numerator);
        }

        // Dziesiętna z przecinkiem albo ułamek.
        return number.Style == NumberStyle.Decimal
            ? NumberText.Decimal(value, ',')
            : $"{SayInteger(value.Numerator)} przez {SayInteger(value.Denominator)}";
    }

    // Liczba całkowita nieujemna: słowo do dwudziestu, dalej cyfry.
    private static string SayInteger(BigInteger value) => value <= 20 ? NumberWords[(int)value] : NumberText.Integer(value);

    // Symbol: litera (grecka nazwą) i indeks.
    private static string SaySymbol(MathNode.Symbol symbol)
    {
        // Litera albo jej nazwa.
        string letter = GreekNames.GetValueOrDefault(symbol.Letter, symbol.Letter);
        // Indeks po spacji (przecinek w indeksie też).
        return symbol.Subscript is null ? letter : $"{letter} {symbol.Subscript.Replace(',', ' ')}";
    }

    // Suma: „plus” i „minus” między składnikami.
    private static string SaySum(MathNode.Sum sum)
    {
        // Tekst.
        var text = new StringBuilder();
        // Każdy składnik…
        for (int i = 0; i < sum.Terms.Count; i++)
        {
            // …składnik.
            MathNode.SumTerm term = sum.Terms[i];
            // …znak przed nim (pierwszy dodatni bez znaku)…
            text.Append(i == 0 ? (term.Negative ? "minus " : "") : (term.Negative ? " minus " : " plus "));
            // …i jego słowa.
            text.Append(Say(term.Node));
        }

        // Suma.
        return text.ToString();
    }

    // Iloczyn: czynniki obok siebie, „razy” przed liczbą i po ułamku.
    private static string SayProduct(MathNode.Product product)
    {
        // Tekst.
        var text = new StringBuilder();
        // Każdy czynnik…
        for (int i = 0; i < product.Factors.Count; i++)
        {
            // …czynnik.
            MathNode factor = product.Factors[i];
            // …nie pierwszy: odstęp albo „razy”, gdy inaczej czytałoby się jak jedna liczba…
            if (i > 0)
            {
                // …według sąsiadów.
                text.Append(factor is MathNode.Number || product.Factors[i - 1] is MathNode.Fraction or MathNode.Number { Value.IsInteger: false } ? " razy " : " ");
            }

            // …słowa czynnika.
            text.Append(Say(factor));
        }

        // Iloczyn.
        return text.ToString();
    }

    // Ułamek: prosty „a przez b”, złożony z licznikiem i mianownikiem.
    private static string SayFraction(MathNode numerator, MathNode denominator) => IsPlain(numerator) && IsPlain(denominator)
        ? $"{Say(numerator)} przez {Say(denominator)}"
        : $"ułamek, licznik: {Say(numerator)}, mianownik: {Say(denominator)}";

    // Prosta część: liczba albo symbol.
    private static bool IsPlain(MathNode node) => node is MathNode.Number or MathNode.Symbol;

    // Podstawa potęgi: złożona w nawiasie.
    private static string SayBase(MathNode node) => IsPlain(node) || node is MathNode.Group or MathNode.Evaluated or MathNode.Function ? Say(node) : $"nawias {Say(node)} zamknij nawias";

    // Wykładnik: kwadrat, sześcian albo „do potęgi”.
    private static string SayExponent(MathNode exponent) => exponent switch
    {
        // Kwadrat.
        MathNode.Number { Value: { IsInteger: true } value } when value.Numerator == 2 => "kwadrat",
        // Sześcian.
        MathNode.Number { Value: { IsInteger: true } value } when value.Numerator == 3 => "sześcian",
        // Inny wykładnik.
        _ => $"do potęgi {Say(exponent)}",
    };

    // Funkcja: nazwa po polsku i argument.
    private static string SayFunction(MathNode.Function function) => function.Name switch
    {
        // Sinus.
        "sin" => $"sinus od {Say(function.Argument)}",
        // Cosinus.
        "cos" => $"cosinus od {Say(function.Argument)}",
        // Sinus hiperboliczny.
        "sinh" => $"sinus hiperboliczny od {Say(function.Argument)}",
        // Cosinus hiperboliczny.
        "cosh" => $"cosinus hiperboliczny od {Say(function.Argument)}",
        // Funkcja wykładnicza.
        "exp" => $"e do potęgi {Say(function.Argument)}",
        // Transformata.
        FormulaWords.Laplace => $"transformata Laplace’a z {Say(function.Argument)}",
        // Transformata odwrotna.
        FormulaWords.InverseLaplace => $"odwrotna transformata Laplace’a z {Say(function.Argument)}",
        // Inna: „f od x”.
        _ => $"{function.Name} od {Say(function.Argument)}",
    };

    // Pochodna: „prim”, „bis” albo „pochodna rzędu n”.
    private static string SayDerivative(MathNode.Derivative derivative)
    {
        // Funkcja pod pochodną.
        string subject = Say(derivative.Subject);
        // Zapis z kreskami…
        if (derivative.Notation == DerivativeNotation.Prime)
        {
            // …prim, bis albo rząd.
            return derivative.Order switch
            {
                // Pierwsza.
                1 => $"{subject} prim",
                // Druga.
                2 => $"{subject} bis",
                // Wyższa.
                _ => $"pochodna rzędu {SayInteger(derivative.Order)} z {subject}",
            };
        }

        // Zapis Leibniza: pochodna po zmiennej.
        return derivative.Order == 1
            ? $"pochodna {subject} po {derivative.Variable}"
            : $"pochodna rzędu {SayInteger(derivative.Order)} z {subject} po {derivative.Variable}";
    }
}
