using BlokLab.Algebra.Display;
using BlokLab.Engine.Criteria;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tasks;

/// <summary>Stability of a characteristic polynomial (or of the denominator of a transfer function) by the Routh and Hurwitz criteria, with conditions on one parameter.</summary>
public sealed class StabilityTaskType : ITaskType
{
    /// <inheritdoc/>
    public string Id => "stabilnosc";

    /// <inheritdoc/>
    public string Name => "Stabilność";

    /// <inheritdoc/>
    public string Description => "Kryterium Routha i Hurwitza dla wielomianu charakterystycznego, także z parametrem K (warunki na K).";

    /// <inheritdoc/>
    public string IconName => "stability";

    /// <inheritdoc/>
    public string Route => "/stabilnosc";

    /// <summary>An example input.</summary>
    public static string Example => "s^3 + 3*s^2 + 2*s + K";

    /// <inheritdoc/>
    public TaskResult Solve(string input)
    {
        ArgumentNullException.ThrowIfNull(input);
        CharacteristicInput parsed = CharacteristicPolynomial.Parse(input);
        if (parsed.Polynomial is not CharacteristicPolynomial polynomial)
        {
            return TaskResult.Failure([parsed.Error ?? "Nie udało się odczytać wielomianu."]);
        }

        List<Solution> solutions = [RouthExplainer.Explain(RouthTable.Build(polynomial, resolveSpecialCases: true)), HurwitzCriterion.Explain(polynomial), Conclusion(polynomial)];
        return new TaskResult(solutions);
    }

    private static Solution Conclusion(CharacteristicPolynomial polynomial)
    {
        string text;
        List<string> verified = [];
        if (polynomial.IsNumeric)
        {
            RouthVerdict? verdict = RouthCriterion.Judge(polynomial);
            text = verdict is null ? "Nie udało się rozstrzygnąć stabilności." : verdict.Justification;
            if (verdict is not null && HurwitzCriterion.IsStable(polynomial) is { } hurwitz && hurwitz == (verdict.Stability == RouthStability.AsymptoticallyStable))
            {
                verified.AddRange(["kryterium Routha", "kryterium Hurwitza"]);
            }
        }
        else
        {
            ParameterConditions? conditions = RouthConditions.Solve(polynomial);
            text = conditions is null
                ? "Warunki na parametr da się wyznaczyć tylko dla jednego parametru."
                : $"Układ jest stabilny asymptotycznie dla: {conditions.Text()}.";
        }

        MathNode result = new MathNode.Text(text);
        return new Solution("Wniosek o stabilności", "Kryteria algebraiczne", [], result, verifiedBy: verified.Count > 0 ? verified : null);
    }
}
