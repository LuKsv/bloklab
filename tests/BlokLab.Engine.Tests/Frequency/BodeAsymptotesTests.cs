using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Frequency;
using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Tests.Frequency;

public class BodeAsymptotesTests
{
    private static RationalFunction G(string text) => BlockValues.Parse(text);

    // Six worked tasks. For each: K of the Bode form, the power m of s, and the corners as
    // (frequency, slope before, slope after, asymptote at the corner in dB), all by hand (slopes in units of 20 dB/dec).
    public static TheoryData<string, string, int, double[][]> Worked => new()
    {
        // 100/(s+10) = 10/(1 + s/10): flat at 20 dB, one lag at 10.
        { "100/(s+10)", "10", 0, [[10, 0, -1, 20]] },
        // 1/(s(s+1)): -20 dB/dec through 0 dB at ω = 1, then -40.
        { "1/(s*(s+1))", "1", -1, [[1, -1, -2, 0]] },
        // 10(s+1)/(s(s+10)) = 1·(1 + s)/(s(1 + s/10)): the zero at 1 flattens it, the pole at 10 bends it down again.
        { "10*(s+1)/(s*(s+10))", "1", -1, [[1, -1, 0, 0], [10, 0, -1, 0]] },
        // 1000/((s+1)(s+10)(s+100)): K = 1; corners 1, 10, 100 with L = 0, -20, -60.
        { "1000/((s+1)*(s+10)*(s+100))", "1", 0, [[1, 0, -1, 0], [10, -1, -2, -20], [100, -2, -3, -60]] },
        // 20s/((s+2)(s+20)) = (1/2)s/((1 + s/2)(1 + s/20)): +20 dB/dec, flat after 2, down after 20; L = 0 at both corners.
        { "20*s/((s+2)*(s+20))", "1/2", 1, [[2, 1, 0, 0], [20, 0, -1, 0]] },
        // 25/(s^2 + 2s + 25): ωn = 5, ζ = 0,2, K = 1: flat, then -40 dB/dec from 5, L(5) = 0.
        { "25/(s^2+2*s+25)", "1", 0, [[5, 0, -2, 0]] },
    };

    [Theory]
    [MemberData(nameof(Worked))]
    public void WorkedTask_MatchesTheHandComputedAsymptote(string transfer, string gain, int origin, double[][] corners)
    {
        BodeAsymptotes asymptotes = BodeAsymptotes.Of(G(transfer));

        Assert.Equal(BlockValues.Parse(gain), BlockValues.Parse(asymptotes.Gain.ToString()));
        Assert.Equal(origin, asymptotes.OriginPower);
        Assert.Equal(origin, asymptotes.InitialSlope);
        Assert.Equal(corners.Length, asymptotes.Corners.Length);
        for (int i = 0; i < corners.Length; i++)
        {
            BodeCorner corner = asymptotes.Corners[i];
            Assert.Equal(corners[i][0], corner.Frequency, 6);
            Assert.Equal((int)corners[i][1], corner.SlopeBefore);
            Assert.Equal((int)corners[i][2], corner.SlopeAfter);
            Assert.Equal(corners[i][3], corner.MagnitudeDb, 6);
            Assert.Equal(corner.MagnitudeDb, asymptotes.MagnitudeDbAt(corner.Frequency), 6);
        }
    }

    // Away from every corner (a decade or more) the exact magnitude is close to the asymptote.
    [Theory]
    [MemberData(nameof(Worked))]
    public void WorkedTask_AgreesWithTheExactMagnitudeAwayFromTheCorners(string transfer, string gain, int origin, double[][] corners)
    {
        Assert.NotNull(gain);
        Assert.InRange(origin, -3, 3);
        BodeAsymptotes asymptotes = BodeAsymptotes.Of(G(transfer));
        int compared = 0;
        for (double exponent = -3; exponent <= 4; exponent += 0.25)
        {
            double omega = Math.Pow(10, exponent);
            if (corners.Any(corner => Math.Abs(Math.Log10(omega / corner[0])) < 1))
            {
                continue;
            }

            compared++;
            Assert.Equal(FrequencyResponse.MagnitudeDbAt(G(transfer), omega), asymptotes.MagnitudeDbAt(omega), 0.3);
        }

        Assert.True(compared > 4);
    }

    [Fact]
    public void RepeatedRoots_AreOneCornerWithAStrongerBend()
    {
        BodeAsymptotes asymptotes = BodeAsymptotes.Of(G("1/(s+1)^3"));

        BodeCorner corner = Assert.Single(asymptotes.Corners);
        Assert.Equal(1, corner.Frequency, 6);
        Assert.Equal(-3, corner.SlopeAfter);
        Assert.Equal(3, Assert.Single(corner.Terms).Multiplicity);
    }

