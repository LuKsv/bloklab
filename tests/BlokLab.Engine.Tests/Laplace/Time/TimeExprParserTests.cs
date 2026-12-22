using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;

namespace BlokLab.Engine.Tests.Laplace.Time;

/// <summary>Functions of time written like on paper read into the model (LWE-003).</summary>
public sealed class TimeExprParserTests
{
    private static RationalFunction N(long numerator, long denominator = 1) => ParamValue.Of(new BigRational(numerator, denominator));

    private static RationalFunction P(string name) => RationalFunction.Of(new Symbol(name));

    private static TimeWave W(RationalFunction c, int power = 0, RationalFunction? rate = null, WaveShape shape = WaveShape.Plain, RationalFunction? frequency = null, long delay = 0) =>
        new(c, power, rate ?? RationalFunction.Zero, shape, frequency, new BigRational(delay));

    private static TimeExpr F(params TimeExprTerm[] terms) => TimeExpr.Of(terms);

    public static TheoryData<string, TimeExpr> Expressions() => new()
    {
        { "2t", F(W(N(2), 1)) },
        { "3te^(-2t)", F(W(N(3), 1, N(-2))) },
        { "t^2 e^(-t)", F(W(N(1), 2, N(-1))) },
        { "t²e^(-t)", F(W(N(1), 2, N(-1))) },
        { "sin(3t)", F(W(N(1), shape: WaveShape.Sine, frequency: N(3))) },
        { "sin 3t", F(W(N(1), shape: WaveShape.Sine, frequency: N(3))) },
        { "e^(-2t)cos3t", F(W(N(1), rate: N(-2), shape: WaveShape.Cosine, frequency: N(3))) },
        { "e^-t", F(W(N(1), rate: N(-1))) },
        { "e^-2t", F(W(N(1), rate: N(-2))) },
        { "2/3t", F(W(N(2, 3), 1)) },
        { "exp(-t/3)", F(W(N(1), rate: N(-1, 3))) },
        { "1 - e^(-t)", F(W(N(1)), W(N(-1), rate: N(-1))) },
        { "5", F(W(N(5))) },
        { "A cos ωt", F(W(P("A"), shape: WaveShape.Cosine, frequency: P("ω"))) },
        { "e^(-at)", F(W(N(1), rate: -P("a"))) },
        { "(E/R)(1 - e^(-Rt/L))", F(W(P("E") / P("R")), W(-(P("E") / P("R")), rate: -(P("R") / P("L")))) },
        { "sinh(2t)", F(W(N(1), shape: WaveShape.HyperbolicSine, frequency: N(2))) },
        { "cosh t", F(W(N(1), shape: WaveShape.HyperbolicCosine, frequency: N(1))) },
        { "t sin(2t)", F(W(N(1), 1, shape: WaveShape.Sine, frequency: N(2))) },
        { "sin(t)^2", F(W(N(1, 2)), W(N(-1, 2), shape: WaveShape.Cosine, frequency: N(2))) },
        { "sin(t)cos(t)", F(W(N(1, 2), shape: WaveShape.Sine, frequency: N(2))) },
        { "(t + 1)^2", F(W(N(1), 2), W(N(2), 1), W(N(1))) },
        { "1(t)", F(W(N(1))) },
        { "2·1(t-3)", F(W(N(2), delay: 3)) },
        { "δ(t)", F(new TimeImpulse(N(1))) },
        { "3δ(t-2) + 1(t)", F(new TimeImpulse(N(3), delay: new BigRational(2)), W(N(1))) },
        { "sin(-2t)", F(W(N(-1), shape: WaveShape.Sine, frequency: N(2))) },
        { "sin(sqrt(2) t)", F(W(N(1), shape: WaveShape.Sine, frequency: RationalFunction.Of(Surds.Of(2)))) },
        { "e^(-t) - e^(-t)", TimeExpr.Zero },
        { "f(t) = 4 - 4e^(-t/2)", F(W(N(4)), W(N(-4), rate: N(-1, 2))) },
        { "t*e^(-t)*2", F(W(N(2), 1, N(-1))) },
        { "e^(-2t)(cos 3t + 2/3 sin 3t)", F(W(N(1), rate: N(-2), shape: WaveShape.Cosine, frequency: N(3)), W(N(2, 3), rate: N(-2), shape: WaveShape.Sine, frequency: N(3))) },
        { "t sinh(2t)", F(W(N(1), 1, shape: WaveShape.HyperbolicSine, frequency: N(2))) },
        { "cosh(t)^2", F(W(N(1, 4), rate: N(2)), W(N(1, 2)), W(N(1, 4), rate: N(-2))) },
    };

    [Theory]
    [MemberData(nameof(Expressions))]
    public void TheText_IsReadIntoTheModel(string text, TimeExpr expected)
    {
        Assert.True(TimeExprParser.TryParse(text, out TimeExpr? function, out ParseError? error), error?.Message);

        Assert.Equal(expected, function);
    }

    [Fact]
    public void TheNameBeforeTheEquals_IsKept()
    {
        Assert.True(TimeExprParser.TryParse("x(t) = 2t", out _, out string name, out _));
        Assert.Equal("x", name);
        Assert.True(TimeExprParser.TryParse("2t", out _, out name, out _));
        Assert.Equal("f", name);
    }

    [Theory]
    [InlineData("ln t", 0, "nie ma transformaty w tablicy")]
    [InlineData("1/t", 1, "nie ma transformaty w tablicy")]
    [InlineData("t^(1/2)", 3, "nie ma transformaty w tablicy")]
    [InlineData("tan(t)", 0, "nie ma transformaty w tablicy")]
    [InlineData("e^(t^2)", 0, "Wykładnik e musi mieć postać a·t")]
    [InlineData("sin(t^2)", 0, "Argument sin musi mieć postać ω·t")]
    [InlineData("e^(-t)·1(t-2)", 6, "nie da się zapisać dokładnie")]
    [InlineData("e", 0, "liczba niewymierna")]
    [InlineData("2s", 1, "zmienną jest t, a nie s")]
    [InlineData("x(t) + 1", 0, "niewiadoma funkcja")]
    [InlineData("x'", 1, "Pochodne")]
    [InlineData("(t + 1", 6, "Brakuje nawiasu zamykającego")]
    [InlineData("t/0", 1, "Dzielenie przez zero")]
    [InlineData("", 0, "Wpisz funkcję czasu")]
    [InlineData("sqrt(-2)", 5, "Pod pierwiastkiem")]
    public void AFunctionOutsideTheTable_GetsAPolishMessage(string text, int position, string fragment)
    {
        Assert.False(TimeExprParser.TryParse(text, out _, out ParseError? error));

        Assert.Contains(fragment, error.Message, StringComparison.Ordinal);
        Assert.Equal(position, error.Position);
    }
}
