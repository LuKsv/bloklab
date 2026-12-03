using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Tests.Diagrams.SignalFlow;

public sealed class MasonSolverTests
{
    [Fact]
    public void Solve_Example07_MatchesMasonsFormulaAndKeepsIntermediateTerms()
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        string example = Directory.EnumerateFiles(examples, "07-*.blok").Single();
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(example));

        MasonResult result = MasonSolver.Solve(diagram, "U", "Y");

        Polynomial g1g2g3 = MonomialPolynomial("G1", "G2", "G3");
        Polynomial expectedDenominator = Polynomial.One
            + MonomialPolynomial("G1", "G2", "G3")
            - MonomialPolynomial("G1", "G2", "H1")
            + MonomialPolynomial("G2", "G3", "H2");
        RationalFunction expected = new(g1g2g3, expectedDenominator);

        Assert.Equal(expected, result.Result);
        Assert.Single(result.Paths);
        Assert.Equal(3, result.Loops.Length);
        Assert.Empty(result.NonTouching);
        Assert.Equal(Polynomial.One, Assert.Single(result.DeltaK).Polynomial);
        Assert.Equal(expectedDenominator, result.Delta.Polynomial);
    }

    [Fact]
    public void Solve_Example10_SumsParallelForwardPaths()
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        string example = Directory.EnumerateFiles(examples, "10-*.blok").Single();
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(example));

        MasonResult result = MasonSolver.Solve(diagram, "U", "Y");

        Polynomial numerator = MonomialPolynomial("G1", "G2") + Polynomial.Of(new Symbol("G3"));
        Polynomial denominator = Polynomial.One + MonomialPolynomial("G1", "G2", "H1");
        Assert.Equal(new RationalFunction(numerator, denominator), result.Result);
        Assert.Equal(2, result.Paths.Length);
    }

    [Theory]
    [InlineData("06-*", 2)]
    [InlineData("14-*", 4)]
    public void SolveAll_Examples_ReturnEveryInputOutputPair(string pattern, int expectedCount)
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        string example = Directory.EnumerateFiles(examples, pattern + ".blok").Single();
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(example));

        ImmutableArray<MasonResult> results = MasonSolver.SolveAll(diagram);

        Assert.Equal(expectedCount, results.Length);
        Assert.All(results, result => Assert.NotNull(result.Result));
        Assert.All(results, result => Assert.Null(result.Message));
        Assert.Equal(
            diagram.Elements.OfType<InputElement>().SelectMany(input => diagram.Elements.OfType<OutputElement>()
                .Select(output => (input.Name, output.Name))),
            results.Select(result => (result.InputName, result.OutputName)));
        foreach (DiagramExpectation expectation in diagram.Expectations)
        {
            ParseResult expected = ExprParser.Parse(expectation.Expression);
            Assert.True(expected.IsSuccess, expectation.Expression);
            MasonResult actual = Assert.Single(results, result =>
                result.InputName == expectation.InputName && result.OutputName == expectation.OutputName);
            Assert.Equal(expected.Value.ToRationalFunction(), actual.Result);
        }
    }

    [Fact]
    public void Solve_NoPath_ReturnsZeroAndExplanation()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U, Z\nwyjścia: Y\nZ -> Y");

        MasonResult result = MasonSolver.Solve(diagram, "U", "Y");

        Assert.Empty(result.Paths);
        Assert.Equal(RationalFunction.Zero, result.Result);
        Assert.Contains("Brak drogi", result.Message);
        Assert.False(result.IsSingular);
    }

    [Fact]
    public void Solve_DirectInputToOutput_ReturnsUnitTransfer()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> Y");

        MasonResult result = MasonSolver.Solve(diagram, "U", "Y");

        Assert.Equal(RationalFunction.One, result.Result);
        Assert.Single(result.Paths);
        Assert.Equal(Monomial.One, Assert.Single(result.Paths).Gain);
    }

    [Fact]
    public void Solve_BlocklessPositiveFeedback_ReturnsSingularSystemMessage()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nsumatory: S1, S2\nU -> +S1 -> S2 -> Y\nS2 -> +S1");

        MasonResult result = MasonSolver.Solve(diagram, "U", "Y");

        Assert.True(result.IsSingular);
        Assert.Null(result.Result);
        Assert.Contains("osobliwy", result.Message);
        Assert.Equal(Polynomial.Zero, result.Delta.Polynomial);
        Assert.All(result.Loops, loop => Assert.True(loop.Gain.IsOne));
    }

    [Theory]
    [InlineData("09-*")]
    [InlineData("12-*")]
    [InlineData("13-*")]
    public void Solve_ValuedExamples_MatchesEverySymbolicAndNumericExpectation(string pattern)
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        string example = Directory.EnumerateFiles(examples, pattern + ".blok").Single();
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(example));

        ImmutableArray<MasonResult> results = MasonSolver.SolveAll(diagram);

        foreach (DiagramExpectation expectation in diagram.Expectations)
        {
            ParseResult expected = ExprParser.Parse(expectation.Expression);
            Assert.True(expected.IsSuccess, expectation.Expression);
            MasonResult actual = Assert.Single(results, result =>
                result.InputName == expectation.InputName && result.OutputName == expectation.OutputName);
            RationalFunction? actualTransfer = expectation.Mode == DiagramExpectationMode.Numeric
                ? actual.ValueSubstitutedResult
                : actual.Result;
            Assert.Equal(expected.Value.ToRationalFunction(), actualTransfer);
        }
    }

    [Fact]
    public void Solve_LeavesUnassignedBlockAndParameterSymbolsInSubstitutedResult()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\nG1 = K/(s+1)");

        MasonResult result = MasonSolver.Solve(diagram, "U", "Y");

        Assert.Equal(RationalFunction.Of(new Symbol("G1")), result.Result);
        Assert.Equal(
            ExprParser.Parse("K/(s+1)").Value!.ToRationalFunction(),
            result.ValueSubstitutedResult);
    }

    private static Polynomial MonomialPolynomial(params string[] symbols) => Polynomial.FromTerms(
        [(Monomial.FromFactors(symbols.Select(name => (new Symbol(name), 1))), BigRational.One)]);
}
