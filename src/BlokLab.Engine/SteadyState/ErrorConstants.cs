using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.SteadyState;

/// <summary>
/// The type of a unity-feedback system and its error constants, from the open-loop transfer function <c>G₀(s)</c>:
/// the type is the number of integrators (the order of the pole at <c>s = 0</c>, not below zero),
/// <c>Kp = lim G₀</c>, <c>Kv = lim s·G₀</c>, <c>Ka = lim s²·G₀</c> for <c>s → 0</c>.
/// </summary>
public sealed record ErrorConstants(RationalFunction OpenLoop, int Type, ErrorConstant Kp, ErrorConstant Kv, ErrorConstant Ka)
{
    /// <summary>Computes the type and the constants of <paramref name="openLoop"/> (a function of <c>s</c> and possibly of parameters).</summary>
    public static ErrorConstants Of(RationalFunction openLoop)
    {
        ArgumentNullException.ThrowIfNull(openLoop);
        if (openLoop.IsZero)
        {
            ErrorConstant zero = ErrorConstant.Of(RationalFunction.Zero);
            return new ErrorConstants(openLoop, 0, zero, zero, zero);
        }

        (int numeratorOrder, Polynomial numeratorLowest) = Lowest(openLoop.Numerator);
        (int denominatorOrder, Polynomial denominatorLowest) = Lowest(openLoop.Denominator);
        // Integrators minus zeros at the origin: a pole of order p at zero makes G₀ ≈ c·s^(−p).
        int order = denominatorOrder - numeratorOrder;
        RationalFunction c = new(numeratorLowest, denominatorLowest);
        ErrorConstant Constant(int power) => (power - order) switch
        {
            > 0 => ErrorConstant.Of(RationalFunction.Zero),
            0 => ErrorConstant.Of(c),
            _ => ErrorConstant.Infinity,
        };

        return new ErrorConstants(openLoop, Math.Max(0, order), Constant(0), Constant(1), Constant(2));
    }

    /// <summary>The constant of the given kind: 0 for Kp, 1 for Kv, 2 for Ka.</summary>
    public ErrorConstant this[int power] => power switch
    {
        0 => Kp,
        1 => Kv,
        2 => Ka,
        _ => throw new ArgumentOutOfRangeException(nameof(power)),
    };

    /// <summary>The solution in steps: the type, then the three limits with their values.</summary>
    public Solution Explain()
    {
        MathNode open = DisplayBuilder.FromRational(OpenLoop);
        MathNode g0 = new MathNode.Symbol("G", "0");
        List<SolutionStep> steps =
        [
            new(1, "Transmitancja otwartego toru", "uchyb.open-loop",
                new RichTextBuilder().AddText("Przy sprzężeniu jednostkowym uchyb ustalony zależy od transmitancji toru otwartego G₀(s).").Build(),
                [MathNode.EquationOf(new MathNode.Row(new ValueList<MathNode>([g0, new MathNode.Text("(s)")])), open)]),
            new(2, "Typ układu", "uchyb.type",
                new RichTextBuilder().AddText("Typ układu to liczba całkowań, czyli krotność bieguna w s = 0: ").AddStrong(Type.ToString(System.Globalization.CultureInfo.InvariantCulture)).AddText(".").Build()),
        ];
        string[] names = ["Kp", "Kv", "Ka"];
        string[] limits = ["lim G₀(s)", "lim s·G₀(s)", "lim s²·G₀(s)"];
        for (int power = 0; power < 3; power++)
        {
            ErrorConstant constant = this[power];
            MathNode value = constant.Value is { } finite ? DisplayBuilder.FromRational(finite) : new MathNode.Text("∞");
            steps.Add(new SolutionStep(steps.Count + 1, $"Stała {names[power]}", "uchyb.constant",
                new RichTextBuilder().AddText($"{names[power]} = {limits[power]} przy s → 0.").Build(),
                [MathNode.EquationOf(new MathNode.Symbol("K", names[power][1].ToString()), new MathNode.Text(limits[power] + " (s → 0)"), value)]));
        }

        MathNode result = new MathNode.Row(new ValueList<MathNode>(
        [
            new MathNode.Text($"typ {Type}, "),
            new MathNode.Text("Kp = "), Show(Kp), new MathNode.Text(", Kv = "), Show(Kv), new MathNode.Text(", Ka = "), Show(Ka),
        ]));
        return new Solution("Typ układu i stałe uchybowe", "Stałe uchybowe", steps, result);
    }

    private static MathNode Show(ErrorConstant constant) => constant.Value is { } value ? DisplayBuilder.FromRational(value) : new MathNode.Text("∞");

    // The order of the lowest power of s with a non-zero coefficient and that coefficient (a polynomial of the parameters).
    internal static (int Order, Polynomial Coefficient) Lowest(Polynomial polynomial)
    {
        // The coefficients come from the highest power: index i belongs to s^(degree − i).
        IReadOnlyList<Polynomial> coefficients = polynomial.CoefficientsIn(Symbol.S);
        int last = coefficients.Count - 1;
        while (coefficients[last].IsZero)
        {
            last--;
        }

        return (coefficients.Count - 1 - last, coefficients[last]);
    }
}
