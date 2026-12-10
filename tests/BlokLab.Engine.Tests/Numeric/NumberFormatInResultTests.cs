using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Tests.Numeric;

public class NumberFormatInResultTests
{
    private static PolesAndZeros Of(string transfer) => PolesAndZeros.Of(BlockValues.Parse(transfer));

    [Fact]
    public void ExactFractionalRoots_FollowTheNumberFormat()
    {
        PolesAndZeros roots = Of("(4*s - 1)/((2*s + 1)*(s + 4))");

        Assert.Equal(["−4", "−1/2"], roots.PoleTextsIn(NumberFormat.Fractions));
        Assert.Equal(["−4", "−0,5"], roots.PoleTextsIn(NumberFormat.Decimals()));
        Assert.Equal(["0,25"], roots.ZeroTextsIn(NumberFormat.Decimals()));
        Assert.Equal(["0.25"], roots.ZeroTextsIn(NumberFormat.Decimals(3, '.')));
        Assert.Equal(["1/4"], roots.ZeroTexts);
    }

    [Fact]
    public void ThirdIsRoundedToTheDigits()
    {
        Assert.Equal(["−0,333"], Of("1/(3*s + 1)").PoleTextsIn(NumberFormat.Decimals(3)));
    }
}
