using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Laplace.Time;

/// <summary>
/// The transform of a term that is not in the table (LTR-007): the properties are tried in a fixed order (W3 for a delay,
/// then W2 for e^(at), then W7 for a power of t) until the table is reached, e.g. t²e^(−t)·sin t → W2 → t²·sin t → W7 → t·sin t (T13).
/// </summary>
public static class PropertyTransform
{
    /// <summary>All properties used as rules, in the order of their numbers.</summary>
    public static ImmutableArray<ILaplaceRule> Rules { get; } = [new ShiftInSRule(), new TimeShiftRule(), new ScaleRule(), new IntegralRule(), new MultiplyByTRule()];

    // The order of the program's own choice.
    private static readonly ImmutableArray<ILaplaceRule> Automatic = [.. new[] { "W3", "W2", "W7" }.Select(label => Rules.Single(rule => rule.Label == label))];

    /// <summary>The transform of a term from the table, with properties when needed; false when no rule leads to the table (e.g. δ′).</summary>
    public static bool TryTransform(TimeExprTerm term, [NotNullWhen(true)] out TermTransform? result)
    {
        ArgumentNullException.ThrowIfNull(term);
        result = null;
        if (LaplaceTable.Match(term) is { } match)
        {
            result = new TermTransform(term, match, [], match.Image);
            return true;
        }

        TimeExpr function = TimeExpr.Of(term);
        foreach (ILaplaceRule rule in Automatic)
        {
            if (rule.TryDecompose(function, out TimeExpr? inner, out ImmutableArray<TableParameter> parameters)
                && inner.Terms is [TimeExprTerm simpler] && TryTransform(simpler, out TermTransform? below))
            {
                DelayedImage image = rule.Apply(below.Image, parameters);
                result = below with { Term = term, Rules = below.Rules.Add(new RuleApplication(rule, function, inner, parameters, below.Image, image)), Image = image };
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The given property used on the function on request (also W4 and W6): the simpler function is transformed term by term,
    /// then the property is applied. Null when the property does not fit or the simpler function is not transformed.
    /// </summary>
    public static RuleApplication? Apply(ILaplaceRule rule, TimeExpr function)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(function);
        if (!rule.TryDecompose(function, out TimeExpr? inner, out ImmutableArray<TableParameter> parameters) || !TryTransform(inner, out DelayedImage? innerImage))
        {
            return null;
        }

        return new RuleApplication(rule, function, inner, parameters, innerImage, rule.Apply(innerImage, parameters));
    }

    /// <summary>The transform of a whole function whose terms all have the same delay (one e^(−τs)), term by term (W1).</summary>
    public static bool TryTransform(TimeExpr function, [NotNullWhen(true)] out DelayedImage? image)
    {
        ArgumentNullException.ThrowIfNull(function);
        image = null;
        var parts = new List<DelayedImage>();
        foreach (TimeExprTerm term in function.Terms)
        {
            if (!TryTransform(term, out TermTransform? transform))
            {
                return false;
            }

            parts.Add(transform.Image);
        }

        if (parts.Select(p => p.Delay).Distinct().Count() > 1)
        {
            return false;
        }

        image = new DelayedImage(Surds.Reduce(parts.Aggregate(RationalFunction.Zero, (sum, p) => sum + p.Function)), parts.Count == 0 ? BigRational.Zero : parts[0].Delay);
        return true;
    }

    /// <summary>
    /// The step of one property: its general formula, the values of its parameters, the transform of the simpler function and
    /// the transform of the function.
    /// </summary>
    public static SolutionStep Step(int number, RuleApplication application)
    {
        ArgumentNullException.ThrowIfNull(application);
        var formulas = new List<MathNode> { new MathNode.Text($"{application.Rule.Label}: {application.Rule.Formula}") };
        if (!application.Parameters.IsEmpty)
        {
            formulas.Add(MathNode.RowOf([.. application.Parameters.SelectMany((p, i) => Parameter(p, i))]));
        }

        formulas.Add(MathNode.EquationOf(Transform(application.Inner), ForwardTransform.Image(application.InnerImage)));
        formulas.Add(MathNode.EquationOf(Transform(application.Function), ForwardTransform.Image(application.Image)));
        RichText body = new RichTextBuilder()
            .AddText($"Składnika nie ma wprost w tablicy, więc korzystamy z własności {application.Rule.Label} ({application.Rule.Name}): sprowadzamy go do prostszej funkcji, której transformatę już znamy.")
            .Build();
        return new SolutionStep(number, $"{application.Rule.Label}: {application.Rule.Name}", $"laplace.rule.{application.Rule.Label.ToLowerInvariant()}", body, formulas);
    }

    private static MathNode Transform(TimeExpr function) => new MathNode.Function("ℒ", function.ToMathNode(), FunctionBrackets.Curly);

    private static IEnumerable<MathNode> Parameter(TableParameter parameter, int index)
    {
        if (index > 0)
        {
            yield return new MathNode.Text(", ");
        }

        yield return MathNode.EquationOf(new MathNode.Symbol(parameter.Name), Surds.Rewrite(ParamValue.Signed(parameter.Value)));
    }
}
