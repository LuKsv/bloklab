using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Numeric;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace.Inverse;

/// <summary>Irrational real poles: residues in Q(√d), the sum of exponentials and the equivalent form with cosh and sinh (LTR-016).</summary>
public sealed class IrrationalPoleTests
{
    private static RationalFunction R(string text) => BlockValues.Parse(text);

    private static TimeExpr T(string text)
    {
        Assert.True(TimeExprParser.TryParse(text, out TimeExpr? function, out ParseError? error), error?.Message);
        return function;
    }

    // F(s), f(t) as the sum of exponentials, f(t) with cosh and sinh.
    public static TheoryData<string, string, string> Functions() => new()
    {
        { "1/(s^2-2)", "sqrt(2)/4·e^(sqrt(2)t) - sqrt(2)/4·e^(-sqrt(2)t)", "sqrt(2)/2·sinh(sqrt(2)t)" },
        { "s/(s^2-3)", "1/2·e^(sqrt(3)t) + 1/2·e^(-sqrt(3)t)", "cosh(sqrt(3)t)" },
        { "1/(s^2+2*s-1)", "sqrt(2)/4·e^((-1+sqrt(2))t) - sqrt(2)/4·e^((-1-sqrt(2))t)", "sqrt(2)/2·e^(-t)·sinh(sqrt(2)t)" },
        { "(s+1)/(s^2+2*s-1)", "1/2·e^((-1+sqrt(2))t) + 1/2·e^((-1-sqrt(2))t)", "e^(-t)·cosh(sqrt(2)t)" },
        { "(s+3)/(s^2-5)", "", "cosh(sqrt(5)t) + 3sqrt(5)/5·sinh(sqrt(5)t)" },
        { "1/(s*(s^2-2))", "", "-1/2 + 1/2·cosh(sqrt(2)t)" },
        { "1/(s^2+4*s+1)", "", "sqrt(3)/3·e^(-2t)·sinh(sqrt(3)t)" },
        { "(2*s+1)/((s+1)*(s^2-6))", "", "" },
    };

    [Theory]
    [MemberData(nameof(Functions))]
    public void IrrationalPoles_GiveBothForms_OfTheSameFunction(string image, string exponentials, string hyperbolic)
    {
        Assert.True(ResidueInverse.TryExplain(R(image), out Solution? solution, out string? message), message);
        Assert.True(ResidueInverse.TrySolve(R(image), out _, out _, out TimeExpr? original, out _));
        if (exponentials.Length > 0)
        {
            Assert.Equal(T(exponentials), original);
        }

        TimeExpr second = HyperbolicForm.Of(original);
        if (hyperbolic.Length > 0)
        {
            Assert.Equal(T(hyperbolic), second);
        }

        foreach (double t in new[] { 0.0, 0.4, 1.1, 2.3 })
        {
            Assert.Equal(TimeSamples.ValueAt(original, t), TimeSamples.ValueAt(second, t), 9);
        }

        Assert.Contains(solution.Steps, step => step.Title == "postać z cosh i sinh" && step.Verdict == "zgodne z transformatą wyniku");
    }
}
