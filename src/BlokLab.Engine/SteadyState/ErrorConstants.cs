// Biblioteki: funkcje wymierne, wzory i rozwiązania.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw uchybu ustalonego.
namespace BlokLab.Engine.SteadyState;

/// <summary>
/// The type of a unity-feedback system and its error constants, from the open-loop transfer function <c>G₀(s)</c>:
/// the type is the number of integrators (the order of the pole at <c>s = 0</c>, not below zero),
/// <c>Kp = lim G₀</c>, <c>Kv = lim s·G₀</c>, <c>Ka = lim s²·G₀</c> for <c>s → 0</c>.
/// </summary>
// Typ układu i stałe uchybowe Kp, Kv, Ka toru otwartego.
public sealed record ErrorConstants(RationalFunction OpenLoop, int Type, ErrorConstant Kp, ErrorConstant Kv, ErrorConstant Ka)
{
    /// <summary>Computes the type and the constants of <paramref name="openLoop"/> (a function of <c>s</c> and possibly of parameters).</summary>
    // Liczy typ i stałe.
    public static ErrorConstants Of(RationalFunction openLoop)
    {
        // Transmitancja musi być podana.
        ArgumentNullException.ThrowIfNull(openLoop);
        // Zero: wszystkie stałe zero.
        if (openLoop.IsZero)
        {
            // Stała zero.
            ErrorConstant zero = ErrorConstant.Of(RationalFunction.Zero);
            // Typ 0 i stałe zero.
            return new ErrorConstants(openLoop, 0, zero, zero, zero);
        }

        // Najniższa potęga s w liczniku.
        (int numeratorOrder, Polynomial numeratorLowest) = Lowest(openLoop.Numerator);
        // Najniższa potęga s w mianowniku.
        (int denominatorOrder, Polynomial denominatorLowest) = Lowest(openLoop.Denominator);
        // Integrators minus zeros at the origin: a pole of order p at zero makes G₀ ≈ c·s^(−p).
        int order = denominatorOrder - numeratorOrder;
        // Współczynnik c przy najniższych potęgach.
        RationalFunction c = new(numeratorLowest, denominatorLowest);
        // Stała dla potęgi s: zero, c albo nieskończoność.
        ErrorConstant Constant(int power) => (power - order) switch
        {
            // Potęga większa niż typ: zero.
            > 0 => ErrorConstant.Of(RationalFunction.Zero),
            // Równa typowi: c.
            0 => ErrorConstant.Of(c),
            // Mniejsza: nieskończoność.
            _ => ErrorConstant.Infinity,
        };

        // Typ i trzy stałe.
        return new ErrorConstants(openLoop, Math.Max(0, order), Constant(0), Constant(1), Constant(2));
    }

    /// <summary>The constant of the given kind: 0 for Kp, 1 for Kv, 2 for Ka.</summary>
    // Stała dla potęgi 0, 1 albo 2.
    public ErrorConstant this[int power] => power switch
    {
        // Kp.
        0 => Kp,
        // Kv.
        1 => Kv,
        // Ka.
        2 => Ka,
        // Inna potęga to błąd.
        _ => throw new ArgumentOutOfRangeException(nameof(power)),
    };

    /// <summary>The solution in steps: the type, then the three limits with their values.</summary>
    // Tłumaczy typ i stałe krok po kroku.
    public Solution Explain()
    {
        // Wzór toru otwartego.
        MathNode open = DisplayBuilder.FromRational(OpenLoop);
        // Symbol G₀.
        MathNode g0 = new MathNode.Symbol("G", "0");
        // Kroki: tor otwarty i typ.
        List<SolutionStep> steps =
        [
            new(1, "Transmitancja otwartego toru", "uchyb.open-loop",
                new RichTextBuilder().AddText("Przy sprzężeniu jednostkowym uchyb ustalony zależy od transmitancji toru otwartego G₀(s).").Build(),
                [MathNode.EquationOf(new MathNode.Row(new ValueList<MathNode>([g0, new MathNode.Text("(s)")])), open)]),
            new(2, "Typ układu", "uchyb.type",
                new RichTextBuilder().AddText("Typ układu to liczba całkowań, czyli krotność bieguna w s = 0: ").AddStrong(Type.ToString(System.Globalization.CultureInfo.InvariantCulture)).AddText(".").Build()),
        ];
        // Nazwy stałych.
        string[] names = ["Kp", "Kv", "Ka"];
        // Wzory granic.
        string[] limits = ["lim G₀(s)", "lim s·G₀(s)", "lim s²·G₀(s)"];
        // Każda stała.
        for (int power = 0; power < 3; power++)
        {
            // Stała.
            ErrorConstant constant = this[power];
            // Wartość albo ∞.
            MathNode value = constant.Value is { } finite ? DisplayBuilder.FromRational(finite) : new MathNode.Text("∞");
            // Krok ze stałą.
            steps.Add(new SolutionStep(steps.Count + 1, $"Stała {names[power]}", "uchyb.constant",
                new RichTextBuilder().AddText($"{names[power]} = {limits[power]} przy s → 0.").Build(),
                [MathNode.EquationOf(new MathNode.Symbol("K", names[power][1].ToString()), new MathNode.Text(limits[power] + " (s → 0)"), value)]));
        }

        // Wynik: typ i stałe.
        MathNode result = new MathNode.Row(new ValueList<MathNode>(
        [
            new MathNode.Text($"typ {Type}, "),
            new MathNode.Text("Kp = "), Show(Kp), new MathNode.Text(", Kv = "), Show(Kv), new MathNode.Text(", Ka = "), Show(Ka),
        ]));
        // Rozwiązanie.
        return new Solution("Typ układu i stałe uchybowe", "Stałe uchybowe", steps, result);
    }

    // Stała jako wzór (∞ dla nieskończonej).
    private static MathNode Show(ErrorConstant constant) => constant.Value is { } value ? DisplayBuilder.FromRational(value) : new MathNode.Text("∞");

    // The order of the lowest power of s with a non-zero coefficient and that coefficient (a polynomial of the parameters).
    internal static (int Order, Polynomial Coefficient) Lowest(Polynomial polynomial)
    {
        // The coefficients come from the highest power: index i belongs to s^(degree − i).
        IReadOnlyList<Polynomial> coefficients = polynomial.CoefficientsIn(Symbol.S);
        // Ostatni niezerowy współczynnik.
        int last = coefficients.Count - 1;
        // Szukamy od końca.
        while (coefficients[last].IsZero)
        {
            // Poprzedni.
            last--;
        }

        // Potęga i współczynnik.
        return (coefficients.Count - 1 - last, coefficients[last]);
    }
}
