using BlokLab.Algebra;
using BlokLab.Algebra.Numeric;
using BlokLab.Engine.Criteria;

namespace BlokLab.Engine.Tests.Criteria;

public class RouthCriterionTests
{
    private static RouthVerdict Judge(string polynomial) => RouthCriterion.Judge(CharacteristicPolynomial.Parse(polynomial).Polynomial!)!;

    [Theory]
    [InlineData("s^2 + 3s + 2", RouthStability.AsymptoticallyStable, 0, 0, 2)]
    [InlineData("s^3 + 2s^2 + 3s + 4", RouthStability.AsymptoticallyStable, 0, 0, 3)]
    [InlineData("s^3 + s^2 + 2s + 8", RouthStability.Unstable, 2, 0, 1)]
    [InlineData("s^5 + 2s^4 + 2s^3 + 4s^2 + 11s + 10", RouthStability.Unstable, 2, 0, 3)]
    [InlineData("s^4 + s^3 + s^2 + s + 1", RouthStability.Unstable, 2, 0, 2)]
    [InlineData("s^3 + s^2 + s + 1", RouthStability.Marginal, 0, 2, 1)]
    [InlineData("s^6 + 2s^5 + 8s^4 + 12s^3 + 20s^2 + 16s + 16", RouthStability.Marginal, 0, 4, 2)]
    [InlineData("s^2 + s", RouthStability.Marginal, 0, 1, 1)]
    [InlineData("s^2 + 1", RouthStability.Marginal, 0, 2, 0)]
    [InlineData("s^2", RouthStability.Unstable, 0, 2, 0)]
    [InlineData("s^4 + 2s^2 + 1", RouthStability.Unstable, 0, 4, 0)]
    public void Textbook_Cases(string polynomial, RouthStability stability, int right, int axis, int left)
    {
        RouthVerdict verdict = Judge(polynomial);

        Assert.Equal(stability, verdict.Stability);
        Assert.Equal((right, axis, left), (verdict.RightHalfPlaneRoots, verdict.ImaginaryAxisRoots, verdict.LeftHalfPlaneRoots));
        Assert.False(string.IsNullOrWhiteSpace(verdict.Justification));
    }

    [Fact]
    public void AParameterisedPolynomial_HasNoVerdictYet() =>
        Assert.Null(RouthCriterion.Judge(CharacteristicPolynomial.Parse("s^3 + 3s^2 + 2s + K").Polynomial!));

    // Polynomials built from chosen roots, so the expected counts do not depend on any root finder.
    [Fact]
    public void FiftyPolynomialsWithKnownRoots_GiveTheKnownCounts()
    {
        var random = new Random(20261210);
        for (int run = 0; run < 50; run++)
        {
            UnivariatePolynomial polynomial = UnivariatePolynomial.FromCoefficients([BigRational.One]);
            int right = 0, axis = 0, left = 0;
            Dictionary<string, int> axisRoots = [];
            int parts = random.Next(1, 5);
            for (int i = 0; i < parts && polynomial.Degree <= 6; i++)
            {
                if (random.Next(2) == 0)
                {
                    int root = random.Next(-4, 4);
                    polynomial *= UnivariatePolynomial.FromCoefficients([BigRational.One, new BigRational(-root)]);
                    (right, axis, left) = root > 0 ? (right + 1, axis, left) : root == 0 ? (right, axis + 1, left) : (right, axis, left + 1);
                    if (root == 0)
                    {
                        axisRoots["0"] = axisRoots.GetValueOrDefault("0") + 1;
                    }
                }
                else
                {
                    int a = random.Next(-3, 3);
                    int b = random.Next(1, 4);
                    polynomial *= UnivariatePolynomial.FromCoefficients([BigRational.One, new BigRational(-2 * a), new BigRational((a * a) + (b * b))]);
                    (right, axis, left) = a > 0 ? (right + 2, axis, left) : a == 0 ? (right, axis + 2, left) : (right, axis, left + 2);
                    if (a == 0)
                    {
                        axisRoots[b.ToString()] = axisRoots.GetValueOrDefault(b.ToString()) + 1;
                    }
                }
            }

            RouthStability expected = right > 0 || axisRoots.Values.Any(count => count > 1)
                ? RouthStability.Unstable
                : axis > 0 ? RouthStability.Marginal : RouthStability.AsymptoticallyStable;
            string text = string.Join(" + ", polynomial.Coefficients.Select((c, i) => $"({c})*s^{polynomial.Degree - i}"));
            RouthVerdict? verdict = RouthCriterion.Judge(CharacteristicPolynomial.Parse(text).Polynomial!);

            Assert.True(verdict is not null, $"run {run}: {text}");
            Assert.True(expected == verdict!.Stability, $"run {run}: {text}: expected {expected}, got {verdict.Stability}");
            if (!axisRoots.Values.Any(count => count > 1))
            {
                Assert.True((right, axis, left) == (verdict.RightHalfPlaneRoots, verdict.ImaginaryAxisRoots, verdict.LeftHalfPlaneRoots), $"run {run}: {text}: expected {(right, axis, left)}, got {(verdict.RightHalfPlaneRoots, verdict.ImaginaryAxisRoots, verdict.LeftHalfPlaneRoots)}");
            }
        }
    }

    // The second, independent method: the numerical roots of ALG-031.
    [Fact]
    public void FiftyRandomPolynomials_AgreeWithTheNumericalRoots()
    {
        var random = new Random(31415);
        int compared = 0;
        for (int run = 0; run < 200 && compared < 50; run++)
        {
            int degree = random.Next(2, 8);
            BigRational[] coefficients = [.. Enumerable.Range(0, degree + 1).Select(i => new BigRational(i == 0 ? random.Next(1, 5) : random.Next(-6, 7)))];
            UnivariatePolynomial polynomial = UnivariatePolynomial.FromCoefficients(coefficients);
            if (polynomial.Degree != degree)
            {
                continue;
            }

            var roots = RootFinder.Roots(polynomial);
            if (roots.Any(root => Math.Abs(root.Value.Real) < 1e-6))
            {
                continue;
            }

            string text = string.Join(" + ", coefficients.Select((c, i) => $"({c})*s^{degree - i}"));
            RouthVerdict verdict = RouthCriterion.Judge(CharacteristicPolynomial.Parse(text).Polynomial!)!;

            int expected = roots.Where(root => root.Value.Real > 0).Sum(root => root.Multiplicity);
            Assert.True(expected == verdict.RightHalfPlaneRoots, $"{text}: roots {expected}, Routh {verdict.RightHalfPlaneRoots}");
            compared++;
        }

        Assert.Equal(50, compared);
    }
}
