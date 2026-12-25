// Przestrzenie nazw projektu.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw transformaty Laplace’a.
namespace BlokLab.Engine.Laplace;

/// <summary>The exact response y(t) of a transfer function to an impulse, a step or a ramp, found by partial fractions and the inverse table.</summary>
// Dokładna odpowiedź układu G(s) na impuls, skok albo rampę.
public sealed class AnalyticResponse
{
    // Konstruktor prywatny: zapamiętuje wyniki.
    private AnalyticResponse(ResponseInput input, RationalFunction transfer, RationalFunction output, PartialFractions expansion, TimeFunction time)
    {
        // Wejście.
        Input = input;
        // Transmitancja.
        Transfer = transfer;
        // Y(s).
        Output = output;
        // Rozkład.
        Expansion = expansion;
        // y(t).
        Time = time;
    }

    /// <summary>The input signal.</summary>
    // Rodzaj wejścia.
    public ResponseInput Input { get; }

    /// <summary>G(s).</summary>
    // G(s).
    public RationalFunction Transfer { get; }

    /// <summary>Y(s) = G(s)·U(s).</summary>
    // Y(s) = G(s)·U(s).
    public RationalFunction Output { get; }

    /// <summary>The partial fractions of Y(s).</summary>
    // Rozkład Y(s) na ułamki proste.
    public PartialFractions Expansion { get; }

    /// <summary>The response y(t) for t ≥ 0.</summary>
    // y(t).
    public TimeFunction Time { get; }

    /// <summary>The transform of the input.</summary>
    // U(s) dla wejścia…
    public static RationalFunction InputTransform(ResponseInput input) => input switch
    {
        // …impuls: 1…
        ResponseInput.Impulse => RationalFunction.One,
        // …skok: 1/s…
        ResponseInput.Step => new RationalFunction(Polynomial.One, Polynomial.Of(Symbol.S)),
        // …rampa: 1/s²…
        ResponseInput.Ramp => new RationalFunction(Polynomial.One, Polynomial.Of(Symbol.S) * Polynomial.Of(Symbol.S)),
        // …inne: błąd.
        _ => throw new ArgumentOutOfRangeException(nameof(input)),
    };

    /// <summary>Computes the response.</summary>
    /// <param name="transfer">A transfer function of s only (numbers as parameters).</param>
    /// <exception cref="ArgumentException">Y(s) is improper (the response has an impulse) or has poles the table lacks.</exception>
    // Liczy odpowiedź.
    public static AnalyticResponse Of(RationalFunction transfer, ResponseInput input)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(transfer);
        // Y(s).
        RationalFunction output = transfer * InputTransform(input);
        // Ułamki proste.
        PartialFractions expansion = PartialFractions.Of(output, Symbol.S);
        // Odpowiedź z odwrotną transformatą.
        return new AnalyticResponse(input, transfer, output, expansion, InverseLaplace.Of(expansion));
    }

    /// <summary>The solution in steps: Y(s), the expansion, the table, y(t); verified by transforming y(t) back.</summary>
    // Rozwiązanie krok po kroku.
    public Solution Explain()
    {
        // Nazwa wejścia.
        string signal = Input switch { ResponseInput.Impulse => "impulsu jednostkowego", ResponseInput.Step => "skoku jednostkowego", _ => "narastającego liniowo (rampy)" };
        // U(s).
        MathNode inputNode = DisplayBuilder.FromRational(InputTransform(Input));
        // Y(s).
        MathNode y = MathNode.RowOf(new MathNode.Symbol("Y"), new MathNode.Group(new MathNode.Symbol("s")));
        // G(s).
        MathNode g = MathNode.RowOf(new MathNode.Symbol("G"), new MathNode.Group(new MathNode.Symbol("s")));
        // U(s) jako symbol.
        MathNode u = MathNode.RowOf(new MathNode.Symbol("U"), new MathNode.Group(new MathNode.Symbol("s")));
        // Kroki: transformata, ułamki, tablica.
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

        // Sprawdzenie: transformata wyniku.
        bool verified = Time.ToLaplace() == Output;
        // Ostrzeżenia.
        List<string> warnings = [];
        // Nie wygasa…
        if (!Time.Decays)
        {
            // …ostrzeżenie.
            warnings.Add("Odpowiedź nie wygasa do zera: układ ma biegun w zerze lub w prawej półpłaszczyźnie, albo wymuszenie jest niezanikające.");
        }

        // Rozwiązanie.
        return new Solution(
            "Odpowiedź układu",
            "Transformata Laplace'a i ułamki proste",
            steps,
            MathNode.EquationOf(MathNode.RowOf(new MathNode.Symbol("y"), new MathNode.Group(new MathNode.Symbol("t"))), Time.ToMathNode()),
            warnings,
            verified ? ["transformata wyniku"] : null);
    }
}
