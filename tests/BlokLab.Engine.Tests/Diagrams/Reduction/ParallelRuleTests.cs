using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

public class ParallelRuleTests
{
    private static readonly ParallelRule Rule = new();

    private static ReductionState Start(string script) => ReductionState.Start(BlokScriptParser.Parse(script));

    private static ReductionStep ApplyFirst(ReductionState state) => Rule.Apply(state, Rule.FindMatches(state).First());

    private static RationalFunction Atom(string name) => RationalFunction.Of(new Symbol(name));

    private static void AssertSameTransfers(ReductionStep step)
    {
        foreach (InputElement input in step.Before.Diagram.Elements.OfType<InputElement>())
        {
            foreach (OutputElement output in step.Before.Diagram.Elements.OfType<OutputElement>())
            {
                RationalFunction? before = step.Before.TransferFunction(input.Name, output.Name);
                Assert.Equal(before, step.After.TransferFunction(input.Name, output.Name));
            }
        }
    }

    private static string Block(string a, string b, string sign = "") =>
        $"wejścia: U\nwyjścia: Y\nU -> P1\nP1 -> {a} -> {sign}S1\nP1 -> {b} -> S1\nS1 -> Y\n";

    [Fact]
    public void TwoBlocks_PlusPlus_BecomeTheirSum_AndTheJunctionAndNodeDisappear()
    {
        ReductionStep step = ApplyFirst(Start(Block("A", "B")));

        BlockElement merged = Assert.Single(step.After.Diagram.Elements.OfType<BlockElement>());
        Assert.Equal("G_z1", merged.Name);
        Assert.Equal(Atom("A") + Atom("B"), step.After.TransferOf(merged.Id));
        Assert.Empty(step.After.Diagram.Elements.OfType<SumElement>()); // one + input left, tidied away
        Assert.Empty(step.After.Diagram.Elements.OfType<BranchElement>());
        Assert.Equal(Atom("A") + Atom("B"), step.After.TransferFunction("U", "Y"));
        Assert.Equal("parallel", step.RuleId);
        Assert.Equal("G_z1 = A + B", TextFormatter.Format(step.Formulas[1]));
        AssertSameTransfers(step);
    }

    [Fact]
    public void Signs_AreInsideTheNewBlock_AndItEntersWithPlus()
    {
        ReductionStep step = ApplyFirst(Start(Block("A", "B", "-")));

        BlockElement merged = Assert.Single(step.After.Diagram.Elements.OfType<BlockElement>());
        Assert.Equal(Atom("B") - Atom("A"), step.After.TransferOf(merged.Id));
        Assert.Equal("G_z1 = -A + B", TextFormatter.Format(step.Formulas[1]));
        AssertSameTransfers(step);
    }

    [Fact]
    public void ThreeBranches_AreMergedAtOnce()
    {
        ReductionState state = Start("wejścia: U\nwyjścia: Y\nU -> P1\nP1 -> A -> S1\nP1 -> B -> S1\nP1 -> C -> -S1\nS1 -> Y\n");

        ReductionStep step = ApplyFirst(state);

        BlockElement merged = Assert.Single(step.After.Diagram.Elements.OfType<BlockElement>());
        Assert.Equal(Atom("A") + Atom("B") - Atom("C"), step.After.TransferOf(merged.Id));
        Assert.Equal(3, step.Highlights.Removed.Count(id => state.Diagram.Elements.First(e => e.Id == id) is BlockElement)); // and the junction and node the tidying took away
        AssertSameTransfers(step);
    }

    [Fact]
    public void BranchWithoutBlock_HasGainOne()
    {
        ReductionState state = Start("wejścia: U\nwyjścia: Y\nU -> P1\nP1 -> S1\nP1 -> B -> S1\nS1 -> Y\n");

        ReductionStep step = ApplyFirst(state);

        BlockElement merged = Assert.Single(step.After.Diagram.Elements.OfType<BlockElement>());
        Assert.Equal(RationalFunction.One + Atom("B"), step.After.TransferOf(merged.Id));
        Assert.Equal("G_z1 = 1 + B", TextFormatter.Format(step.Formulas[1]));
        AssertSameTransfers(step);
    }

    [Fact]
    public void JunctionWithOtherInputs_KeepsThemWithTheRightPorts()
    {
        ReductionState state = Start("wejścia: U, Z\nwyjścia: Y\nU -> P1\nP1 -> A -> S1\nZ -> -S1\nP1 -> B -> S1\nS1 -> Y\n");
        Assert.Equal(3, ((SumElement)state.Diagram.FindByName("S1")!).Inputs.Length);

        ReductionStep step = ApplyFirst(state);

        SumElement sum = Assert.Single(step.After.Diagram.Elements.OfType<SumElement>());
        Assert.Equal([Sign.Plus, Sign.Minus], sum.Inputs.Select(i => i.Sign));
        Assert.NotNull(step.After.Diagram.IncomingWire(PortRef.In(sum.Id, 0)));
        Assert.Equal("Z", step.After.Diagram.Elements.First(e => e.Id == step.After.Diagram.IncomingWire(PortRef.In(sum.Id, 1))!.From.ElementId).Name);
        Assert.Contains(sum.Id, step.Highlights.Changed);
        AssertSameTransfers(step);
        Assert.Equal(RationalFunction.Constant(-1), step.After.TransferFunction("Z", "Y"));
    }

    [Fact]
    public void InAFeedbackLoop_TheTransferFunctionIsKept()
    {
        ReductionState state = Start("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> A -> -S1\nP1 -> B -> -S1\n");

        ReductionStep step = ApplyFirst(state);

        Assert.Equal(["A", "B"], step.ElementIds.Select(id => state.Diagram.Elements.First(e => e.Id == id).Name).Where(n => n is "A" or "B"));
        AssertSameTransfers(step);
    }

    [Fact]
    public void ArmsToDifferentJunctions_AreNotMatched()
    {
        ReductionState state = Start("wejścia: U\nwyjścia: Y\nU -> P1\nP1 -> A -> S1 -> Y\nP1 -> B -> S2\n");

        Assert.Empty(Rule.FindMatches(state));
    }

    [Fact]
    public void ArmWithTwoBlocks_IsNotMatchedUntilTheSeriesRuleRan()
    {
        ReductionState state = Start("wejścia: U\nwyjścia: Y\nU -> P1\nP1 -> A -> C -> S1\nP1 -> B -> S1\nS1 -> Y\n");

        Assert.Empty(Rule.FindMatches(state));
        ReductionStep series = new SeriesRule().Apply(state, new SeriesRule().FindMatches(state).First());
        Assert.Single(Rule.FindMatches(series.After));
    }

    [Fact]
    public void ResultHasNoOverlappingElements_AndTheOriginalIsUntouched()
    {
        ReductionState state = Start(Block("A", "B"));
        Diagram before = state.Diagram;

        ReductionStep step = ApplyFirst(state);

        Assert.Same(step.After.Diagram, Tidy.Resolve(step.After.Diagram));
        Assert.Same(before, state.Diagram);
    }
}
