using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace.Time;

/// <summary>The folded form of a result, as in the box of the user's solutions (LTR-027, docs/STYL.md §4).</summary>
public sealed class TimeFoldingTests
{
    private static RationalFunction R(string text) => BlockValues.Parse(text);

    private static TimeExpr T(string text)
    {
        Assert.True(TimeExprParser.TryParse(text, out TimeExpr? function, out ParseError? error), error?.Message);
        return function;
    }

    // The transform of a function of time without delays: one image at τ = 0.
    private static RationalFunction Image(TimeExpr function)
    {
        Assert.True(ForwardTransform.TryMatch(function, out ImmutableArray<TableMatch> matches, out _));
        DelayedImage image = Assert.Single(ForwardTransform.Sum(matches));
        Assert.Equal(BigRational.Zero, image.Delay);
        return image.Function;
    }

    // Tasks 1 and 2 (inverse transforms) and 3, 5 (equations) of set 1, with F(s) or X(s) for the check by the transform.
    public static TheoryData<string, string, string> UserTasks() => new()
    {
        { "2/(s^2*(3*s+1))", "2t - 6 + 6e^(-t/3)", "6((1/3)t − 1 + e^(−t/3))" },
        { "2/((s+2)*(s-3)^2)", "2/5·t·e^(3t) - 2/25·e^(3t) + 2/25·e^(-2t)", "(2/25)(e^(−2t) + e^(3t)(5t − 1))" },
        { "2*(s+2)/(s+1)^2", "2t·e^(-t) + 2e^(-t)", "2e^(−t)(t + 1)" },
        { "(2*s+12)/(s+2)^2", "2e^(-2t) + 8t·e^(-2t)", "2e^(−2t)(4t + 1)" },
    };

    [Theory]
    [MemberData(nameof(UserTasks))]
    public void UserTasks_FoldAsInTheBox_AndHaveTheSameTransform(string image, string expanded, string expected)
    {
        TimeExpr function = T(expanded);
        Assert.Equal(R(image), Image(function));

        MathNode? folded = TimeFolding.Of(function);

        Assert.NotNull(folded);
        Assert.Equal(expected, UnicodeFormatter.Format(folded));
        // The folded form read back is the same function: the same transform as the task.
        TimeExpr back = T(TextFormatter.Format(folded));
        Assert.Equal(function, back);
        Assert.Equal(R(image), Image(back));
    }

    [Fact]
    public void Task6_IsAlreadyFoldedByThePairOfCosineAndSine()
    {
        TimeExpr function = T("e^(-2t)·cos(3t) + 2/3·e^(-2t)·sin(3t)");

        Assert.Null(TimeFolding.Of(function));
        Assert.Equal("e^(−2t)(cos(3t) + (2/3)sin(3t))", UnicodeFormatter.Format(function.ToMathNode()));
        Assert.Equal(R("(s+4)/(s^2+4*s+13)"), Image(function));
    }

    [Theory]
    [InlineData("4 - 7/2·e^(-t/3) + 1/2·e^(-t)")]
    [InlineData("e^(-t) - e^(-2t)")]
    [InlineData("3e^(-t)")]
    [InlineData("t")]
    public void NothingSimpler_GivesNull(string text) => Assert.Null(TimeFolding.Of(T(text)));

    [Fact]
    public void AllNegative_TakesTheMinusOut()
    {
        TimeExpr function = T("-3t·e^(-t) - 3e^(-t)");

        MathNode? folded = TimeFolding.Of(function);

        Assert.NotNull(folded);
        Assert.Equal("−3e^(−t)(t + 1)", UnicodeFormatter.Format(folded));
        Assert.Equal(function, T(TextFormatter.Format(folded)));
    }

    [Fact]
    public void ANegativeGroup_HasTheMinusBeforeTheExponential()
    {
        TimeExpr function = T("1 - 5t·e^(-t) + e^(-t)");

        MathNode? folded = TimeFolding.Of(function);

        Assert.NotNull(folded);
        Assert.Equal("1 − e^(−t)(5t − 1)", UnicodeFormatter.Format(folded));
        Assert.Equal(function, T(TextFormatter.Format(folded)));
    }

    [Fact]
    public void ADelayOrAParameter_IsNotFolded()
    {
        Assert.Null(TimeFolding.Of(T("1(t-1) + 2t·1(t-1)")));
        Assert.True(TimeExprParser.TryParse("a·t·e^(-t) + a·e^(-t)", out TimeExpr? withParameter, out _));
        Assert.Null(TimeFolding.Of(withParameter));
    }

    [Fact]
    public void TheResidueMethod_ShowsBothFormsInTheResult()
    {
        Assert.True(ResidueInverse.TryExplain(R("2/(s^2*(3*s+1))"), out Solution? solution, out string? message), message);

        SolutionStep result = Assert.Single(solution.Steps, step => step.Kind == StepKind.Result);

        Assert.Equal(2, result.Formulas.Length);
        Assert.Equal("f (t) = 6((1/3)t − 1 + e^(−t/3))", UnicodeFormatter.Format(result.Formulas[1]));
    }
}
