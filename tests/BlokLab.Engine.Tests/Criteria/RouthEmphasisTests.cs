using BlokLab.Algebra.Display;
using BlokLab.Engine.Criteria;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Criteria;

public class RouthEmphasisTests
{
    private static RouthTable Table(string polynomial) => RouthTable.Build(CharacteristicPolynomial.Parse(polynomial).Polynomial!);

    // s^3 + 2s^2 + 3s + 10: first column 1, 2, (2*3 - 1*10)/2 = -2, 10, so the sign changes at s^1 and at s^0.
    [Fact]
    public void SignChangeRows_ListTheRowsWhereTheSignChanges()
    {
        Assert.Equal([2, 3], Table("s^3 + 2*s^2 + 3*s + 10").SignChangeRows);
    }

    [Fact]
    public void SignChangeRows_AreEmptyForAStableTable() =>
        Assert.Empty(Table("s^3 + 2*s^2 + 3*s + 1").SignChangeRows);

    [Fact]
    public void SignChangeRows_AreEmptyWhenASignDependsOnAParameter() =>
        Assert.Empty(Table("s^3 + 2*s^2 + 3*s + K").SignChangeRows);

    [Fact]
    public void Explanation_EmphasisesTheFirstColumnAndTheChanges()
    {
        Solution solution = RouthExplainer.Explain(Table("s^3 + 2*s^2 + 3*s + 10"));

        var matrix = Assert.IsType<MathNode.Matrix>(solution.Result);
        Assert.Equal(1, matrix.EmphasisColumn);
        Assert.Equal([2, 3], matrix.EmphasisRows);
        string body = solution.Steps.First(step => step.Title == "Tablica Routha").Body.ToPlainText();
        Assert.Contains("zmian znaku: 2", body, StringComparison.Ordinal);
        Assert.Contains("+ + − +", body, StringComparison.Ordinal);
    }

    [Fact]
    public void Explanation_WithAParameter_EmphasisesOnlyTheColumn()
    {
        var matrix = Assert.IsType<MathNode.Matrix>(RouthExplainer.Explain(Table("s^3 + 2*s^2 + 3*s + K")).Result);

        Assert.Equal(1, matrix.EmphasisColumn);
        Assert.Empty(matrix.EmphasisRows);
    }

    [Fact]
    public void Explanation_EarlierRowSteps_HaveNoEmphasis()
    {
        Solution solution = RouthExplainer.Explain(Table("s^3 + 2*s^2 + 3*s + 10"));

        Assert.All(solution.Steps.Take(solution.Steps.Length - 2).SelectMany(step => step.Formulas).OfType<MathNode.Matrix>(), matrix => Assert.Null(matrix.EmphasisColumn));
    }
}
