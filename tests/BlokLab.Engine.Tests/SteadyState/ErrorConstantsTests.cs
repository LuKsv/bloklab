using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.SteadyState;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.SteadyState;

public class ErrorConstantsTests
{
    private static ErrorConstants Of(string openLoop) => ErrorConstants.Of(BlockValues.Parse(openLoop));

    private static void Is(ErrorConstant constant, string? expected)
    {
        if (expected is null)
        {
            Assert.True(constant.IsInfinite);
        }
        else
        {
            Assert.False(constant.IsInfinite);
            Assert.Equal(BlockValues.Parse(expected), constant.Value);
        }
    }

    [Fact]
    public void TypeZero_HasAFiniteKp_AndZeroKvAndKa()
    {
        ErrorConstants k = Of("5/((s+1)(s+2))");

        Assert.Equal(0, k.Type);
        Is(k.Kp, "5/2");
        Is(k.Kv, "0");
        Is(k.Ka, "0");
    }

    [Fact]
    public void TypeOne_HasAnInfiniteKp_AndAFiniteKv()
    {
        ErrorConstants k = Of("10/(s(s+2))");

        Assert.Equal(1, k.Type);
        Is(k.Kp, null);
        Is(k.Kv, "5");
        Is(k.Ka, "0");
    }

    [Fact]
    public void TypeTwo_HasAFiniteKaOnly()
    {
        ErrorConstants k = Of("4(s+1)/(s^2(s+4))");

        Assert.Equal(2, k.Type);
        Is(k.Kp, null);
        Is(k.Kv, null);
        Is(k.Ka, "1");
    }

    [Fact]
    public void AParameter_StaysInTheConstant()
    {
        ErrorConstants k = Of("K/(s(s+1))");

        Assert.Equal(1, k.Type);
        Is(k.Kv, "K");
    }

    [Fact]
    public void AZeroAtTheOrigin_LowersTheOrder_ButTheTypeStaysAtZero()
    {
        ErrorConstants k = Of("s/(s+1)");

        Assert.Equal(0, k.Type);
        Is(k.Kp, "0");
        Is(k.Kv, "0");
        Is(k.Ka, "0");
    }

    [Fact]
    public void ACommonFactorOfSIsCancelled_SoItDoesNotCountAsAnIntegrator()
    {
        ErrorConstants k = Of("s(s+3)/(s(s+1)(s+2))");

        Assert.Equal(0, k.Type);
        Is(k.Kp, "3/2");
    }

    [Fact]
    public void Explanation_ListsTheTypeAndThreeConstants()
    {
        Solution solution = Of("10/(s(s+2))").Explain();

        Assert.Equal(5, solution.Steps.Length);
        Assert.Equal("Stałe uchybowe", solution.Method);
        Assert.Contains("∞", Algebra_Text(solution));
    }

    private static string Algebra_Text(Solution solution) => BlokLab.Algebra.Display.TextFormatter.Format(solution.Result);
}
