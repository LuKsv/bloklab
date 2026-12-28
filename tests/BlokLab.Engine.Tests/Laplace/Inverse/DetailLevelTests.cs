using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace.Inverse;

/// <summary>The readability of the inverse transform (LTR-023): named steps with formulas, helper steps, three levels of detail.</summary>
public sealed class DetailLevelTests
{
    public static TheoryData<string> Functions => ["F(s) = 2/(s^2(3s+1))", "Y(s) = 2/((s+2)(s-3)^2)", "(s+4)/(s^2+4*s+13)", "3/(s(s+1))", "1/(s^3+s+1)"];

    private static Solution Explain(string text, DetailLevel level)
    {
        Assert.True(TaskSFunctionParser.TryParse(text, out SFunctionTask? task, out var error), error?.Message);
        Assert.True(OriginalExplainer.TryExplain(task, level, out Solution? solution, out string? message), message);
        return solution;
    }

    [Theory]
    [MemberData(nameof(Functions))]
    public void ThreeLevels_GiveDifferentNumbersOfSteps_AndTheSameResult(string text)
    {
        Solution brief = Explain(text, DetailLevel.Brief);
        Solution normal = Explain(text, DetailLevel.Normal);
        Solution detailed = Explain(text, DetailLevel.Detailed);

        Assert.True(brief.Steps.Length < normal.Steps.Length, $"{brief.Steps.Length} vs {normal.Steps.Length}");
        Assert.True(normal.Steps.Length < detailed.Steps.Length, $"{normal.Steps.Length} vs {detailed.Steps.Length}");
        Assert.Equal(UnicodeFormatter.Format(detailed.Result), UnicodeFormatter.Format(brief.Result));
        Assert.Equal(detailed.VerifiedBy, brief.VerifiedBy);
        Assert.Equal(Enumerable.Range(1, brief.Steps.Length), brief.Steps.Select(step => step.Number));
    }

    [Theory]
    [MemberData(nameof(Functions))]
    public void EveryStepOfTheWay_HasANameAndAFormula(string text)
    {
        Solution solution = Explain(text, DetailLevel.Brief);

        Assert.All(solution.Steps, step =>
        {
            Assert.False(string.IsNullOrWhiteSpace(step.Title));
            Assert.NotEmpty(step.Formulas);
        });
        Assert.Equal(StepKind.Result, solution.Steps.Single(step => step.Kind == StepKind.Result).Kind);
    }

    [Fact]
    public void NotesAndSecondMethods_AreHelpers_TheTransformCheckIsNot()
    {
        Solution solution = Explain("F(s) = 2/(s^2(3s+1))", DetailLevel.Detailed);

        Assert.True(SolutionDetail.IsHelper(solution.Steps.Single(step => step.Kind == StepKind.Notes)));
        Assert.True(SolutionDetail.IsHelper(solution.Steps.Single(step => step.Title == "współczynniki metodą porównania")));
        Assert.False(SolutionDetail.IsHelper(solution.Steps.Single(step => step.Title == "transformata wyniku")));
        Assert.False(SolutionDetail.IsHelper(solution.Steps.Single(step => step.Title == "Suma residuów")));
    }
}
