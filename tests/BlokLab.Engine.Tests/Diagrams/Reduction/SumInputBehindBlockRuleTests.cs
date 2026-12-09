using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

public class SumInputBehindBlockRuleTests
{
    private static readonly SumInputBehindBlockRule Rule = new();

    private static ReductionState Start(string script) => ReductionState.Start(BlokScriptParser.Parse(script));

    private static ReductionStep Apply(ReductionState state, string source) =>
        Rule.Apply(state, Rule.FindMatches(state).First(match => state.Diagram.Elements.First(e => e.Id == match.ElementIds[2]).Name == source));

    private static RationalFunction Atom(string name) => RationalFunction.Of(new Symbol(name));

    [Fact]
    public void InputMovesBehindTheBlock_ThroughANewJunction_WithACompensatingBlock()
    {
        ReductionState state = Start("wejścia: U, Z\nwyjścia: Y\nU -> S1 -> G1 -> Y\nZ -> -S1\n");

        ReductionStep step = Apply(state, "Z");

        Assert.Equal("sum-input-behind-block", step.RuleId);
        SumElement behind = Assert.Single(step.After.Diagram.Elements.OfType<SumElement>());
        Assert.Equal([Sign.Plus, Sign.Minus], behind.Inputs.Select(i => i.Sign));
        BlockElement comp = step.After.Diagram.Elements.OfType<BlockElement>().Single(b => b.Name == "G_z1");
        Assert.Equal(Atom("G1"), step.After.TransferOf(comp.Id));
        Assert.Equal(Atom("G1"), step.After.TransferFunction("U", "Y"));
        Assert.Equal(-Atom("G1"), step.After.TransferFunction("Z", "Y"));
        Assert.Contains(comp.Id, step.Highlights.Added);
        Assert.Contains(behind.Id, step.Highlights.Added);
        Assert.Equal("G·(x ± z) = G·x ± G·z", TextFormatter.Format(step.Formulas[0]));
        BranchBeforeBlockRuleTests.AssertSameTransfers(step);
    }

    [Fact]
    public void ExistingJunctionBehindTheBlock_TakesTheInput()
    {
        ReductionState state = Start("wejścia: U, Z, W\nwyjścia: Y\nU -> S1 -> G1 -> S2 -> Y\nZ -> -S1\nW -> S2\n");

        ReductionStep step = Apply(state, "Z");

        SumElement behind = step.After.Diagram.Elements.OfType<SumElement>().Single(s => s.Name == "S2");
        Assert.Equal([Sign.Plus, Sign.Plus, Sign.Minus], behind.Inputs.Select(i => i.Sign));
        Assert.Equal(3, behind.Inputs.Select(i => i.Side).Distinct().Count());
        BranchBeforeBlockRuleTests.AssertSameTransfers(step);
    }

    [Fact]
    public void FirstInputCanMoveToo()
    {
        ReductionState state = Start("wejścia: U, Z\nwyjścia: Y\nU -> S1 -> G1 -> Y\nZ -> -S1\n");

        ReductionStep step = Apply(state, "U");

        BranchBeforeBlockRuleTests.AssertSameTransfers(step);
        Assert.Equal(Atom("G1"), step.After.TransferFunction("U", "Y"));
    }

    [Fact]
    public void InsideALoop_KeepsTheTransferFunction()
    {
        ReductionState state = Start("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\n");

        ReductionStep step = Apply(state, "U");

        BranchBeforeBlockRuleTests.AssertSameTransfers(step);
        Assert.Same(step.After.Diagram, Tidy.Resolve(step.After.Diagram));
    }

    [Fact]
    public void NoMatch_WhenNoBlockFollows_OrTheJunctionHasOneInput()
    {
        Assert.Empty(Rule.FindMatches(Start("wejścia: U, Z\nwyjścia: Y\nU -> S1 -> Y\nZ -> S1\n")));
        Assert.Empty(Rule.FindMatches(Start("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> Y\n")));
    }
}
