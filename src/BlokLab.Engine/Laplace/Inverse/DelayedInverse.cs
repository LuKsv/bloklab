using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Laplace.Inverse;

/// <summary>
/// The inverse transform of F(s) = F₁(s) + F₂(s)e^(−τ₂s) + … (W3, LTR-017): every part is inverted on its own by residues, the
/// original of a delayed part is shifted t → t − τ and multiplied by 1(t − τ); the result is also given by intervals for the plot.
/// </summary>
public static class DelayedInverse
{
    /// <summary>The original of the sum of delayed parts (parts with the same τ are added first); false with a Polish message.</summary>
    public static bool TrySolve(IReadOnlyList<DelayedImage> parts, [NotNullWhen(true)] out TimeExpr? original, [NotNullWhen(false)] out string? message)
    {
        ArgumentNullException.ThrowIfNull(parts);
        original = null;
        message = null;
        TimeExpr sum = TimeExpr.Zero;
        foreach (DelayedImage part in Grouped(parts))
        {
            if (!ResidueInverse.TrySolve(part.Function, out _, out _, out TimeExpr? piece, out message))
            {
                return false;
            }

            sum += Shift(piece, part.Delay);
        }

        original = sum;
        return true;
    }

    /// <summary>f(t − τ)·1(t − τ): every term gets the delay τ more.</summary>
    public static TimeExpr Shift(TimeExpr function, BigRational delay)
    {
        ArgumentNullException.ThrowIfNull(function);
        ArgumentOutOfRangeException.ThrowIfNegative(delay.Sign);
        return delay.IsZero ? function : TimeExpr.Of(function.Terms.Select(term => term switch
        {
            TimeWave wave => (TimeExprTerm)new TimeWave(wave.Coefficient, wave.Power, wave.Rate, wave.Shape, wave.Frequency, wave.Delay + delay),
            TimeImpulse impulse => new TimeImpulse(impulse.Coefficient, impulse.Order, impulse.Delay + delay),
            _ => throw new InvalidOperationException("Unknown term."),
        }));
    }

    /// <summary>The intervals between consecutive delays with the terms that act on each.</summary>
    public static ImmutableArray<TimePiece> Pieces(TimeExpr function)
    {
        ArgumentNullException.ThrowIfNull(function);
        BigRational[] starts = [.. function.Terms.Select(term => term.Delay).Append(BigRational.Zero).Distinct().Order()];
        return [.. starts.Select((start, i) => new TimePiece(start, i + 1 < starts.Length ? starts[i + 1] : null,
            TimeExpr.Of(function.Terms.Where(term => term.Delay <= start && term is TimeWave))))];
    }

