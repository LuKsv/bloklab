using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

public class SumInputBeforeBlockRuleTests
{
    private static readonly SumInputBeforeBlockRule Rule = new();

    private static ReductionState Start(string script) => ReductionState.Start(BlokScriptParser.Parse(script));

    private static ReductionStep Apply(ReductionState state, string source) =>
        Rule.Apply(state, Rule.FindMatches(state).First(match => state.Diagram.Elements.First(e => e.Id == match.ElementIds[2]).Name == source));

    private static RationalFunction Atom(string name) => RationalFunction.Of(new Symbol(name));

    [Fact]
    public void InputMovesBeforeTheBlock_ThroughANewJunction_WithTheInverseBlock()
    {
        ReductionState state = Start("wejścia: U, Z\nwyjścia: Y\nU -> G1 -> S1 -> Y\nZ -> -S1\n");

        ReductionStep step = Apply(state, "Z");

        Assert.Equal("sum-input-before-block", step.RuleId);
        SumElement before = Assert.Single(step.After.Diagram.Elements.OfType<SumElement>());
        Assert.Equal([Sign.Plus, Sign.Minus], before.Inputs.Select(i => i.Sign));
        BlockElement comp = step.After.Diagram.Elements.OfType<BlockElement>().Single(b => b.Name == "G_z1");
        Assert.Equal(RationalFunction.One / Atom("G1"), step.After.TransferOf(comp.Id));
        Assert.Equal("G_z1 = 1/G1", TextFormatter.Format(step.Formulas[1]));
        Assert.Equal(Atom("G1"), step.After.TransferFunction("U", "Y"));
        Assert.Equal(-Atom("G1") * (RationalFunction.One / Atom("G1")), step.After.TransferFunction("Z", "Y"));
        BranchBeforeBlockRuleTests.AssertSameTransfers(step);
    }

    [Fact]
    public void ExistingJunctionBeforeTheBlock_TakesTheInput()
    {
        ReductionState state = Start("wejścia: U, W, Z\nwyjścia: Y\nU -> S1 -> G1 -> S2 -> Y\nW -> S1\nZ -> -S2\n");

        ReductionStep step = Apply(state, "Z");

        SumElement s1 = step.After.Diagram.Elements.OfType<SumElement>().Single(s => s.Name == "S1");
        Assert.Equal([Sign.Plus, Sign.Plus, Sign.Minus], s1.Inputs.Select(i => i.Sign));
        Assert.DoesNotContain(step.Highlights.Added, id => step.After.Diagram.Elements.First(e => e.Id == id) is SumElement);
        BranchBeforeBlockRuleTests.AssertSameTransfers(step);
    }

    [Fact]
    public void MinusSignOfTheBlockInput_GoesToTheNewJunction()
    {
        ReductionState state = Start("wejścia: U, Z\nwyjścia: Y\nU -> G1 -> -S1 -> Y\nZ -> S1\n");

        ReductionStep step = Apply(state, "Z");

        SumElement before = Assert.Single(step.After.Diagram.Elements.OfType<SumElement>());
        Assert.Equal([Sign.Minus, Sign.Plus], before.Inputs.Select(i => i.Sign));
        BranchBeforeBlockRuleTests.AssertSameTransfers(step);
    }

    [Fact]
    public void InsideALoop_KeepsTheTransferFunction()
    {
        ReductionState state = Start("wejścia: U, Z\nwyjścia: Y\nU -> S1 -> G1 -> S2 -> P1 -> Y\nZ -> S2\nP1 -> H1 -> -S1\n");

        ReductionStep step = Apply(state, "Z");

        BranchBeforeBlockRuleTests.AssertSameTransfers(step);
        Assert.Same(step.After.Diagram, Tidy.Resolve(step.After.Diagram));
    }

    [Fact]
    public void NoMatch_WhenNoBlockFeedsTheJunction()
    {
        Assert.Empty(Rule.FindMatches(Start("wejścia: U, Z\nwyjścia: Y\nU -> S1 -> Y\nZ -> S1\n")));
    }
}
