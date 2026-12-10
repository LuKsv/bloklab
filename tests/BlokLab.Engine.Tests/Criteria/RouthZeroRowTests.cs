using BlokLab.Algebra;
using BlokLab.Engine.Criteria;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Criteria;

public class RouthZeroRowTests
{
    private static RouthTable Table(string polynomial) => RouthTable.Build(CharacteristicPolynomial.Parse(polynomial).Polynomial!, resolveSpecialCases: true);

    private static RationalFunction R(string text) => BlockValues.Parse(text);

    private static void AssertRows(RouthTable table, params string[][] expected)
    {
        Assert.Equal(expected.Length, table.Rows.Length);
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i].Select(R), table.Rows[i].Cells);
        }
    }

    [Fact]
    public void Cubic_HasTheAuxiliaryPolynomialSSquaredPlusOne()
    {
        RouthTable table = Table("s^3 + s^2 + s + 1");

        Assert.True(table.IsComplete);
        AssertRows(table, ["1", "1"], ["1", "1"], ["2", "0"], ["1", "0"]);
        Assert.Equal(RouthRowKind.AuxiliaryDerivative, table.Rows[2].Kind);
        RouthAuxiliary auxiliary = Assert.Single(table.Auxiliaries);
        Assert.Equal(2, auxiliary.Power);
        Assert.Equal(2, auxiliary.RowIndex);
        Assert.Equal(R("s^2 + 1"), auxiliary.ToFunction());
        Assert.Equal(R("2s"), auxiliary.ToDerivative());
    }

    [Fact]
    public void Textbook_s6_2s5_8s4_12s3_20s2_16s_16()
    {
        RouthTable table = Table("s^6 + 2s^5 + 8s^4 + 12s^3 + 20s^2 + 16s + 16");

        Assert.True(table.IsComplete);
        AssertRows(table,
            ["1", "8", "20", "16"],
            ["2", "12", "16", "0"],
            ["2", "12", "16", "0"],
            ["8", "24", "0", "0"],
            ["6", "16", "0", "0"],
            ["8/3", "0", "0", "0"],
            ["16", "0", "0", "0"]);
        RouthAuxiliary auxiliary = Assert.Single(table.Auxiliaries);
        Assert.Equal(R("2s^4 + 12s^2 + 16"), auxiliary.ToFunction());
        Assert.Equal(R("8s^3 + 24s"), auxiliary.ToDerivative());
        Assert.All(table.FirstColumnSigns, sign => Assert.Equal(1, sign));
    }

    [Fact]
    public void AZeroLastRow_ComesFromARootAtZero()
    {
        RouthTable table = Table("s^2 + s");

        Assert.True(table.IsComplete);
        RouthAuxiliary auxiliary = Assert.Single(table.Auxiliaries);
        Assert.Equal(1, auxiliary.Power);
        Assert.Equal(R("s"), auxiliary.ToFunction());
        Assert.Equal(R("1"), auxiliary.ToDerivative());
        Assert.Equal(RouthRowKind.AuxiliaryDerivative, table.Rows[^1].Kind);
    }

    [Fact]
    public void WithoutTheOption_TheTableStopsAtTheZeroRow()
    {
        RouthTable table = RouthTable.Build(CharacteristicPolynomial.Parse("s^3 + s^2 + s + 1").Polynomial!);

        Assert.Equal(RouthProblem.ZeroRow, table.Problem);
        Assert.Empty(table.Auxiliaries);
    }

    [Fact]
    public void TheExplanation_ShowsTheAuxiliaryPolynomialAndItsDerivative()
    {
        Solution solution = RouthExplainer.Explain(Table("s^6 + 2s^5 + 8s^4 + 12s^3 + 20s^2 + 16s + 16"));

        Assert.Empty(solution.Warnings);
        SolutionStep step = Assert.Single(solution.Steps, s => s.Title == "Wiersz s^3");
        string text = string.Concat(step.Body.Segments.OfType<RichText.TextSegment>().Select(t => t.Text));
        Assert.Contains("wielomian pomocniczy", text);
        Assert.Contains("symetrycznie", text);
        Assert.True(step.Formulas.Length >= 3);
    }
}
