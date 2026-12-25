using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Theory;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace.Theory;

/// <summary>The introduction „Wstęp teoretyczny” fitted to the solution (LTR-029).</summary>
public sealed class TheoryIntroBuilderTests
{
    private static Solution Task1()
    {
        Assert.True(ResidueInverse.TryExplain(BlockValues.Parse("2/(s^2*(3*s+1))"), out Solution? solution, out string? message), message);
        return solution;
    }

    private static Solution Equation(string text)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out var error), error?.Message);
        Assert.True(OdeSolver.TrySolve(task.Equation, task.ConditionsOrZero(), out OdeSolution? solution, out string? message), message);
        return solution.Solution;
    }

    private static Solution Task6() => Equation("y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0");

    private static string[] Formulas(SolutionStep step) => [.. step.Formulas.Select(UnicodeFormatter.Format)];

    [Fact]
    public void Task1_HasTheDoubleAndTheSimplePole_AndNoCompletingTheSquare()
    {
        SolutionStep intro = TheoryIntroBuilder.Intro(Task1());
        string[] formulas = Formulas(intro);

        Assert.Equal(StepKind.Theory, intro.Kind);
        Assert.Contains(formulas, f => f.Contains("1/(n − 1)!", StringComparison.Ordinal));
        Assert.Contains(formulas, f => f.Contains("lim_(s→sₖ) (s − sₖ)·F(s)·e^(st)", StringComparison.Ordinal));
        Assert.DoesNotContain(formulas, f => f.Contains("(s + p/2)²", StringComparison.Ordinal));
        Assert.DoesNotContain(formulas, f => f.Contains("ℒ[f″(t)]", StringComparison.Ordinal));
        Assert.Contains(formulas, f => f.StartsWith("W10", StringComparison.Ordinal));
        Assert.Contains(formulas, f => f.Contains("∫₀⁻^∞ f(t)·e^(−st) dt", StringComparison.Ordinal));
    }

    [Fact]
    public void Task6_HasTheSecondDerivative_CompletingTheSquare_AndT9T10()
    {
        string[] formulas = Formulas(TheoryIntroBuilder.Intro(Task6()));

        Assert.Contains(formulas, f => f.Contains("ℒ[f″(t)] = s²F(s) − s·f(0⁺) − f′(0⁺)", StringComparison.Ordinal));
        Assert.Contains(formulas, f => f.Contains("(s + p/2)²", StringComparison.Ordinal));
        Assert.Contains(formulas, f => f.StartsWith("T9:", StringComparison.Ordinal));
        Assert.Contains(formulas, f => f.StartsWith("T10:", StringComparison.Ordinal));
        Assert.Contains(formulas, f => f.StartsWith("W2", StringComparison.Ordinal));
        Assert.DoesNotContain(formulas, f => f.Contains("1/(n − 1)!", StringComparison.Ordinal));
    }

    [Fact]
    public void AFirstOrderEquation_HasOnlyTheFirstDerivative()
    {
        string[] formulas = Formulas(TheoryIntroBuilder.Intro(Equation("½(z' + z) = e^(-t), z(0+) = 2")));

        Assert.Contains(formulas, f => f.Contains("ℒ[f′(t)] = sF(s) − f(0⁺)", StringComparison.Ordinal));
        Assert.DoesNotContain(formulas, f => f.Contains("ℒ[f″(t)]", StringComparison.Ordinal));
        Assert.Contains(formulas, f => f.StartsWith("T5:", StringComparison.Ordinal));
        Assert.Contains(formulas, f => f.StartsWith("T6:", StringComparison.Ordinal));
    }

    [Fact]
    public void TheLevels_DifferInLength()
    {
        Solution task = Task6();
        int Length(TheoryLevel level) => SolutionTextWriter.Write(TheoryIntroBuilder.Build(task, level)).Length;

        Assert.True(Length(TheoryLevel.Formulas) < Length(TheoryLevel.Explained));
        Assert.True(Length(TheoryLevel.Explained) < Length(TheoryLevel.Derivations));
        Assert.True(SolutionTextWriter.Write(TheoryIntroBuilder.Build(task, TheoryLevel.Explained, full: true)).Length > Length(TheoryLevel.Derivations));
    }

    [Fact]
    public void TheDefaultLevel_ExplainsTheChapters()
    {
        string body = TheoryIntroBuilder.Intro(Task6()).Body.ToPlainText();

        Assert.Contains("Transformata pochodnej", body, StringComparison.Ordinal);
        Assert.Contains("przez części", body, StringComparison.Ordinal);
    }

    [Fact]
    public void TheIntroduction_IsTheFirstBlock_InEveryFormat()
    {
        Solution built = TheoryIntroBuilder.Build(Task1());

        Assert.Equal(StepKind.Theory, built.Steps[0].Kind);
        Assert.Equal(Task1().Steps.Length + 1, built.Steps.Length);
        Assert.Contains("Wstęp teoretyczny", SolutionTextWriter.Write(built), StringComparison.Ordinal);
        Assert.Contains("Wstęp teoretyczny", SolutionMarkdownWriter.Write(built), StringComparison.Ordinal);
        Assert.Contains("Wstęp teoretyczny", SolutionLatexWriter.Write(built), StringComparison.Ordinal);
        Assert.Single(TheoryIntroBuilder.Build(built).Steps, step => step.Kind == StepKind.Theory);
    }

    [Fact]
    public void TheFullIntroduction_TakesTheWholeCompendium()
    {
        SolutionStep full = TheoryIntroBuilder.Intro(Task1(), TheoryLevel.Formulas, full: true);

        Assert.Equal(LaplaceTheory.Sections.Sum(section => section.Formulas.Length), full.Formulas.Length);
    }
}
