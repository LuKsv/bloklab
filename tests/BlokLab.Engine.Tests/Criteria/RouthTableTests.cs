using BlokLab.Algebra;
using BlokLab.Engine.Criteria;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Criteria;

public class RouthTableTests
{
    private static RouthTable Table(string polynomial) => RouthTable.Build(CharacteristicPolynomial.Parse(polynomial).Polynomial!);

    private static RationalFunction R(string text) => BlockValues.Parse(text);

    private static void AssertRows(RouthTable table, params string[][] expected)
    {
        Assert.Equal(expected.Length, table.Rows.Length);
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i].Select(R), table.Rows[i].Cells);
            Assert.Equal(table.Polynomial.Degree - i, table.Rows[i].Power);
        }
    }

    // Tables computed by hand: element = (pivot · two-above[j+1] − two-above[0] · above[j+1]) / pivot.

    [Fact]
    public void Cubic_s3_2s2_3s_4() => AssertRows(Table("s^3 + 2s^2 + 3s + 4"), ["1", "3"], ["2", "4"], ["1", "0"], ["4", "0"]);

    [Fact]
    public void Quadratic_s2_3s_2() => AssertRows(Table("s^2 + 3s + 2"), ["1", "2"], ["3", "0"], ["2", "0"]);

    [Fact]
    public void Quartic_s4_2s3_3s2_4s_5() =>
        AssertRows(Table("s^4 + 2s^3 + 3s^2 + 4s + 5"), ["1", "3", "5"], ["2", "4", "0"], ["1", "5", "0"], ["-6", "0", "0"], ["5", "0", "0"]);

    [Fact]
    public void Quintic_s5_s4_2s3_3s2_3s_5() =>
        AssertRows(Table("s^5 + s^4 + 2s^3 + 3s^2 + 3s + 5"), ["1", "2", "3"], ["1", "3", "5"], ["-1", "-2", "0"], ["1", "5", "0"], ["3", "0", "0"], ["5", "0", "0"]);

    [Fact]
    public void AParameter_StaysSymbolic_InTheCubicWithK()
    {
        RouthTable table = Table("s^3 + 3s^2 + 2s + K");

        AssertRows(table, ["1", "2"], ["3", "K"], ["(6 - K)/3", "0"], ["K", "0"]);
        Assert.True(table.IsComplete);
    }

    [Fact]
    public void AZeroRow_StopsTheTable()
    {
        RouthTable table = Table("s^3 + s^2 + s + 1");

        Assert.Equal(RouthProblem.ZeroRow, table.Problem);
        Assert.False(table.IsComplete);
        Assert.Equal(1, table.Rows[^1].Power);
        Assert.True(table.Rows[^1].IsZero);
    }

    [Fact]
    public void AZeroPivot_StopsTheTable()
    {
        RouthTable table = Table("s^4 + s^3 + s^2 + s + 1");

        Assert.Equal(RouthProblem.ZeroInFirstColumn, table.Problem);
        Assert.Equal(2, table.Rows[^1].Power);
        Assert.True(table.Rows[^1].First.IsZero);
        Assert.False(table.Rows[^1].IsZero);
    }

    [Fact]
    public void FirstColumn_ListsTheFirstElements() =>
        Assert.Equal(new[] { "1", "2", "1", "4" }.Select(R), Table("s^3 + 2s^2 + 3s + 4").FirstColumn);

    [Fact]
    public void Explanation_HasAStepForEveryRow_AndAWarningWhenStopped()
    {
        Solution done = RouthExplainer.Explain(Table("s^3 + 2s^2 + 3s + 4"));

        // polynomial, two first rows, rows s^1 and s^0, the table, the conclusion
        Assert.Equal(6, done.Steps.Length);
        Assert.Equal("Kryterium Routha", done.Method);
        Assert.Empty(done.Warnings);
        Assert.All(done.Steps.Where(step => step.RuleId == "routh.row"), step => Assert.True(step.Formulas.Length >= 2));

        Solution stopped = RouthExplainer.Explain(Table("s^3 + s^2 + s + 1"));
        Assert.Single(stopped.Warnings);
        Assert.Contains("wielomian pomocniczy", stopped.Warnings[0]);
    }
}
