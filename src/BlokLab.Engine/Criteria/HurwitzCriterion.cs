// Biblioteki: niezmienne tablice, wielomiany, wzory, wyznaczniki i rozwiązania.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw kryteriów stabilności.
namespace BlokLab.Engine.Criteria;

/// <summary>
/// The Hurwitz criterion: the Hurwitz matrix of <c>a₀sⁿ + a₁sⁿ⁻¹ + … + aₙ</c> has the entries <c>H[i][j] = a₂ⱼ₋ᵢ</c> (zero outside the polynomial)
/// and the system is asymptotically stable exactly when <c>a₀ &gt; 0</c> and all the leading principal minors Δ₁ … Δₙ are positive.
/// </summary>
// Kryterium Hurwitza: macierz Hurwitza i jej minory.
public static class HurwitzCriterion
{
    /// <summary>The Hurwitz matrix, n × n, with polynomial entries (numbers or functions of the parameters).</summary>
    // Macierz Hurwitza n×n.
    public static ImmutableArray<ImmutableArray<Polynomial>> Matrix(CharacteristicPolynomial polynomial)
    {
        // Wielomian musi być podany.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Stopień.
        int n = polynomial.Degree;
        // Element (i, j) to a₍₂j−i₎.
        return [.. Enumerable.Range(1, n).Select(i => ImmutableArray.CreateRange(Enumerable.Range(1, n).Select(j => Coefficient(polynomial, (2 * j) - i))))];
    }

    /// <summary>The leading principal minors Δ₁ … Δₙ (by Bareiss' fraction-free determinant).</summary>
    // Minory główne Δ₁ … Δₙ.
    public static ImmutableArray<Polynomial> Minors(CharacteristicPolynomial polynomial)
    {
        // Macierz.
        ImmutableArray<ImmutableArray<Polynomial>> matrix = Matrix(polynomial);
        // Wyznaczniki lewych górnych rogów (metoda Bareissa).
        return [.. Enumerable.Range(1, matrix.Length).Select(k => BareissDeterminant.Calculate([.. matrix.Take(k).Select(row => ImmutableArray.CreateRange(row.Take(k)))]))];
    }

    /// <summary>
    /// Whether a numeric polynomial is asymptotically stable; null when it has a parameter. A negative leading coefficient is handled by
    /// changing the sign of the whole polynomial.
    /// </summary>
    // Czy wielomian liczbowy jest stabilny (brak dla parametrów).
    public static bool? IsStable(CharacteristicPolynomial polynomial)
    {
        // Wielomian musi być podany.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Z parametrami nie rozstrzygamy.
        if (!polynomial.IsNumeric)
        {
            // Brak.
            return null;
        }

        // Znaki a₀ i minorów.
        int[] signs = Signs(polynomial, RationalValues(polynomial));
        // Werdykt ze znaków.
        return IsStable(signs);
    }

    /// <summary>The values of one parameter for which the system is stable; null unless the polynomial has exactly one parameter.</summary>
    // Warunki na jeden parametr.
    public static ParameterConditions? Conditions(CharacteristicPolynomial polynomial)
    {
        // Wielomian musi być podany.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Tylko jeden parametr.
        if (polynomial.Parameters.Length != 1)
        {
            // Brak.
            return null;
        }

        // Parametr.
        Symbol parameter = polynomial.Parameters[0];
        // a₀ i minory jako funkcje parametru.
        RationalFunction[] values = [.. new[] { polynomial.Coefficients[0] }.Concat(Minors(polynomial)).Select(RationalFunction.FromPolynomial)];
        // Przedziały, w których wszystkie są dodatnie.
        return new ParameterConditions(parameter, ParameterSets.Intervals(parameter, values, IsStable));
    }

