using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Criteria;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Criteria;

/// <summary>
/// Ten stability tasks with results worked out independently (by hand from the roots or the residues), including the special cases:
/// a zero in the first column (ε), a zero row (auxiliary polynomial), roots at zero and on the axis, and a parameter.
/// Each numeric one is also checked by the Hurwitz criterion and by the numerical roots.
/// </summary>
public class StabilityMasterTests
{
    private static CharacteristicPolynomial P(string text) => CharacteristicPolynomial.Parse(text).Polynomial!;

    // polynomial, stability, roots with Re > 0, roots on the axis; the roots are known from the factorisation in the comment.
    public static TheoryData<string, RouthStability, int, int> NumericTasks() => new()
    {
        // (s+1)(s+2)(s+3)
        { "s^3 + 6s^2 + 11s + 6", RouthStability.AsymptoticallyStable, 0, 0 },
        // (s−1)(s+2)(s+3)
        { "s^3 + 4s^2 + s - 6", RouthStability.Unstable, 1, 0 },
        // s(s+1)(s+2): a simple root at zero
        { "s^3 + 3s^2 + 2s", RouthStability.Marginal, 0, 1 },
        // zero in the first column (ε): the classic example with two roots in the right half-plane
        { "s^5 + 2s^4 + 2s^3 + 4s^2 + 11s + 10", RouthStability.Unstable, 2, 0 },
        // zero in the first column: the roots of (s^5 − 1)/(s − 1), two of them with a positive real part
        { "s^4 + s^3 + s^2 + s + 1", RouthStability.Unstable, 2, 0 },
        // zero row: (s + 1)(s^2 + 1)
        { "s^3 + s^2 + s + 1", RouthStability.Marginal, 0, 2 },
        // zero row with the auxiliary polynomial 2(s^2 + 2)(s^2 + 4): four simple roots on the axis
        { "s^6 + 2s^5 + 8s^4 + 12s^3 + 20s^2 + 16s + 16", RouthStability.Marginal, 0, 4 },
        // double roots on the axis: (s^2 + 1)^2
        { "s^4 + 2s^2 + 1", RouthStability.Unstable, 0, 4 },
        // (s − 1)(s^2 + 1)(s + 3): a root on the axis and one on the right
        { "s^4 + 2s^3 - 2s^2 + 2s - 3", RouthStability.Unstable, 1, 2 },
    };

    [Theory]
    [MemberData(nameof(NumericTasks))]
    public void NumericTask_HasTheKnownVerdict_ByRouth_Hurwitz_AndTheRoots(string text, RouthStability stability, int right, int axis)
    {
        CharacteristicPolynomial polynomial = P(text);

        RouthVerdict verdict = RouthCriterion.Judge(polynomial)!;
        Assert.Equal((stability, right, axis), (verdict.Stability, verdict.RightHalfPlaneRoots, verdict.ImaginaryAxisRoots));
        Assert.Equal(stability == RouthStability.AsymptoticallyStable, HurwitzCriterion.IsStable(polynomial));

        var roots = RootFinder.Roots(UnivariatePolynomial.FromPolynomial(polynomial.Polynomial, Symbol.S));
        Assert.Equal(right, roots.Where(root => root.Value.Real > 1e-6).Sum(root => root.Multiplicity));
        Assert.Equal(axis, roots.Where(root => Math.Abs(root.Value.Real) <= 1e-6).Sum(root => root.Multiplicity));
    }

    [Fact]
    public void ParameterTask_Cubic_GivesZeroToSix()
    {
        // s^3 + 3s^2 + 2s + K: the first column 1, 3, (6 − K)/3, K.
        Assert.Equal("0 < K < 6", RouthConditions.Solve(P("s^3 + 3s^2 + 2s + K"))!.Text());
        Assert.Equal("0 < K < 6", HurwitzCriterion.Conditions(P("s^3 + 3s^2 + 2s + K"))!.Text());
    }

    [Fact]
    public void EveryTask_HasAnExplanation_WithoutNullsOrExceptionsInTheText()
    {
        string[] polynomials = ["s^3 + 6s^2 + 11s + 6", "s^5 + 2s^4 + 2s^3 + 4s^2 + 11s + 10", "s^4 + s^3 + s^2 + s + 1", "s^3 + s^2 + s + 1", "s^4 + 2s^2 + 1"];
        foreach (string text in polynomials)
        {
            Solution routh = RouthExplainer.Explain(RouthTable.Build(P(text), resolveSpecialCases: true));
            Solution hurwitz = HurwitzCriterion.Explain(P(text));

            Assert.NotEmpty(routh.Steps);
            Assert.NotEmpty(hurwitz.Steps);
            Assert.Empty(routh.Warnings);
        }
    }
}
