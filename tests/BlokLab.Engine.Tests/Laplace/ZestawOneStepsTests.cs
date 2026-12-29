using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// The set 1 of the user as a model (LWZ-002): the results are checked by <see cref="LaplaceExampleFilesTests"/> from the lines
/// „oczekiwane” of <c>examples/laplace/zestaw-1.zad</c> (docs/STYL.md §4); here the steps are compared with the user's
/// solutions: the list of poles (tasks 1–2), the lines „rozpiszemy każdy element”, X(s) and the parts (tasks 3–6).
/// </summary>
public sealed class ZestawOneStepsTests
{
    private static readonly Lazy<IReadOnlyList<FileTask>> File1 = new(() =>
    {
        Assert.True(TaskFileFormat.TryRead(File.ReadAllText(RepositoryFiles.PathOf("examples/laplace/zestaw-1.zad")), out TaskFile? file, out var error), error?.Message);
        return [.. file.Tasks.Take(6)];
    });

    private static Solution Solve(int number)
    {
        SolvedSetTask solved = SetTaskSolver.Solve(File1.Value[number - 1].Task);
        Assert.True(solved.Solution is not null, solved.Error);
        return solved.Solution;
    }

    private static string Text(RichText text) =>
        string.Concat(text.Segments.Select(segment => segment is RichText.MathSegment math ? UnicodeFormatter.Format(math.Node) : (segment as RichText.TextSegment)?.Text));

    private static SolutionStep Step(Solution solution, string title) =>
        Assert.Single(solution.Steps, step => step.Title == title);

    private static string[] Formulas(SolutionStep step) => [.. step.Formulas.Select(UnicodeFormatter.Format)];

    [Fact]
    public void TheFile_HasTheResultsOfStyleSection4_UnderEveryTask()
    {
        Assert.All(File1.Value, task => Assert.Single(task.Expected));
        Assert.Equal("f(t) = 2t - 6 + 6e^(-t/3)", File1.Value[0].Expected[0]);
        Assert.Equal("v(t) = 2e^(-2t)·(1 + 4t)", File1.Value[4].Expected[0]);
    }

    [Theory]
    [InlineData(1, "s₁ = 0, n₁ = 2; s₂ = −1/3, n₂ = 1", "stała 2/3")]
    [InlineData(2, "s₁ = 3, n₁ = 2; s₂ = −2, n₂ = 1", "stała 2 ")]
    public void TheOriginals_ListThePoles_AsTheUser(int number, string poles, string constant)
    {
        string text = Text(Step(Solve(number), "Metoda residuów: bieguny").Body);

        Assert.Contains("Zastosujemy metodę residuów: " + poles, text, StringComparison.Ordinal);
        Assert.Contains(constant, text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(3, "ℒ{dz/dt} = sZ(s) − z(0⁺) = sZ(s) − 2", "ℒ{e^(−t)} = 1/(s + 1)   (T5)")]
    [InlineData(4, "ℒ{x′(t)} = sX(s) − x(0⁺) = sX(s) − 1", "ℒ{4} = 4/s   (T2)")]
    [InlineData(5, "ℒ{v″(t)} = s²V(s) − sv(0⁺) − v′(0⁺) = s²V(s) − 2s − 4", "ℒ{v′(t)} = sV(s) − v(0⁺) = sV(s) − 2")]
    [InlineData(6, "ℒ{y″(t)} = s²Y(s) − sy(0⁺) − y′(0⁺) = s²Y(s) − s", "ℒ{y′(t)} = sY(s) − y(0⁺) = sY(s) − 1")]
    public void TheEquations_TransformEveryElement_InItsOwnLine(int number, string derivative, string other)
    {
        string[] lines = Formulas(Step(Solve(number), "Rozpiszemy każdy element po kolei"));

        Assert.Contains(derivative, lines);
        Assert.Contains(other, lines);
    }

    [Theory]
    [InlineData(3, "Z", "Z(s)(s + 1) = 2/(s + 1) + 2", "Z(s) = (2(s + 1) + 2)/(s + 1)² = 2/(s + 1) + 2/(s + 1)²")]
    [InlineData(4, "X", "X(s)(3s + 1) = 4/s − 1/(s + 1) + 3", "X₁(s) = 4/s − 4/(s + 1/3)")]
    [InlineData(5, "V", "V(s)(s² + 4s + 4) = 2s + 12", "V(s) = (2(s + 2) + 8)/(s + 2)² = 2/(s + 2) + 8/(s + 2)²")]
    [InlineData(6, "Y", "Y(s)(s² + 4s + 13) = s + 4", "(s + 4)/(s² + 4s + 13) = (s + 2)/((s + 2)² + 3²) + (2/3)(3/((s + 2)² + 3²))")]
    public void TheEquations_FactorOutTheTransform_AndSplitItIntoParts(int number, string transform, string factored, string parts)
    {
        Solution solution = Solve(number);

        Assert.Contains(factored, Formulas(Step(solution, $"Wyznaczamy {transform}(s)")));
        Assert.Contains(parts, Formulas(Step(solution, $"{transform}(s) jako suma prostych części")));
    }
}
