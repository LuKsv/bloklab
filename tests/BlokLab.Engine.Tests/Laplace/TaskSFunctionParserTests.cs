using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace.Notation;

namespace BlokLab.Engine.Tests.Laplace;

public sealed class TaskSFunctionParserTests
{
    private static SFunctionTask Parse(string text)
    {
        Assert.True(TaskSFunctionParser.TryParse(text, out var task, out var error), error?.Message);
        return task;
    }

    private static RationalFunction Of(string text) => Parse(text).Function;

    private static RationalFunction S => RationalFunction.Of(Symbol.S);

    private static RationalFunction N(int value) => RationalFunction.Constant(value);

    [Fact]
    public void Task1_FromTheSet_IsParsedWithItsName()
    {
        SFunctionTask task = Parse("F(s) = 2/(s^2(3s+1))");
        Assert.Equal("F", task.Name);
        Assert.Equal("f", task.OriginalName);
        Assert.Equal(BigRational.Zero, task.Delay);
        Assert.True(RationalFunction.IsEquivalent(N(2) / (S * S * (N(3) * S + N(1))), task.Function));
    }

    [Fact]
    public void Task2_FromTheSet_IsParsed() =>
        Assert.True(RationalFunction.IsEquivalent(
            (N(2) * S + N(12)) / ((S + N(2)).Pow(2) * (S - N(3))),
            Of("F(s) = (2s+12)/((s+2)^2 (s-3))")));

    [Theory]
    [InlineData("Y(s) = 1/(s+1)", "Y", "y")]
    [InlineData("X(s)=s", "X", "x")]
    [InlineData("1/(s+1)", "", "f")]
    public void Name_IsKeptForTheOutput(string text, string name, string original)
    {
        SFunctionTask task = Parse(text);
        Assert.Equal(name, task.Name);
        Assert.Equal(original, task.OriginalName);
    }

    [Fact]
    public void ImplicitProducts_BindTighterThanDivision() =>
        Assert.True(RationalFunction.IsEquivalent(N(1) / (N(2) * S), Of("1/2s")));

    [Theory]
    [InlineData("s^2(3s+1)", "s*s*(3*s+1)")]
    [InlineData("(s+2)(s-3)^2", "(s+2)*(s-3)*(s-3)")]
    [InlineData("s²+1", "s*s+1")]
    [InlineData("s^(2)", "s*s")]
    [InlineData("s**2", "s*s")]
    [InlineData("-s+2", "2-s")]
    [InlineData("(s+1)^-1", "1/(s+1)")]
    [InlineData("(s+1)^(-2)", "1/((s+1)*(s+1))")]
    [InlineData("0,5s", "s/2")]
    [InlineData("s/(s+1)/(s+2)", "s/((s+1)*(s+2))")]
    [InlineData("1/(s^2+4s+13)", "1/(s*s+4*s+13)")]
    [InlineData("(s+4)/(s^2+4s+13)", "(s+4)/(s*s+4*s+13)")]
    public void Forms_AreEquivalentToTheirExpandedMeaning(string text, string expected) =>
        Assert.True(RationalFunction.IsEquivalent(Of(expected), Of(text)), text);

    [Fact]
    public void StackedFractions_AreParsed() =>
        Assert.True(RationalFunction.IsEquivalent(
            N(1) / (N(1) + N(1) / S),
            Of("1/(1+1/s)")));

    [Theory]
    [InlineData("e^(-2s)/(s+1)", "2")]
    [InlineData("e^-2s/(s+1)", "2")]
    [InlineData("exp(-2s)/(s+1)", "2")]
    [InlineData("e^(-s/2)/(s+1)", "1/2")]
    [InlineData("e^(-0,5s)/(s+1)", "1/2")]
    [InlineData("(1/(s+1)) e^(-3s)", "3")]
    [InlineData("1/(s+1)*e^(-3s)", "3")]
    [InlineData("F(s) = e^(-2s)(s+1)/s^2", "2")]
    [InlineData("e^(-s)e^(-2s)/s", "3")]
    [InlineData("(e^(-s)/s)^2", "2")]
    [InlineData("e^(0*s)/s", "0")]
    public void Delay_IsRecognizedSeparately(string text, string delay) =>
        Assert.Equal(BigRational.Parse(delay), Parse(text).Delay);

    [Fact]
    public void Delay_LeavesTheRationalPartWithoutTheExponential() =>
        Assert.True(RationalFunction.IsEquivalent(N(1) / (S + N(1)), Of("e^(-2s)/(s+1)")));

    [Fact]
    public void NoDelay_IsZero() => Assert.Equal(BigRational.Zero, Parse("1/s").Delay);

    [Theory]
    [InlineData("1/(s+1) +", "kończy się za wcześnie")]
    [InlineData("(s+1", "Brakuje nawiasu")]
    [InlineData("s+1)", "Nawias zamykający")]
    [InlineData("1/(s-s)", "Dzielenie przez zero")]
    [InlineData("1/0", "Dzielenie przez zero")]
    [InlineData("t+1", "zmienna s")]
    [InlineData("K/(s+1)", "Nazwa „K”")]
    [InlineData("sin(s)", "Funkcja „sin”")]
    [InlineData("s^s", "Wykładnik potęgi musi być całkowity")]
    [InlineData("s^0,5", "Wykładnik potęgi musi być całkowity")]
    [InlineData("2^s", "Wykładnik potęgi musi być całkowity")]
    [InlineData("e^(s)", "e^(as) z dodatnim a")]
    [InlineData("e^(-s^2)", "tylko jako e^(−as)")]
    [InlineData("e^(-s-1)", "Stała w wykładniku")]
    [InlineData("e^(-t)", "zmienna s")]
    [InlineData("1/(s+1) e^(-3s)", "w liczniku, nie w mianowniku")]
    [InlineData("1/(e^(-s))", "w liczniku, nie w mianowniku")]
    [InlineData("1+e^(-s)", "tylko przy całym wyrażeniu")]
    [InlineData("1/(s+1) 3", "Między czynnikami")]
    [InlineData("1 2", "Między czynnikami")]
    [InlineData("s */ 2", "Nie rozumiem „/”")]
    [InlineData("", "puste")]
    [InlineData("1/(s+1) # 2", "Nieoczekiwany znak")]
    public void Mistakes_GiveAPolishMessage(string text, string fragment)
    {
        Assert.False(TaskSFunctionParser.TryParse(text, out var task, out var error));
        Assert.Null(task);
        Assert.Contains(fragment, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ErrorPosition_PointsAtTheProblem()
    {
        Assert.False(TaskSFunctionParser.TryParse("1/(s+1) 3", out _, out var error));
        Assert.Equal(8, error.Position);
        Assert.False(TaskSFunctionParser.TryParse("2/(s+K)", out _, out error));
        Assert.Equal(5, error.Position);
    }

    [Fact]
    public void NullText_Throws() => Assert.Throws<ArgumentNullException>(() => TaskSFunctionParser.TryParse(null!, out _, out _));
}
