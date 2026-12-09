using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Cli.Tests;

public sealed class SolveCommandTests
{
    [Fact]
    public void Solve_Example07_MatchesExpectation()
    {
        CliRun run = CliRun.Of("solve", CliRun.Example("07"), "--format", "text");

        Assert.Equal(0, run.ExitCode);
        Assert.Equal(Expected("07", 0), ParseResultLine(run.Output, "Y/U"));
    }

    [Theory]
    [InlineData("mason")]
    [InlineData("rownania")]
    [InlineData("cramer")]
    [InlineData("przeksztalcenia")]
    public void Solve_TextFormat_ParsesBackToEveryExpectationOfEveryExample(string method)
    {
        foreach (string path in Directory.EnumerateFiles(CliRun.ExamplesDirectory, "*.blok").Order(StringComparer.Ordinal))
        {
            Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(path));
            foreach (DiagramExpectation expectation in diagram.Expectations)
            {
                string pair = $"{expectation.OutputName}/{expectation.InputName}";
                CliRun run = CliRun.Of("solve", path, "--para", pair, "--format=text", "--metoda", method);
                Assert.True(run.ExitCode == 0, $"{Path.GetFileName(path)} ({method}): {run.Error}");

                string[] lines = ResultLines(run.Output, pair);
                RationalFunction actual = Parse(expectation.Mode == DiagramExpectationMode.Numeric ? lines[^1] : lines[0]);
                Assert.True(Parse(expectation.Expression) == actual, $"{Path.GetFileName(path)} {pair} ({method}): {run.Output}");
            }
        }
    }

    [Fact]
    public void Solve_Example06_AllThreeMethodsGiveTheSameResult()
    {
        string[] outputs = [.. new[] { "mason", "rownania", "cramer", "przeksztalcenia" }
            .Select(method => CliRun.Of("solve", CliRun.Example("06"), "--metoda", method, "--format", "text"))
            .Select(run => run.ExitCode == 0 ? run.Output : run.Error)];

        Assert.Equal(Parse("G1*G2/(1 + G1*G2*H1)"), ParseResultLine(outputs[0], "Y/U"));
        Assert.Equal(Parse("G2/(1 + G1*G2*H1)"), ParseResultLine(outputs[0], "Y/Z"));
        Assert.All(outputs, output => Assert.Equal(outputs[0], output));
    }

    [Theory]
    [InlineData("mason", "Wzór Masona")]
    [InlineData("rownania", "Metoda podstawiania")]
    [InlineData("cramer", "Wzory Cramera")]
    [InlineData("przeksztalcenia", "Przekształcenia schematu")]
    public void Solve_DetailsWithMethod_DescribesSelectedMethod(string method, string description)
    {
        CliRun run = CliRun.Of("solve", CliRun.Example("06"), "--para", "Y/U", "--metoda", method, "--szczegoly");

        Assert.Equal(0, run.ExitCode);
        Assert.Contains($"Metoda: {description}", run.Output);
    }

    [Theory]
    [InlineData("mason")]
    [InlineData("rownania")]
    [InlineData("cramer")]
    [InlineData("przeksztalcenia")]
    public void Solve_WithValues_PrintsSymbolicAndSubstitutedResult(string method)
    {
        CliRun run = CliRun.Of("solve", CliRun.Example("09"), "--format", "text", "--metoda", method);

        string[] lines = ResultLines(run.Output, "Y/U");
        Assert.Equal(2, lines.Length);
        Assert.Equal(Parse("G1*G2/(1 + G1*G2)"), Parse(lines[0]));
        Assert.Equal(Parse("2/(s^2 + s + 2)"), Parse(lines[1]));
        Assert.Contains("po podstawieniu wartości", run.Output);
    }

    [Fact]
    public void Solve_WithoutPair_SolvesEveryInputOutputPair()
    {
        CliRun run = CliRun.Of("solve", CliRun.Example("06"));

        Assert.Equal(0, run.ExitCode);
        Assert.Contains("Y/U = ", run.Output);
        Assert.Contains("Y/Z = ", run.Output);
    }

    [Fact]
    public void Solve_LatexAndUnicodeFormats_UseTheirNotation()
    {
        Assert.Contains(@"\frac{G_{1}}", CliRun.Of("solve", CliRun.Example("01"), "--format", "latex").Output);
        Assert.Contains("G₁/(1 + G₁H₁)", CliRun.Of("solve", CliRun.Example("01")).Output);
    }

    [Fact]
    public void Solve_Details_DescribesMasonMethodBeforeResult()
    {
        CliRun run = CliRun.Of("solve", CliRun.Example("01"), "--szczegoly");

        Assert.Equal(0, run.ExitCode);
        Assert.Contains("Metoda: Wzór Masona", run.Output);
        Assert.Contains("Wyznacznik Δ", run.Output);
        Assert.True(run.Output.IndexOf("Pętle", StringComparison.Ordinal) < run.Output.LastIndexOf("Y/U = ", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("--para", "Q/U", "Q nie jest wyjściem schematu")]
    [InlineData("--para", "Y/Q", "Q nie jest wejściem schematu")]
    [InlineData("--para", "YU", "WYJŚCIE/WEJŚCIE")]
    [InlineData("--format", "pdf", "Nieznany format „pdf”")]
    [InlineData("--szybko", null, "Nieznana opcja „--szybko”")]
    [InlineData("--metoda", "zgadywanie", "Nieznana metoda „zgadywanie”")]
    public void Solve_InvalidOptions_ExplainAndReturnOne(string option, string? value, string message)
    {
        string[] args = value is null ? ["solve", CliRun.Example("01"), option] : ["solve", CliRun.Example("01"), option, value];

        CliRun run = CliRun.Of(args);

        Assert.Equal(1, run.ExitCode);
        Assert.Contains(message, run.Error);
    }

    [Fact]
    public void Solve_FileWithErrors_ListsThemAndReturnsOne()
    {
        CliRun run = CliRun.Of("solve", CheckCommandTests.WriteTemp("wejścia: U\nwyjścia: Y\nU -> -G1 -> Y\n"));

        Assert.Equal(1, run.ExitCode);
        Assert.Contains("Linia 3", run.Error);
    }

    private static RationalFunction Expected(string example, int index) =>
        Parse(BlokScriptParser.Parse(File.ReadAllText(CliRun.Example(example))).Expectations[index].Expression);

    private static RationalFunction ParseResultLine(string output, string pair) => Parse(ResultLines(output, pair)[0]);

    private static string[] ResultLines(string output, string pair) =>
        [.. output.Split('\n')
            .Select(line => line.TrimEnd('\r'))
            .Where(line => line.StartsWith($"{pair} = ", StringComparison.Ordinal))
            .Select(line => line[(pair.Length + 3)..].Replace("(po podstawieniu wartości)", "", StringComparison.Ordinal).Trim())];

    private static RationalFunction Parse(string text)
    {
        ParseResult result = ExprParser.Parse(text);
        Assert.True(result.IsSuccess, text);
        return result.Value!.ToRationalFunction();
    }
}
