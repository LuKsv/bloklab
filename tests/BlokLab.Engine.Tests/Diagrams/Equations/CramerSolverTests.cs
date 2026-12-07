using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Tests.Diagrams.Equations;

public sealed class CramerSolverTests
{
    public static TheoryData<string, int> ExampleExpectations
    {
        get
        {
            TheoryData<string, int> data = new();
            foreach (string path in Directory.EnumerateFiles(GetExamplesDirectory(), "*.blok").Order(StringComparer.Ordinal))
            {
                Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(path));
                for (int index = 0; index < diagram.Expectations.Length; index++)
                {
                    data.Add(Path.GetFileName(path), index);
                }
            }

            return data;
        }
    }

    [Fact]
    public void Solve_Example01_MatchesExpectedTransfer()
    {
        Diagram diagram = ParseExample("01-*");

        RationalFunction? transfer = CramerSolver.Solve(diagram, "U", "Y");

        Assert.Equal(ExprParser.Parse("G1/(1+G1*H1)").Value!.ToRationalFunction(), transfer);
    }

    [Fact]
    public void Solve_MatchesMason_ForAllInputOutputPairsInExamples()
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        foreach (string path in Directory.EnumerateFiles(examples, "*.blok").Order(StringComparer.Ordinal))
        {
            Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(path));
            foreach (MasonResult mason in MasonSolver.SolveAll(diagram))
            {
                RationalFunction? transfer = CramerSolver.Solve(diagram, mason.InputName, mason.OutputName);
                Assert.Equal(mason.Result, transfer);
            }
        }
    }

    [Fact]
    public void ExampleExpectations_ContainsAll27Cases() => Assert.Equal(27, ExampleExpectations.Count);

    [Theory]
    [MemberData(nameof(ExampleExpectations))]
    public void Solve_ExampleExpectation_MatchesCramer(string fileName, int expectationIndex)
    {
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(Path.Combine(GetExamplesDirectory(), fileName)));
        DiagramExpectation expectation = diagram.Expectations[expectationIndex];
        ParseResult parsedExpected = ExprParser.Parse(expectation.Expression);
        Assert.True(parsedExpected.IsSuccess, $"{fileName}, oczekiwanie {expectationIndex + 1}: {expectation.Expression}");

        RationalFunction? actual = CramerSolver.Solve(diagram, expectation.InputName, expectation.OutputName);
        if (expectation.Mode == DiagramExpectationMode.Numeric && actual is not null)
        {
            actual = MasonValueSubstitutor.Substitute(actual, diagram);
        }

        Assert.Equal(parsedExpected.Value!.ToRationalFunction(), actual);
    }

    [Fact]
    public void Solve_UnknownOutput_Throws()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y");

        Assert.Throws<ArgumentException>(() => CramerSolver.Solve(diagram, "U", "Q"));
    }

    private static Diagram ParseExample(string pattern)
    {
        string example = Directory.EnumerateFiles(GetExamplesDirectory(), pattern + ".blok").Single();
        return BlokScriptParser.Parse(File.ReadAllText(example));
    }

    private static string GetExamplesDirectory() =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
}