    /// <summary>The solution: the parts, each inverted (with W3 for the delayed ones), the sum, the intervals and the check by the transform.</summary>
    public static bool TryExplain(IReadOnlyList<DelayedImage> parts, [NotNullWhen(true)] out Solution? solution, [NotNullWhen(false)] out string? message)
    {
        ArgumentNullException.ThrowIfNull(parts);
        solution = null;
        ImmutableArray<DelayedImage> groups = Grouped(parts);
        MathNode t = new MathNode.Symbol("t");
        var steps = new List<SolutionStep>
        {
            SolutionBlocks.Data(1, "Szukamy oryginału: f(t) = ?", MathNode.EquationOf(Name("F", new MathNode.Symbol("s")), Image(groups))),
            Step(2, "Podział na części", "laplace.delay.split",
                "Czynnik e^(−τs) nie jest funkcją wymierną, więc dzielimy F(s) na części z tym samym opóźnieniem i każdą odwracamy osobno; z twierdzenia o przesunięciu w czasie (W3) ℒ⁻¹[F(s)e^(−τs)] = f(t − τ)·1(t − τ).",
                [.. groups.Select((g, i) => MathNode.EquationOf(Name($"F{Sub(i + 1)}", new MathNode.Symbol("s")), DisplayBuilder.FromRational(g.Function)))]),
        };
        TimeExpr sum = TimeExpr.Zero;
        for (int i = 0; i < groups.Length; i++)
        {
            DelayedImage group = groups[i];
            if (!ResidueInverse.TrySolve(group.Function, out _, out _, out TimeExpr? piece, out message))
            {
                return false;
            }

            TimeExpr shifted = Shift(piece, group.Delay);
            sum += shifted;
            string name = $"f{Sub(i + 1)}";
            MathNode inverse = MathNode.EquationOf(Name(name, t), piece.ToMathNode());
            steps.Add(group.Delay.IsZero
                ? Step(steps.Count + 1, $"Część {i + 1}: bez opóźnienia", "laplace.delay.part", "Oryginał tej części liczymy metodą residuów.", inverse)
                : Step(steps.Count + 1, $"Część {i + 1}: opóźnienie τ = {Show(group.Delay)} (W3)", "laplace.delay.shift",
                    $"Odwracamy F{Sub(i + 1)}(s) metodą residuów, potem zamieniamy t na t − {Show(group.Delay)} i mnożymy przez 1(t − {Show(group.Delay)}).",
                    inverse, MathNode.EquationOf(new MathNode.Text($"ℒ⁻¹[F{Sub(i + 1)}(s)e^(−{Show(group.Delay)}s)]"), shifted.ToMathNode())));
        }

        MathNode name0 = Name("f", t);
        steps.Add(Step(steps.Count + 1, "Suma części", "laplace.delay.sum", "Dodajemy oryginały wszystkich części.", MathNode.EquationOf(name0, sum.ToMathNode())));
        ImmutableArray<TimePiece> pieces = Pieces(sum);
        steps.Add(Step(steps.Count + 1, "Wynik przedziałami", "laplace.delay.pieces",
            "W każdym przedziale między kolejnymi opóźnieniami działają tylko składniki, których skok już nastąpił (tam 1(t − τ) = 1); to postać do wykresu.",
            [.. pieces.Select(Piece)]));
        steps.Add(SolutionBlocks.Result(steps.Count + 1, MathNode.EquationOf(name0, sum.ToMathNode())));
        bool agrees = groups.All(group =>
        {
            TimeExpr terms = TimeExpr.Of(sum.Terms.Where(term => term.Delay == group.Delay));
            return PropertyTransform.TryTransform(terms, out DelayedImage? image) && Surds.Reduce(image.Function - group.Function).IsZero
                && (image.Delay == group.Delay || terms.IsZero);
        });
        steps.Add(SolutionBlocks.Check(steps.Count + 1, "transformata wyniku", SolutionBlocks.Transform, agrees,
            "Składniki z tym samym opóźnieniem przekształcamy z tablicy (W3) i porównujemy z odpowiednią częścią F(s)."));
        if (!agrees)
        {
            message = "Sprawdzenie wyniku nie przeszło: to błąd programu, wynik nie jest pokazywany.";
            return false;
        }

        message = null;
        solution = new Solution("Transformata odwrotna z opóźnieniem", "podział na części, metoda residuów i W3", steps, MathNode.EquationOf(name0, sum.ToMathNode()),
            verifiedBy: ["transformata wyniku"]);
        return true;
    }

    private static ImmutableArray<DelayedImage> Grouped(IReadOnlyList<DelayedImage> parts) =>
        [.. parts.GroupBy(part => part.Delay).OrderBy(group => group.Key)
            .Select(group => new DelayedImage(group.Aggregate(RationalFunction.Zero, (acc, part) => acc + part.Function), group.Key))
            .Where(part => !part.Function.IsZero)];

    private static MathNode Image(ImmutableArray<DelayedImage> groups) =>
        groups.Length == 1 && groups[0].Delay.IsZero ? DisplayBuilder.FromRational(groups[0].Function)
            : MathNode.SumOf([.. groups.Select(group => MathNode.Plus(ForwardTransform.Image(group)))]);

    private static MathNode Piece(TimePiece piece)
    {
        string range = piece.End is { } end ? $"{Show(piece.Start)} ≤ t < {Show(end)}" : $"t ≥ {Show(piece.Start)}";
        return MathNode.RowOf(MathNode.EquationOf(Name("f", new MathNode.Symbol("t")), piece.Function.ToMathNode()), new MathNode.Text($"  dla {range}"));
    }

    private static MathNode Name(string name, MathNode argument) => MathNode.RowOf(new MathNode.Symbol(name), new MathNode.Group(argument));

    private static string Show(BigRational value) => UnicodeFormatter.Format(MathNode.FromNumber(value));

    private static string Sub(int n) => string.Concat(n.ToString(System.Globalization.CultureInfo.InvariantCulture).Select(c => (char)('₀' + (c - '0'))));

    private static SolutionStep Step(int number, string title, string rule, string text, params MathNode[] formulas) =>
        new(number, title, rule, new RichTextBuilder().AddText(text).Build(), formulas);
}