    /// <summary>The solution step by step: the matrix, every minor with its value and the conclusion (for a numeric polynomial).</summary>
    // Tłumaczy kryterium krok po kroku.
    public static Solution Explain(CharacteristicPolynomial polynomial)
    {
        // Wielomian musi być podany.
        ArgumentNullException.ThrowIfNull(polynomial);
        // Wielomian jako wzór.
        MathNode characteristic = DisplayBuilder.FromPolynomial(polynomial.Polynomial);
        // Krok: wielomian.
        List<SolutionStep> steps =
        [
            new(1, "Wielomian charakterystyczny", "hurwitz.polynomial",
                new RichTextBuilder().AddText("Układ jest stabilny asymptotycznie, gdy a₀ > 0 i wszystkie minory główne macierzy Hurwitza są dodatnie.").Build(),
                [MathNode.EquationOf(new MathNode.Symbol("W"), characteristic)]),
        ];
        // Macierz.
        ImmutableArray<ImmutableArray<Polynomial>> matrix = Matrix(polynomial);
        // Krok: macierz Hurwitza.
        steps.Add(new SolutionStep(2, "Macierz Hurwitza", "hurwitz.matrix",
            new RichTextBuilder().AddText("W i-tym wierszu i j-tej kolumnie stoi współczynnik a przy s w potędze n − (2j − i); poza wielomianem wpisujemy zera. Pierwszy wiersz to a₁, a₃, a₅…, drugi a₀, a₂, a₄…").Build(),
            [Show(matrix)]));
        // Minory.
        ImmutableArray<Polynomial> minors = Minors(polynomial);
        // Każdy minor.
        for (int k = 1; k <= minors.Length; k++)
        {
            // Lewy górny róg k×k.
            ImmutableArray<ImmutableArray<Polynomial>> part = [.. matrix.Take(k).Select(row => ImmutableArray.CreateRange(row.Take(k)))];
            // Krok z minorem.
            steps.Add(new SolutionStep(steps.Count + 1, $"Minor Δ{k}", "hurwitz.minor",
                new RichTextBuilder().AddText($"Wyznacznik lewego górnego rogu {k}×{k}.").Build(),
                [MathNode.EquationOf(new MathNode.Symbol("Δ", k.ToString(System.Globalization.CultureInfo.InvariantCulture)), Show(part), DisplayBuilder.FromPolynomial(minors[k - 1]))]));
        }

        // Ostrzeżenia.
        List<string> warnings = [];
        // Wniosek.
        string conclusion;
        // Wielomian liczbowy.
        if (polynomial.IsNumeric)
        {
            // Werdykt.
            bool stable = IsStable(polynomial) == true;
            // Tekst wniosku.
            conclusion = stable
                ? "a₀ i wszystkie minory są dodatnie: układ jest asymptotycznie stabilny."
                : "Któryś z warunków (a₀ > 0, Δₖ > 0) nie jest spełniony: układ nie jest asymptotycznie stabilny.";
            // Krok: wniosek.
            steps.Add(new SolutionStep(steps.Count + 1, "Wniosek", "hurwitz.verdict", new RichTextBuilder().AddText(conclusion).Build()));
        }
        // Jeden parametr.
        else if (Conditions(polynomial) is { } conditions)
        {
            // Tekst warunków.
            conclusion = conditions.Text();
            // Krok: warunki.
            steps.Add(new SolutionStep(steps.Count + 1, "Warunki na parametr", "hurwitz.conditions",
                new RichTextBuilder().AddText($"Wszystkie minory muszą być dodatnie jednocześnie. Zbiór wartości {conditions.Parameter.Name}: ").AddStrong(conclusion).Build()));
        }
        // Kilka parametrów.
        else
        {
            // Ostrzeżenie.
            warnings.Add("Wielomian ma więcej niż jeden parametr: warunki na parametry nie są wyznaczane.");
        }

        // Rozwiązanie.
        return new Solution($"Kryterium Hurwitza dla {UnicodeFormatter.Format(characteristic)}", "Kryterium Hurwitza", steps, Show(matrix), warnings);
    }

    // a₀ is the first coefficient; entries outside the polynomial are zero.
    private static Polynomial Coefficient(CharacteristicPolynomial polynomial, int index) =>
        index >= 0 && index <= polynomial.Degree ? polynomial.Coefficients[index] : Polynomial.Zero;

    // a₀ i minory jako funkcje wymierne.
    private static RationalFunction[] RationalValues(CharacteristicPolynomial polynomial) =>
        [.. new[] { polynomial.Coefficients[0] }.Concat(Minors(polynomial)).Select(RationalFunction.FromPolynomial)];

    // The signs of a₀, Δ₁ … Δₙ of a numeric polynomial.
    private static int[] Signs(CharacteristicPolynomial polynomial, RationalFunction[] values) =>
        [.. values.Select(value => value.IsZero ? 0 : value.Numerator.Terms[0].Coefficient.Sign * value.Denominator.Terms[0].Coefficient.Sign)];

    // signs = [sign a₀, sign Δ₁, …]; for a₀ < 0 the polynomial is multiplied by −1, which turns Δₖ into (−1)ᵏ Δₖ.
    private static bool IsStable(int[] signs)
    {
        // a₀ > 0: wszystkie minory dodatnie.
        if (signs[0] > 0)
        {
            // Warunek.
            return signs.Skip(1).All(sign => sign > 0);
        }

        // a₀ < 0: znaki naprzemienne (wielomian razy −1).
        return signs[0] < 0 && signs.Skip(1).Select((sign, index) => (index + 1) % 2 == 0 ? sign : -sign).All(sign => sign > 0);
    }

    // Macierz wielomianów jako wzór.
    private static MathNode Show(ImmutableArray<ImmutableArray<Polynomial>> matrix) =>
        new MathNode.Matrix(new ValueList<ValueList<MathNode>>(matrix.Select(row => new ValueList<MathNode>(row.Select(DisplayBuilder.FromPolynomial)))));
}
