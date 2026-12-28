using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace.Inverse;

/// <summary>
/// „Znajdź oryginał” in the words of the task (LDZ-039, docs/STYL.md §1 and §4): the function as it was typed in the
/// data and in the check ℒ[f(t)], and the names Y(s) → y(t), X(s) → x(t) in the steps and in the result.
/// </summary>
public sealed class OriginalNamesTests
{
    private static Solution Explain(string text)
    {
        Assert.True(TaskSFunctionParser.TryParse(text, out SFunctionTask? task, out var error), error?.Message);
        Assert.True(OriginalExplainer.TryExplain(task, out Solution? solution, out string? message), message);
        return solution;
    }

    private static IEnumerable<string> Formulas(Solution solution) => solution.Steps.SelectMany(step => step.Formulas).Select(UnicodeFormatter.Format);

    private static IEnumerable<string> Texts(Solution solution) => solution.Steps.Select(step => step.Title + " " + step.Body.ToPlainText());

    [Fact]
    public void TheParser_KeepsTheTypedFunction()
    {
        Assert.True(TaskSFunctionParser.TryParse("F(s) = 2/(s^2(3s+1))", out SFunctionTask? task, out _));
        Assert.Equal("2/(s²(3s + 1))", UnicodeFormatter.Format(task.Given!));

        Assert.True(TaskSFunctionParser.TryParse("e^(-2s)/(s+1)", out SFunctionTask? delayed, out _));
        Assert.Null(delayed.Given);
    }

    [Fact]
    public void Task1_HasTheTypedFunction_InTheDataAndInTheCheck()
    {
        Solution solution = Explain("F(s) = 2/(s^2(3s+1))");

        Assert.Equal("F (s) = 2/(s²(3s + 1))", UnicodeFormatter.Format(solution.Steps[0].Formulas[0]));
        Assert.Contains("ℒ (f (t)) = 2/(s²(3s + 1))", Formulas(solution));
        Assert.DoesNotContain(Formulas(solution), formula => formula.Contains("3s³ + s²", StringComparison.Ordinal) && formula.StartsWith("F", StringComparison.Ordinal));
        Assert.StartsWith("f (t) = ", UnicodeFormatter.Format(solution.Result), StringComparison.Ordinal);
    }

    [Fact]
    public void Task2_IsWrittenWithYOfT_InTheStepsAndInTheResult()
    {
        Solution solution = Explain("Y(s) = 2/((s+2)(s-3)^2)");

        Assert.Equal("Y (s) = 2/((s + 2)(s − 3)²)", UnicodeFormatter.Format(solution.Steps[0].Formulas[0]));
        Assert.StartsWith("y (t) = ", UnicodeFormatter.Format(solution.Result), StringComparison.Ordinal);
        Assert.Contains("ℒ (y (t)) = 2/((s + 2)(s − 3)²)", Formulas(solution));
        Assert.DoesNotContain(Formulas(solution), formula => formula.Contains("f (t)", StringComparison.Ordinal) || formula.Contains("F (s)", StringComparison.Ordinal));
        Assert.DoesNotContain(Texts(solution), text => text.Contains("f(t)", StringComparison.Ordinal) || text.Contains("F(s)", StringComparison.Ordinal));
        Assert.Contains(Texts(solution), text => text.Contains("y(t) = ?", StringComparison.Ordinal));
    }

    [Fact]
    public void ABareFunction_KeepsFAndf_AndXGivesx()
    {
        Assert.StartsWith("f (t) = ", UnicodeFormatter.Format(Explain("1/(s+1)").Result), StringComparison.Ordinal);
        Assert.StartsWith("x (t) = ", UnicodeFormatter.Format(Explain("X(s) = 1/(s+1)").Result), StringComparison.Ordinal);
        Assert.StartsWith("f (t) = ", UnicodeFormatter.Format(Explain("F(s) = e^(-2s)/(s+1)").Result), StringComparison.Ordinal);
        Assert.StartsWith("y (t) = ", UnicodeFormatter.Format(Explain("Y(s) = e^(-2s)/(s+1)").Result), StringComparison.Ordinal);
    }
}
