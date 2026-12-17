using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace.Equations;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>The task notation of differential equations (docs/DSL.md §10): what is accepted and what is refused with a Polish message.</summary>
public class OdeParserTests
{
    private const string NotAtZero = "warunki podaj w t = 0";

    [Theory]
    [InlineData("x' + x = 0, x(1) = 2", 14)]
    [InlineData("x' + x = 0, x(2) = 1", 14)]
    [InlineData("x'' + x = 0, x(0) = 1, x'(1/2) = 0", 26)]
    [InlineData("x' + x = 0, x(-1) = 2", 14)]
    [InlineData("x' + x = 0, x(t) = 2", 14)]
    public void AConditionAtAnotherPoint_IsRefused_NotTakenAsZero(string text, int position)
    {
        Assert.False(OdeParser.TryParse(text, out _, out ParseError? error));

        Assert.Contains(NotAtZero, error.Message, StringComparison.Ordinal);
        Assert.Equal(position, error.Position);
    }

    [Theory]
    [InlineData("x' + x = 0, x(0) = 2")]
    [InlineData("x' + x = 0, x(0+) = 2")]
    [InlineData("x' + x = 0, x(0⁺) = 2")]
    [InlineData("x' + x = 0, x(0-) = 2")]
    [InlineData("x' + x = 0, x(0⁻) = 2")]
    public void TheInitialPoint_MayBeWrittenAsZeroPlusOrMinus(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out ParseError? error), error?.Message);

        Assert.True(task.Conditions.ContainsKey(0));
    }

    [Fact]
    public void AConditionWithoutThePoint_AsksForIt()
    {
        Assert.False(OdeParser.TryParse("x' + x = 0, x = 2", out _, out ParseError? error));

        Assert.Contains("x(0) = 1", error.Message, StringComparison.Ordinal);
    }
}
