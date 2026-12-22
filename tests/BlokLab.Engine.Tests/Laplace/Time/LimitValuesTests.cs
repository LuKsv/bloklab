using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace.Time;

/// <summary>The initial and the final value theorems in the tasks and as the check step (LTR-020).</summary>
public sealed class LimitValuesTests
{
    private static RationalFunction R(string text) => BlockValues.Parse(text);

    private static TimeExpr T(string text)
    {
        Assert.True(TimeExprParser.TryParse(text, out TimeExpr? function, out ParseError? error), error?.Message);
        return function;
    }

    // The tasks of set 1 (docs/STYL.md §4): F(s), f(t), f(0⁺) and f(∞) (null when W11 must not be used).
    public static TheoryData<string, string, string, string?> Tasks() => new()
    {
        { "2/(s^2*(3*s+1))", "2t - 6 + 6e^(-t/3)", "0", null },
        { "2/((s+2)*(s-3)^2)", "2/25·e^(-2t) + 2/5·t·e^(3t) - 2/25·e^(3t)", "0", null },
        { "(2*s+4)/(s+1)^2", "2t·e^(-t) + 2e^(-t)", "2", "0" },
        { "(3*s^2+6*s+4)/(s*(s+1)*(3*s+1))", "4 - 7/2·e^(-t/3) + 1/2·e^(-t)", "1", "4" },
        { "(2*s+12)/(s+2)^2", "2e^(-2t) + 8t·e^(-2t)", "2", "0" },
        { "(s+4)/(s^2+4*s+13)", "e^(-2t)·cos(3t) + 2/3·e^(-2t)·sin(3t)", "1", "0" },
    };

    [Theory]
    [MemberData(nameof(Tasks))]
    public void TheTheorems_AgreeWithTheResults_OfTheReferenceTasks(string image, string original, string initial, string? final)
    {
        ValueCheck check = LimitValues.Check(R(image), T(original));
        Assert.True(check.Agrees);
        Assert.Equal(R(initial), check.Initial.Value);
        Assert.Equal(R(initial), check.AtZero);
        if (final is null)
        {
            Assert.False(check.Final.Applicable);
        }
        else
        {
            Assert.Equal(R(final), check.Final.Value);
        }

        SolutionStep step = LimitValues.CheckStep(5, R(image), T(original));
        Assert.Contains("Wartości się zgadzają", step.Body.ToPlainText(), StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Tasks))]
    public void TheTask_HasTheTheoremsAndTheComparison(string image, string original, string initial, string? final)
    {
        _ = original;
        _ = initial;
        Solution solution = LimitValues.Explain(R(image));
        Assert.Equal("Dane", solution.Steps[0].Title);
        Assert.Equal("Wartość początkowa (W10)", solution.Steps[1].Title);
        Assert.Equal("Wartość końcowa (W11)", solution.Steps[2].Title);
        Assert.Equal(final is null, solution.Steps[2].Formulas.Length == 0);
        Assert.Equal("Sprawdzenie: wartość początkowa i końcowa", solution.Steps[^1].Title);
        Assert.Contains("Wartości się zgadzają", solution.Steps[^1].Body.ToPlainText(), StringComparison.Ordinal);
    }

    [Fact]
    public void PolesOnTheImaginaryAxis_AreNamed()
    {
        string reason = LimitValues.Final(R("1/(s^2+1)")).Reason!;
        Assert.Contains("osi urojonej", reason, StringComparison.Ordinal);
        Assert.Contains("drga", reason, StringComparison.Ordinal);
        Assert.Contains("w zerze", LimitValues.Final(R("1/s^2")).Reason!, StringComparison.Ordinal);
    }

    [Fact]
    public void APoleInTheRightHalfPlane_IsNamed()
    {
        string reason = LimitValues.Final(R("1/(s-2)")).Reason!;
        Assert.Contains("prawej półpłaszczyźnie", reason, StringComparison.Ordinal);
        Assert.Contains("prawej półpłaszczyźnie", LimitValues.Final(R("1/(s*(s^2-s+1))")).Reason!, StringComparison.Ordinal);
    }

    [Fact]
    public void AWrongResult_DoesNotAgree()
    {
        ValueCheck check = LimitValues.Check(R("1/(s*(s+1))"), T("2 - e^(-t)"));
        Assert.False(check.Agrees);
        Assert.Contains("błąd programu", LimitValues.CheckStep(1, R("1/(s*(s+1))"), T("2 - e^(-t)")).Body.ToPlainText(), StringComparison.Ordinal);
    }

    [Fact]
    public void AnImproperImage_HasNoInitialValue() =>
        Assert.False(LimitValues.Initial(R("(s+2)/(s+1)")).Applicable);
}
