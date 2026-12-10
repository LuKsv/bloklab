using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Tests.Diagrams.SignalFlow;

public sealed class MasonExampleExpectationTests
{
    public static TheoryData<string, int> ExampleExpectations
    {
        get
        {
            TheoryData<string, int> data = new();
            string examples = GetExamplesDirectory();

            foreach (string path in Directory.EnumerateFiles(examples, "*.blok").Order(StringComparer.Ordinal))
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
    public void ExampleExpectations_ContainsAll44Cases() => Assert.Equal(44, ExampleExpectations.Count);

    [Theory]
    [MemberData(nameof(ExampleExpectations))]
    public void Solve_ExampleExpectation_MatchesMason(string fileName, int expectationIndex)
    {
        string path = Path.Combine(GetExamplesDirectory(), fileName);
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(path));
        DiagramExpectation expectation = diagram.Expectations[expectationIndex];
        ParseResult parsedExpected = ExprParser.Parse(expectation.Expression);
        Assert.True(parsedExpected.IsSuccess, $"{fileName}, oczekiwanie {expectationIndex + 1}: {expectation.Expression}");

        MasonResult result = MasonSolver.Solve(diagram, expectation.InputName, expectation.OutputName);
        RationalFunction? actual = expectation.Mode == DiagramExpectationMode.Numeric
            ? result.ValueSubstitutedResult
            : result.Result;

        Assert.Equal(parsedExpected.Value!.ToRationalFunction(), actual);
    }

    private static string GetExamplesDirectory() =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
}
