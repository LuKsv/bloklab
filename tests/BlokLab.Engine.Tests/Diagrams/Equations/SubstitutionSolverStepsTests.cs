using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Diagrams.Equations;

public sealed class SubstitutionSolverStepsTests
{
    [Fact]
    public void Solve_ErrorSignal_UsesOwnEquationOfEachSignal()
    {
        // Y must come from Y = G1G2E, not from the equation of E turned around: Y = (U − E)/H1.
        Solution solution = SubstitutionSolver.Solve(ParseExample("02"), "U", "E");

        Assert.Equal(["Y = G₁G₂E", "E = U − G₁G₂H₁E"], Formulas(solution.Steps[1]));
    }

    [Fact]
    public void Solve_SignalOnBothSides_IsSolvedBeforeSubstitution()
    {
        Solution solution = SubstitutionSolver.Solve(ParseExample("04"), "U", "Y");

        Assert.Equal(["E₁ = (1/(1 + G₁H₁))U", "E₂ = (G₁/(1 + G₁H₁))U − H₂Y"], Formulas(solution.Steps[1]));
        Assert.Contains("po obu stronach", solution.Steps[1].Body.ToPlainText(), StringComparison.Ordinal);
    }

    [Fact]
    public void Solve_SignalsCancelInOwnEquations_UsesAnotherEquation()
    {
        // S1 = U + S1 + S2 and S2 = S1 + S2: neither signal can be solved from its own equation.
        Diagram diagram = BlokScriptParser.Parse(
            "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> Y\nS1 -> +S1\nS2 -> +S1\nS1 -> S2\nS2 -> +S2");

        AssertMatchesMason(diagram, "0");
    }

    [Fact]
    public void Solve_InputWithoutInfluence_ExplainsZero()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U, Z\nwyjścia: Y\nU -> G1\nZ -> G2 -> Y");

        Solution solution = AssertMatchesMason(diagram, "0");
        Assert.Contains("nie wpływa", Assert.Single(solution.Warnings), StringComparison.Ordinal);
    }

    [Fact]
    public void Solve_SingularSystem_ReturnsExplanation()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> Y\nS1 -> +S1");

        Solution solution = AssertMatchesMason(diagram, "Układ osobliwy");
        Assert.Contains("osobliwy", Assert.Single(solution.Warnings), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Q", "Y")]
    [InlineData("U", "Q")]
    public void Solve_UnknownSignal_Throws(string input, string output) =>
        Assert.Throws<ArgumentException>(() => SubstitutionSolver.Solve(ParseExample("01"), input, output));

    private static string ExamplesPath =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));

    private static Solution AssertMatchesMason(Diagram diagram, string expected)
    {
        Solution solution = SubstitutionSolver.Solve(diagram, "U", "Y");
        Assert.Equal(expected, UnicodeFormatter.Format(solution.Result));
        Assert.Equal(MasonExplainer.Explain(diagram, MasonSolver.Solve(diagram, "U", "Y")).Result, solution.Result);
        return solution;
    }

    private static IEnumerable<string> Formulas(SolutionStep step) => step.Formulas.Select(UnicodeFormatter.Format);

    private static Diagram ParseExample(string number) =>
        BlokScriptParser.Parse(File.ReadAllText(Directory.EnumerateFiles(ExamplesPath, $"{number}-*.blok").Single()));
}
