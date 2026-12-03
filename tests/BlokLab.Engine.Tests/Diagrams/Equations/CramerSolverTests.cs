using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Tests.Diagrams.Equations;

public sealed class CramerSolverTests
{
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
    public void Solve_MatchesSymbolicAndNumericExpectationsInExamples()
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        foreach (string path in Directory.EnumerateFiles(examples, "*.blok").Order(StringComparer.Ordinal))
        {
            Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(path));
            foreach (DiagramExpectation expectation in diagram.Expectations)
            {
                RationalFunction? actual = CramerSolver.Solve(diagram, expectation.InputName, expectation.OutputName);
                if (expectation.Mode == DiagramExpectationMode.Numeric && actual is not null)
                {
                    actual = MasonValueSubstitutor.Substitute(actual, diagram);
                }

                RationalFunction expected = ExprParser.Parse(expectation.Expression).Value!.ToRationalFunction();
                Assert.Equal(expected, actual);
            }
        }
    }

    [Fact]
    public void Solve_UnknownOutput_Throws()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y");

        Assert.Throws<ArgumentException>(() => CramerSolver.Solve(diagram, "U", "Q"));
    }

    private static Diagram ParseExample(string pattern)
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        string example = Directory.EnumerateFiles(examples, pattern + ".blok").Single();
        return BlokScriptParser.Parse(File.ReadAllText(example));
    }
}
