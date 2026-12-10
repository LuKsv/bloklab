using BlokLab.Engine.Criteria;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Criteria;

public class RouthEpsilonTests
{
    private static RouthTable Table(string polynomial) => RouthTable.Build(CharacteristicPolynomial.Parse(polynomial).Polynomial!, resolveSpecialCases: true);

    private static int Changes(RouthTable table)
    {
        int[] signs = [.. table.FirstColumnSigns.Select(sign => sign!.Value)];
        return signs.Zip(signs.Skip(1)).Count(pair => pair.First * pair.Second < 0);
    }

    [Fact]
    public void WithoutTheOption_TheTableStillStopsAtTheZero()
    {
        RouthTable table = RouthTable.Build(CharacteristicPolynomial.Parse("s^5 + 2s^4 + 2s^3 + 4s^2 + 11s + 10").Polynomial!);

        Assert.Equal(RouthProblem.ZeroInFirstColumn, table.Problem);
    }

    [Fact]
    public void Textbook_s5_2s4_2s3_4s2_11s_10_HasTwoSignChanges()
    {
        RouthTable table = Table("s^5 + 2s^4 + 2s^3 + 4s^2 + 11s + 10");

        Assert.True(table.IsComplete);
        Assert.Equal(6, table.Rows.Length);
        Assert.Equal(RouthRowKind.EpsilonReplaced, table.Rows[2].Kind);
        Assert.Equal([1, 1, 1, -1, 1, 1], table.FirstColumnSigns.Select(sign => sign!.Value));
        Assert.Equal(2, Changes(table));
    }

    [Fact]
    public void FifthRootsOfUnity_s4_s3_s2_s_1_HasTwoRightHalfPlaneRoots()
    {
        // (s^5 − 1)/(s − 1): the roots e^(±2πj/5) have a positive real part, e^(±4πj/5) a negative one.
        RouthTable table = Table("s^4 + s^3 + s^2 + s + 1");

        Assert.True(table.IsComplete);
        Assert.Equal([1, 1, 1, -1, 1], table.FirstColumnSigns.Select(sign => sign!.Value));
        Assert.Equal(2, Changes(table));
    }

    [Fact]
    public void AParameterisedPolynomial_StopsInsteadOfGuessing()
    {
        RouthTable table = RouthTable.Build(CharacteristicPolynomial.Parse("s^4 + s^3 + s^2 + s + K").Polynomial!, resolveSpecialCases: true);

        // A symbolic polynomial is not guessed: the table stops at the zero.
        Assert.Equal(RouthProblem.ZeroInFirstColumn, table.Problem);
        Assert.False(table.IsComplete);
    }

    [Fact]
    public void TheExplanation_SaysThatZeroWasReplacedByEpsilon()
    {
        Solution solution = RouthExplainer.Explain(Table("s^5 + 2s^4 + 2s^3 + 4s^2 + 11s + 10"));

        Assert.Empty(solution.Warnings);
        SolutionStep step = Assert.Single(solution.Steps, s => s.Title == "Wiersz s^3");
        Assert.Contains(step.Body.Segments.OfType<RichText.TextSegment>(), t => t.Text.Contains("ε", StringComparison.Ordinal));
    }
}
