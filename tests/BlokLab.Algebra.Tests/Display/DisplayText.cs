using BlokLab.Algebra.Display;

namespace BlokLab.Algebra.Tests.Display;

/// <summary>
/// Test-only rendering of a <see cref="MathNode"/> as compact text (<c>s^3 + 3s^2 + 2s + 5</c>, <c>(T1 + T2)s + 1</c>,
/// fractions as <c>a/b</c> with parentheses around sums), so that expectations in tests are readable.
/// The real formatters come with ALG-024.
/// </summary>
internal static class DisplayText
{
    public static string Render(MathNode node) => node switch
    {
        MathNode.Number n => n.Value.ToString(),
        MathNode.Symbol s => s.Subscript is null ? s.Letter : s.Subscript.All(char.IsAsciiDigit) ? s.Letter + s.Subscript : $"{s.Letter}_{s.Subscript}",
        MathNode.Sum sum => string.Concat(sum.Terms.Select((t, i) => (i, t.Negative) switch
        {
            (0, false) => Render(t.Node),
            (0, true) => "−" + Render(t.Node),
            (_, false) => " + " + Render(t.Node),
            (_, true) => " − " + Render(t.Node),
        })),
        MathNode.Product p => string.Concat(p.Factors.Select((f, i) =>
            (i > 0 && f is MathNode.Number ? "·" : "") + Render(f))),
        MathNode.Power p => $"{Render(p.Base)}^{Render(p.Exponent)}",
        MathNode.Group g => $"({Render(g.Inner)})",
        MathNode.Fraction f => $"{Wrap(f.Numerator)}/{Wrap(f.Denominator)}",
        MathNode.Equation e => string.Join(" = ", e.Sides.Select(Render)),
        MathNode.Text t => t.Value,
        MathNode.Row r => string.Join(" ", r.Items.Select(Render)),
        _ => throw new InvalidOperationException(node.GetType().Name),
    };

    private static string Wrap(MathNode node) =>
        node is MathNode.Sum or MathNode.Product or MathNode.Fraction ? $"({Render(node)})" : Render(node);
}
