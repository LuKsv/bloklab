using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Laplace;

/// <summary>The exact response y(t) of a transfer function to an impulse, a step or a ramp, found by partial fractions and the inverse table.</summary>
public sealed class AnalyticResponse
{
    private AnalyticResponse(ResponseInput input, RationalFunction transfer, RationalFunction output, PartialFractions expansion, TimeFunction time)
    {
        Input = input;
        Transfer = transfer;
        Output = output;
        Expansion = expansion;
        Time = time;
    }

    /// <summary>The input signal.</summary>
    public ResponseInput Input { get; }

    /// <summary>G(s).</summary>
    public RationalFunction Transfer { get; }

    /// <summary>Y(s) = G(s)·U(s).</summary>
    public RationalFunction Output { get; }

    /// <summary>The partial fractions of Y(s).</summary>
    public PartialFractions Expansion { get; }

    /// <summary>The response y(t) for t ≥ 0.</summary>
    public TimeFunction Time { get; }

    /// <summary>The transform of the input.</summary>
    public static RationalFunction InputTransform(ResponseInput input) => input switch
    {
        ResponseInput.Impulse => RationalFunction.One,
        ResponseInput.Step => new RationalFunction(Polynomial.One, Polynomial.Of(Symbol.S)),
        ResponseInput.Ramp => new RationalFunction(Polynomial.One, Polynomial.Of(Symbol.S) * Polynomial.Of(Symbol.S)),
        _ => throw new ArgumentOutOfRangeException(nameof(input)),
    };

    /// <summary>Computes the response.</summary>
    /// <param name="transfer">A transfer function of s only (numbers as parameters).</param>
    /// <exception cref="ArgumentException">Y(s) is improper (the response has an impulse) or has poles the table lacks.</exception>
    public static AnalyticResponse Of(RationalFunction transfer, ResponseInput input)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        RationalFunction output = transfer * InputTransform(input);
        PartialFractions expansion = PartialFractions.Of(output, Symbol.S);
        return new AnalyticResponse(input, transfer, output, expansion, InverseLaplace.Of(expansion));
    }

    /// <summary>The solution in steps: Y(s), the expansion, the table, y(t); verified by transforming y(t) back.</summary>
    public Solution Explain()
    {
        string signal = Input switch { ResponseInput.Impulse => "impulsu jednostkowego", ResponseInput.Step => "skoku jednostkowego", _ => "narastającego liniowo (rampy)" };
        MathNode inputNode = DisplayBuilder.FromRational(InputTransform(Input));
        MathNode y = MathNode.RowOf(new MathNode.Symbol("Y"), new MathNode.Group(new MathNode.Symbol("s")));
        MathNode g = MathNode.RowOf(new MathNode.Symbol("G"), new MathNode.Group(new MathNode.Symbol("s")));
        MathNode u = MathNode.RowOf(new MathNode.Symbol("U"), new MathNode.Group(new MathNode.Symbol("s")));
        List<SolutionStep> steps =
        [
            new SolutionStep(1, "Transformata odpowiedzi", "laplace.response.transform",
                new RichTextBuilder().AddText($"Odpowiedź na wymuszenie {signal} to Y(s) = G(s)·U(s).").Build(),
                [MathNode.EquationOf(u, inputNode), MathNode.EquationOf(y, MathNode.ProductOf(g, u), DisplayBuilder.FromRational(Output))]),
            new SolutionStep(2, "Rozkład na ułamki proste", "laplace.response.fractions",
                new RichTextBuilder().AddText("Rozkładamy Y(s) na ułamki proste (szczegóły rozkładu: metoda zasłaniania i porównania współczynników).").Build(),
                [MathNode.EquationOf(y, Expansion.ToMathNode())]),
            new SolutionStep(3, "Odwrócenie transformatą", "laplace.response.table",
                new RichTextBuilder().AddText("Każdy ułamek odwracamy według tabeli transformat: 1/s → 1, 1/(s − p) → e^(pt), 1/(s − p)ⁿ → tⁿ⁻¹e^(pt)/(n − 1)!, ω/((s − p)² + ω²) → e^(pt) sin ωt.").Build(),
                [MathNode.EquationOf(MathNode.RowOf(new MathNode.Symbol("y"), new MathNode.Group(new MathNode.Symbol("t"))), Time.ToMathNode())]),
        ];

        bool verified = Time.ToLaplace() == Output;
        List<string> warnings = [];
        if (!Time.Decays)
        {
            warnings.Add("Odpowiedź nie wygasa do zera: układ ma biegun w zerze lub w prawej półpłaszczyźnie, albo wymuszenie jest niezanikające.");
        }

        return new Solution(
            "Odpowiedź układu",
            "Transformata Laplace'a i ułamki proste",
            steps,
            MathNode.EquationOf(MathNode.RowOf(new MathNode.Symbol("y"), new MathNode.Group(new MathNode.Symbol("t"))), Time.ToMathNode()),
            warnings,
            verified ? ["transformata wyniku"] : null);
    }
}
