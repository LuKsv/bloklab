using BlokLab.Algebra;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>Systems of differential equations (LWE-007): equations in lines or after semicolons, shared conditions, the count check.</summary>
public sealed class OdeSystemParserTests
{
    private static OdeSystem Parse(string text)
    {
        Assert.True(OdeParser.TryParseSystem(text, out OdeSystem? system, out var error), $"{text}: {error?.Message}");
        return system;
    }

    private static RationalFunction[] Numbers(params int[] values) => [.. values.Select(value => RationalFunction.Constant(value))];

    [Fact]
    public void ATwoByTwoSystem_InTwoLines_WithSharedConditions()
    {
        OdeSystem system = Parse("x' = -x + y\ny' = x - y + 1\nx(0) = 1, y(0) = 0");

        Assert.Equal(["x", "y"], system.Unknowns);
        Assert.Equal(2, system.Equations.Length);
        // x' + x − y = 0
        Assert.Equal(Numbers(1, 1), system.Equations[0].Coefficients["x"]);
        Assert.Equal(Numbers(-1), system.Equations[0].Coefficients["y"]);
        Assert.Empty(system.Equations[0].Forcing);
        // y' + y − x = 1
        Assert.Equal(Numbers(-1), system.Equations[1].Coefficients["x"]);
        Assert.Equal(Numbers(1, 1), system.Equations[1].Coefficients["y"]);
        Assert.Single(system.Equations[1].Forcing);
        Assert.Equal(RationalFunction.One, system.Conditions["x"][0]);
        Assert.Equal(RationalFunction.Zero, system.Conditions["y"][0]);
        Assert.Equal((1, 1), (system.OrderOf("x"), system.OrderOf("y")));
    }

    [Fact]
    public void ThreeEquations_AfterSemicolons()
    {
        OdeSystem system = Parse("x' = y; y' = z; z' = -x - 2y - 3z + e^(-t); x(0) = 1; y(0) = 0; z(0) = 0");

        Assert.Equal(["x", "y", "z"], system.Unknowns);
        Assert.Equal(3, system.Equations[2].Coefficients.Count);
        Assert.Equal(Numbers(3, 1), system.Equations[2].Coefficients["z"]);
        Assert.Single(system.Equations[2].Forcing);
        Assert.Equal(3, system.Conditions.Values.Sum(conditions => conditions.Count));
    }

    [Fact]
    public void ASecondOrderUnknown_TakesTwoConditions()
    {
        OdeSystem system = Parse("x'' + y = 0\ny' - x = 0\nx(0) = 1, x'(0) = 2, y(0) = 3");

        Assert.Equal(2, system.OrderOf("x"));
        Assert.Equal(Numbers(1, 2), system.Conditions["x"].Values.ToArray());
    }

    [Theory]
    [InlineData("x' = -x + y(t)", "1 równanie i 2 niewiadome")]
    [InlineData("x' = y\ny' = x\nz' = x + y + w'", "3 równania i 4 niewiadome")]
    [InlineData("x' = -x\nx' = 2x", "2 równania i 1 niewiadomą")]
    public void TheNumberOfEquations_MustBeTheNumberOfUnknowns(string text, string part)
    {
        Assert.False(OdeParser.TryParseSystem(text, out _, out var error));
        Assert.Contains(part, error!.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("x' = y\ny' = -x\nz(0) = 1", "niewiadome układu to x, y")]
    [InlineData("x' = y\ny' = -x\nx'(0) = 1", "Usuń ten warunek")]
    [InlineData("x' = y\ny' = -x\nx(0) = 1, x(0) = 2", "dwa razy")]
    public void WrongConditions_AreAPolishError(string text, string part)
    {
        Assert.False(OdeParser.TryParseSystem(text, out _, out var error));
        Assert.Contains(part, error!.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void OneEquation_StillSaysThatASystemGoesInLines()
    {
        Assert.False(OdeParser.TryParse("x' = -x + y'", out _, out var error));
        Assert.Contains("osobnych liniach", error!.Message, StringComparison.Ordinal);
    }
}
