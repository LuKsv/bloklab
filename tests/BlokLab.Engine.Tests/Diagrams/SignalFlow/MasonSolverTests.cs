using BlokLab.Algebra;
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

    private static Polynomial MonomialPolynomial(params string[] symbols) => Polynomial.FromTerms(
        [(Monomial.FromFactors(symbols.Select(name => (new Symbol(name), 1))), BigRational.One)]);
}
