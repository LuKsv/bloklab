using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Tests.Diagrams.SignalFlow;

public sealed class LoopDeterminantCalculatorTests
{
    [Fact]
    public void Calculate_Example04_ReturnsExpectedPolynomialAndSignedDisplayTerms()
    {
        (SignalFlowGraph graph, _, _) = BuildExample("04-*");
        ImmutableArray<SignalFlowLoop> loops = LoopFinder.Find(graph);

        LoopDeterminant determinant = LoopDeterminantCalculator.Calculate(loops);

        Polynomial g1h1 = MonomialPolynomial("G1", "H1");
        Polynomial g2h2 = MonomialPolynomial("G2", "H2");
        Polynomial g1g2h1h2 = MonomialPolynomial("G1", "G2", "H1", "H2");
        Assert.Equal(Polynomial.One + g1h1 + g2h2 + g1g2h1h2, determinant.Polynomial);
        Assert.Equal([0, 1, 1, 2], determinant.Terms.Select(term => term.LoopCount));
        Assert.Equal([Sign.Plus, Sign.Plus, Sign.Plus, Sign.Plus], determinant.Terms.Select(term => term.Sign));
        Assert.Equal(4, determinant.Terms.Length);
    }

    [Fact]
    public void CalculateForPaths_Example15_ExcludesLoopsThatTouchEachPath()
    {
        (SignalFlowGraph graph, InputElement input, OutputElement output) = BuildExample("15-*");
        ImmutableArray<ForwardPath> paths = ForwardPathFinder.Find(graph, input.Id, $"sink:{output.Id}");
        ImmutableArray<SignalFlowLoop> loops = LoopFinder.Find(graph);

        ImmutableArray<LoopDeterminant> cofactors = LoopDeterminantCalculator.CalculateForPaths(loops, paths);

        Assert.Equal(2, cofactors.Length);
        Assert.Equal(Polynomial.One, cofactors[0].Polynomial);
        Assert.Equal(Polynomial.One + MonomialPolynomial("G2", "H1"), cofactors[1].Polynomial);
        Assert.Equal([0], cofactors[0].Terms.Select(term => term.LoopCount));
        Assert.Equal([0, 1], cofactors[1].Terms.Select(term => term.LoopCount));
        Assert.Equal(Sign.Plus, cofactors[1].Terms[1].Sign);
    }

    [Fact]
    public void Calculate_CancellationKeepsDisplayTermsAndSimplifiesPolynomial()
    {
        SignalFlowLoop positive = MakeLoop("loop1", "x", "G1", Sign.Plus);
        SignalFlowLoop negative = MakeLoop("loop2", "x", "G1", Sign.Minus);

        LoopDeterminant determinant = LoopDeterminantCalculator.Calculate([positive, negative]);

        Assert.Equal(Polynomial.One, determinant.Polynomial);
        Assert.Equal(3, determinant.Terms.Length);
        Assert.Equal([Sign.Plus, Sign.Minus, Sign.Plus], determinant.Terms.Select(term => term.Sign));
    }

    private static (SignalFlowGraph Graph, InputElement Input, OutputElement Output) BuildExample(string pattern)
    {
        string examples = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        string example = Directory.EnumerateFiles(examples, pattern + ".blok").Single();
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(example));
        InputElement input = Assert.IsType<InputElement>(diagram.FindByName("U"));
        OutputElement output = Assert.IsType<OutputElement>(diagram.FindByName("Y"));
        return (DiagramToGraph.Build(diagram, input.Name, output.Name), input, output);
    }

    private static Polynomial MonomialPolynomial(params string[] symbols) => Polynomial.FromTerms(
        [(Monomial.FromFactors(symbols.Select(name => (new Symbol(name), 1))), BigRational.One)]);

    private static SignalFlowLoop MakeLoop(string id, string nodeId, string symbol, Sign sign) => new(
        [nodeId],
        [new SignalFlowBranch(id, nodeId, nodeId, Monomial.Of(new Symbol(symbol)))],
        Monomial.Of(new Symbol(symbol)),
        sign);
}
