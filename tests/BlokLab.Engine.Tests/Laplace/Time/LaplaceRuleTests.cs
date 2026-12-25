using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Numeric;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace.Time;

/// <summary>The properties W2, W3, W4, W6, W7 as rules: each agrees with the definition on ten functions (LTR-007).</summary>
public sealed class LaplaceRuleTests
{
    private static TimeExpr F(string text)
    {
        Assert.True(TimeExprParser.TryParse(text, out TimeExpr? function, out var error), error?.Message);
        return function;
    }

    // "text @ τ": the term of the text switched on at τ.
    private static TimeExpr Function(string text)
    {
        if (!text.Contains(" @ ", StringComparison.Ordinal))
        {
            return F(text);
        }

        string[] parts = text.Split(" @ ");
        var wave = (TimeWave)Assert.Single(F(parts[0]).Terms);
        return TimeExpr.Of(new TimeWave(wave.Coefficient, wave.Power, wave.Rate, wave.Shape, wave.Frequency, new BigRational(long.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture))));
    }

    public static TheoryData<string, string> Cases() => new()
    {
        { "W2", "e^(-t)" }, { "W2", "3te^(-2t)" }, { "W2", "e^(-t)sin(2t)" }, { "W2", "e^(-t/2)cos t" }, { "W2", "t^2e^(-t)" },
        { "W2", "e^(-2t)sinh(t)" }, { "W2", "e^(-t)cosh(t/2)" }, { "W2", "t e^(-t) sin t" }, { "W2", "t^3 e^(-3t)" }, { "W2", "-2e^(-t/3) cos(2t)" },
        { "W3", "1 @ 2" }, { "W3", "t @ 1" }, { "W3", "e^(-t) @ 1" }, { "W3", "sin t @ 2" }, { "W3", "t^2 @ 1" },
        { "W3", "cos(2t) @ 3" }, { "W3", "te^(-t) @ 1" }, { "W3", "sinh t @ 2" }, { "W3", "e^(-t)sin t @ 1" }, { "W3", "3t^2e^(-t) @ 2" },
        { "W4", "sin(2t)" }, { "W4", "cos(3t)" }, { "W4", "t sin(2t)" }, { "W4", "e^(-2t)sin(2t)" }, { "W4", "sinh(2t)" },
        { "W4", "cosh(t/2)" }, { "W4", "t^2 cos(2t)" }, { "W4", "e^(-t)cos(3t)" }, { "W4", "3t sinh(t/2)" }, { "W4", "sin(5t/2)" },
        { "W6", "1 - cos t" }, { "W6", "t" }, { "W6", "1 - e^(-t)" }, { "W6", "sin t" }, { "W6", "t^2" },
        { "W6", "t e^(-t)" }, { "W6", "sinh t" }, { "W6", "1 - e^(-2t)cos t" }, { "W6", "t sin t" }, { "W6", "e^(-t) - e^(-2t)" },
        { "W7", "t" }, { "W7", "t^2" }, { "W7", "t sin t" }, { "W7", "t^2 cos(2t)" }, { "W7", "te^(-t)" },
        { "W7", "t sinh(t)" }, { "W7", "t^2 e^(-t) sin t" }, { "W7", "3t^3" }, { "W7", "t cosh(2t)" }, { "W7", "t e^(-2t) cos(3t)" },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void TheRule_AgreesWithTheDefinition(string label, string text)
    {
        ILaplaceRule rule = PropertyTransform.Rules.Single(r => r.Label == label);
        TimeExpr f = Function(text);

        RuleApplication application = Assert.IsType<RuleApplication>(PropertyTransform.Apply(rule, f));

        AssertTransform(f, application.Image);
    }

    [Fact]
    public void ATermOutsideTheTable_IsReachedThroughTheProperties()
    {
        // t²e^(−t)·sin t → W2 → t²·sin t → W7 → t·sin t (T13).
        TimeExprTerm term = Assert.Single(F("t^2 e^(-t) sin t").Terms);

        Assert.True(PropertyTransform.TryTransform(term, out TermTransform? result));

        Assert.Equal(13, result.Base.Entry.Number);
        Assert.Equal(["W7", "W2"], result.Rules.Select(r => r.Rule.Label));
        AssertTransform(TimeExpr.Of(term), result.Image);
    }

    [Fact]
    public void ADelayedTerm_IsTransformedInItsOwnTime()
    {
        TimeExpr f = Function("e^(-t) @ 1");

        Assert.True(PropertyTransform.TryTransform(f.Terms[0], out TermTransform? result));

        Assert.Equal(5, result.Base.Entry.Number);
        Assert.Equal(["W3"], result.Rules.Select(r => r.Rule.Label));
        Assert.Equal(BigRational.One, result.Image.Delay);
    }

    [Fact]
    public void ATermInTheTable_NeedsNoProperty()
    {
        Assert.True(PropertyTransform.TryTransform(F("e^(-2t)sin(3t)").Terms[0], out TermTransform? result));

        Assert.Empty(result.Rules);
        Assert.Equal(9, result.Base.Entry.Number);
    }

    [Fact]
    public void TheRulesThatAreNotChosenByThemselves_AreOnlyUsedOnRequest()
    {
        Assert.False(PropertyTransform.Rules.Single(r => r.Label == "W4").IsAutomatic);
        Assert.False(PropertyTransform.Rules.Single(r => r.Label == "W6").IsAutomatic);
        Assert.Null(PropertyTransform.Apply(PropertyTransform.Rules.Single(r => r.Label == "W6"), F("cos t")));
        Assert.Null(PropertyTransform.Apply(PropertyTransform.Rules.Single(r => r.Label == "W4"), F("sin t")));
        Assert.True(PropertyTransform.TryTransform(new TimeImpulse(RationalFunction.One, 1), out TermTransform? derivative));
        Assert.Equal(RationalFunction.Of(Symbol.S), derivative.Image.Function);
    }

    [Fact]
    public void TheStep_ShowsTheFormulaTheParametersAndTheResult()
    {
        RuleApplication application = PropertyTransform.Apply(PropertyTransform.Rules.Single(r => r.Label == "W2"), F("e^(-2t)sin(3t)"))!;

        SolutionStep step = PropertyTransform.Step(2, application);

        Assert.Equal("W2: przesunięcie w s (tłumienie)", step.Title);
        string text = string.Join("\n", step.Formulas.Select(TextFormatter.Format));
        Assert.Contains("ℒ[e^(at)·f(t)] = F(s − a)", text, StringComparison.Ordinal);
        Assert.Contains("a = -2", text, StringComparison.Ordinal);
        Assert.Equal(4, step.Formulas.Length);
    }

    private static void AssertTransform(TimeExpr f, DelayedImage image)
    {
        double start = f.Terms.Min(term => term.Delay).ToDouble();
        foreach (double s in new[] { 3.0, 4.5, 6.0 })
        {
            double table = TimeSamples.Number(image.Function.Evaluate(new Dictionary<Symbol, BigRational> { [Symbol.S] = new BigRational((long)(s * 2), 2) }))
                * Math.Exp(-image.Delay.ToDouble() * s);
            double definition = LaplaceIntegral(f, s, start);
            Assert.True(Math.Abs(table - definition) < 1e-6 * (1 + Math.Abs(definition)), $"{f} at s = {s}: rule {table}, ∫ f e^(−st) dt = {definition}");
        }
    }

    private static double LaplaceIntegral(TimeExpr f, double s, double start)
    {
        const int Steps = 40000;
        double end = start + 40;
        double h = (end - start) / Steps;
        double Value(double t) => TimeSamples.ValueAt(f, t) * Math.Exp(-s * t);
        double sum = Value(start + 1e-12) + Value(end);
        for (int k = 1; k < Steps; k++)
        {
            sum += Value(start + (k * h)) * (k % 2 == 1 ? 4 : 2);
        }

        return sum * h / 3;
    }
}