    [Fact]
    public void ZerosAndPolesAtTheSameFrequency_CancelTheBend()
    {
        // Equal factors are cancelled by the rational function itself; different ones at one frequency add up.
        BodeAsymptotes asymptotes = BodeAsymptotes.Of(G("(s+2)*(s+5)/((s+2)*(s+5)*(s+3))"));

        Assert.Equal(3, Assert.Single(asymptotes.Corners).Frequency, 6);
    }

    [Fact]
    public void FinalSlope_IsTheDifferenceOfTheDegrees()
    {
        Assert.Equal(-2, BodeAsymptotes.Of(G("(s+1)/(s*(s+4)*(s+9))")).FinalSlope);
        Assert.Equal(1, BodeAsymptotes.Of(G("(s+1)*(s+2)/(s+4)")).FinalSlope);
        Assert.Equal(0, BodeAsymptotes.Of(G("7")).FinalSlope);
    }

    [Fact]
    public void ARootInTheRightHalfPlane_HasTheSameCornerAndIsMarked()
    {
        BodeAsymptotes asymptotes = BodeAsymptotes.Of(G("1/(s-2)"));

        BodeTerm term = Assert.Single(asymptotes.Terms);
        Assert.True(term.RightHalfPlane);
        Assert.Equal(2, term.Frequency, 6);
        Assert.Equal(-1, term.SlopeChange);
        Assert.Equal(-6.0206, asymptotes.GainDb, 3);
    }

    [Fact]
    public void ADampedPair_GivesTheNaturalFrequencyAndTheDamping()
    {
        BodeTerm term = Assert.Single(BodeAsymptotes.Of(G("25/(s^2+2*s+25)")).Terms);

        Assert.Equal(BodeTermKind.SecondOrder, term.Kind);
        Assert.Equal(5, term.Frequency, 6);
        Assert.Equal(0.2, term.Damping!.Value, 6);
        Assert.False(term.InNumerator);
    }

    [Fact]
    public void AConstant_HasNoCorners_AndTheLineIsFlat()
    {
        BodeAsymptotes asymptotes = BodeAsymptotes.Of(G("-4"));

        Assert.Empty(asymptotes.Corners);
        Assert.Equal(12.0412, asymptotes.MagnitudeDbAt(37), 3);
    }

    [Fact]
    public void AParameter_AndZero_AreRejected()
    {
        Assert.Throws<ArgumentException>(() => BodeAsymptotes.Of(G("K/(s+1)")));
        Assert.Throws<ArgumentException>(() => BodeAsymptotes.Of(RationalFunction.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => BodeAsymptotes.Of(G("1/(s+1)")).MagnitudeDbAt(0));
    }

    [Fact]
    public void Explanation_HasTheFourStepsAndTheCornerTable()
    {
        var solution = BodeAsymptotesExplainer.Explain(G("10*(s+1)/(s*(s+10))"));

        Assert.Equal(["Postać Bodego", "Człony elementarne", "Częstotliwości załamania i nachylenia", "Suma asymptot"], solution.Steps.Select(step => step.Title));
        Assert.Contains("porównanie z dokładnym modułem |G(jω)|", solution.VerifiedBy);
        var table = Assert.IsType<MathNode.Matrix>(solution.Result);
        Assert.Equal(3, table.Rows.Count);
        string text = TextFormatter.Format(solution.Steps[2].Formulas[0]);
        Assert.Contains("ω = 1 rad/s", text, StringComparison.Ordinal);
        Assert.Contains("−20 → 0", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Explanation_WarnsAboutResonanceAndAboutRootsInTheRightHalfPlane()
    {
        Assert.Contains(BodeAsymptotesExplainer.Explain(G("25/(s^2+2*s+25)")).Warnings, warning => warning.Contains("rezonans", StringComparison.Ordinal));
        Assert.Contains(BodeAsymptotesExplainer.Explain(G("1/(s-2)")).Warnings, warning => warning.Contains("prawej półpłaszczyźnie", StringComparison.Ordinal));
        Assert.Empty(BodeAsymptotesExplainer.Explain(G("1/(s*(s+1))")).Warnings);
    }

    [Fact]
    public void Explanation_ForAConstant_SaysThereAreNoCorners()
    {
        var solution = BodeAsymptotesExplainer.Explain(G("5"));

        Assert.Contains("brak załamań", TextFormatter.Format(solution.Steps[2].Formulas[0]), StringComparison.Ordinal);
        Assert.Equal(2, Assert.IsType<MathNode.Matrix>(solution.Result).Rows.Count);
    }
}
