using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Generator;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>„Podpowiedź” (LDZ-024): three levels with the rule and its general formula, never the result of the step.</summary>
public sealed class LaplaceHintsTests
{
    // Every text the hint must not show: the result, its terms, X(s) or F(s) of the task and its simple fractions.
    private static IEnumerable<string> Results(GeneratedLaplaceTask task)
    {
        yield return task.Answer.ToString();
        foreach (TimeExprTerm term in task.Answer.Terms)
        {
            yield return TimeExpr.Of(term).ToString();
        }

        Algebra.RationalFunction function;
        if (task.Kind == GeneratedTaskKind.Original)
        {
            Assert.True(TaskSFunctionParser.TryParse(task.Text, out SFunctionTask? image, out _));
            function = image.Function;
        }
        else
        {
            Assert.True(OdeParser.TryParse(task.Text, out OdeTask? ode, out _));
            Assert.True(OdeSolver.TrySolve(ode.Equation, ode.ConditionsOrZero(), out OdeSolution? solution, out _));
            function = solution.Transform;
        }

        yield return function.ToString();
        if (InversePreparation.TryPrepare(function, out PreparedInverse? prepared, out _) && CoefficientComparison.TrySolve(prepared.Numerator, prepared.Denominator, out var parts))
        {
            foreach (FractionPart part in parts.Value)
            {
                yield return part.ToRationalFunction().ToString();
                yield return part.Numerator.ToPolynomial(Algebra.Symbol.S).ToString() + "/";
            }
        }
    }

    [Theory]
    [InlineData(LaplaceTaskLevel.Easy)]
    [InlineData(LaplaceTaskLevel.Medium)]
    [InlineData(LaplaceTaskLevel.Hard)]
    public void NoHint_ContainsTheResultOfTheStep(LaplaceTaskLevel level)
    {
        var problems = new List<string>();
        for (int seed = 0; seed < 60; seed++)
        {
            GeneratedLaplaceTask task = LaplaceTaskGenerator.Generate(seed, level, seed % 2 == 0 ? GeneratedTaskKind.Original : GeneratedTaskKind.Equation);
            string[] results = [.. Results(task).Where(text => text.Length > 2)];
            for (int hint = 1; hint <= LaplaceHints.Levels; hint++)
            {
                string text = LaplaceHints.For(task, hint);
                problems.AddRange(results.Where(result => text.Contains(result, StringComparison.Ordinal)).Select(result => $"{task.Text}, podpowiedź {hint} zawiera {result}"));
            }
        }

        Assert.True(problems.Count == 0, string.Join('\n', problems));
    }

    [Fact]
    public void TheThreeLevels_AreDifferent_AndMoreClicksStayAtTheLast()
    {
        GeneratedLaplaceTask task = LaplaceTaskGenerator.Generate(1, LaplaceTaskLevel.Medium, GeneratedTaskKind.Equation);

        string[] hints = [.. Enumerable.Range(1, LaplaceHints.Levels).Select(level => LaplaceHints.For(task, level))];

        Assert.Equal(3, hints.Distinct().Count());
        Assert.Equal(hints[^1], LaplaceHints.For(task, 7));
        Assert.Equal(hints[0], LaplaceHints.For(task, 0));
        Assert.Contains("W5", hints[0], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("F(s) = 1/((s+1)(s+2))", "Rozłóż", null)]
    [InlineData("F(s) = 1/((s+1)^3)", "n-krotny", "dopełnij")]
    [InlineData("F(s) = (s+4)/(s^2+4*s+13)", "dopełnij", "n-krotny")]
    [InlineData("F(s) = e^(-2s)/(s+1)", "W3", "dopełnij")]
    public void TheHints_FitThePoles_OfTheTask(string text, string expected, string? absent)
    {
        Assert.True(TaskSFunctionParser.TryParse(text, out SFunctionTask? image, out _));
        Assert.True(DelayedInverse.TrySolve([new DelayedImage(image.Function, image.Delay)], out TimeExpr? original, out _));
        var task = new GeneratedLaplaceTask(0, LaplaceTaskLevel.Easy, GeneratedTaskKind.Original, text, original);

        string all = string.Join(" ", Enumerable.Range(1, LaplaceHints.Levels).Select(level => LaplaceHints.For(task, level)));

        Assert.Contains(expected, all, StringComparison.Ordinal);
        if (absent is not null)
        {
            Assert.DoesNotContain(absent, all, StringComparison.Ordinal);
        }
    }
}
