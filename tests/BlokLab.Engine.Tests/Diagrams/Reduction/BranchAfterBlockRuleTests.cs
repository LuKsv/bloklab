using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

public class BranchAfterBlockRuleTests
{
    private static readonly BranchAfterBlockRule Rule = new();

    private static ReductionState Start(string script) => ReductionState.Start(BlokScriptParser.Parse(script));

    private static ReductionStep Apply(ReductionState state, string target) =>
        Rule.Apply(state, Rule.FindMatches(state).First(match => state.Diagram.Elements.First(e => e.Id == match.ElementIds[2]).Name == target));

    private static RationalFunction Atom(string name) => RationalFunction.Of(new Symbol(name));

    private const string Plain = "wejścia: U\nwyjścia: Y1, Y2\nU -> P1\nP1 -> G1 -> Y1\nP1 -> H1 -> Y2\n";

    [Fact]
    public void BranchBeforeABlock_MovesBehindIt_WithTheInverseBlock()
    {
        ReductionState state = Start(Plain);

        ReductionStep step = Apply(state, "H1");

        Assert.Equal("branch-after-block", step.RuleId);
        BlockElement comp = step.After.Diagram.Elements.OfType<BlockElement>().Single(b => b.Name == "G_z1");
        Assert.Equal(RationalFunction.One / Atom("G1"), step.After.TransferOf(comp.Id));
        Assert.Equal(Atom("H1"), step.After.TransferFunction("U", "Y2"));
        Assert.Equal(Atom("G1"), step.After.TransferFunction("U", "Y1"));
        Assert.Equal("G_z1 = 1/G1", TextFormatter.Format(step.Formulas[0]));
        Assert.Contains(comp.Id, step.Highlights.Added);
        BranchBeforeBlockRuleTests.AssertSameTransfers(step);
    }

    [Fact]
    public void ExistingNodeBehindTheBlock_IsReused()
    {
        ReductionState state = Start("wejścia: U\nwyjścia: Y1, Y2, Y3\nU -> P1\nP1 -> G1 -> P2 -> Y1\nP2 -> Y3\nP1 -> H1 -> Y2\n");

        ReductionStep step = Apply(state, "H1");

        Assert.Equal(["P2"], step.After.Diagram.Elements.OfType<BranchElement>().Select(b => b.Name));
        BranchBeforeBlockRuleTests.AssertSameTransfers(step);
    }

    [Fact]
    public void InsideALoop_KeepsTheTransferFunctions()
    {
        ReductionState state = Start("wejścia: U\nwyjścia: Y, W\nU -> S1 -> P1\nP1 -> G1 -> P2 -> Y\nP2 -> H1 -> -S1\nP1 -> W\n");

        ReductionStep step = Apply(state, "W");

        BranchBeforeBlockRuleTests.AssertSameTransfers(step);
        Assert.Same(step.After.Diagram, Tidy.Resolve(step.After.Diagram));
    }

    [Fact]
    public void BlockWithoutAnythingBehindIt_NoMatch()
    {
        Assert.Empty(Rule.FindMatches(Start("wejścia: U\nwyjścia: Y2\nU -> P1\nP1 -> G1\nP1 -> Y2\n")));
    }

    [Fact]
    public void BothDirections_AreInverseOfEachOther()
    {
        ReductionState state = Start(Plain);
        ReductionStep moved = Apply(state, "H1");

        BranchBeforeBlockRule back = new();
        RuleMatch match = back.FindMatches(moved.After).First(m => moved.After.Diagram.Elements.First(e => e.Id == m.ElementIds[2]).Name == "G_z1");
        ReductionStep restored = back.Apply(moved.After, match);

        BranchBeforeBlockRuleTests.AssertSameTransfers(restored);
        Assert.Equal(state.TransferFunction("U", "Y2"), restored.After.TransferFunction("U", "Y2"));
    }
}
