using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

public class ReductionLegendTests
{
    private static RationalFunction Atom(string name) => RationalFunction.Of(new Symbol(name));

    [Fact]
    public void Threshold_ShortProductIsInlineLongFractionIsNot()
    {
        Assert.False(ReductionLegend.IsLong(Atom("G1") * Atom("G2")));
        Assert.True(ReductionLegend.IsLong(Atom("G1") * Atom("G2") * Atom("G3") / (RationalFunction.One + (Atom("G1") * Atom("G2") * Atom("G3") * Atom("H1")))));
    }

    [Fact]
    public void ShortReplacementBlock_CarriesItsExpression_LongOnesGoToTheLegend()
    {
        Diagram diagram = BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> G3 -> Y\n");
        ReductionState state = ReductionState.Start(diagram);
        SeriesRule rule = new();
        ReductionStep step = rule.Apply(state, rule.FindMatches(state).First());

        (Diagram shown, var legend) = ReductionLegend.Of(step.After);

        BlockElement created = shown.Elements.OfType<BlockElement>().Single(b => b.Name == "G_z1");
        Assert.Equal("G1*G2", created.Value);
        Assert.Empty(legend);
    }

    [Fact]
    public void Example15_EveryReplacementBlockIsEitherInlineOrInTheLegend()
    {
        string dir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples"));
        Diagram diagram = BlokScriptParser.Parse(File.ReadAllText(Directory.EnumerateFiles(dir, "15-*.blok").Single()));
        var pair = diagram.Expectations[0];

        Solution solution = ReductionSolution.Build(diagram, pair.InputName, pair.OutputName, new ReductionOptions { ExactCheck = true });

        foreach (SolutionStep step in solution.Steps)
        {
            Diagram shown = (Diagram)step.Snapshot!;
            BlockElement[] replacements = [.. shown.Elements.OfType<BlockElement>().Where(b => b.Name.Contains("_z", StringComparison.Ordinal))];
            Assert.Equal(replacements.Count(b => b.Value is null), step.Legend.Length);
        }
    }
}
