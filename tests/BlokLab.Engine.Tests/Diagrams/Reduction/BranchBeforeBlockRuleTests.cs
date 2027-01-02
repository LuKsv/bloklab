using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

public class BranchBeforeBlockRuleTests
{
    private static readonly BranchBeforeBlockRule Rule = new();

    private static ReductionState Start(string script) => ReductionState.Start(BlokScriptParser.Parse(script));

    private static ReductionStep Apply(ReductionState state, string target) =>
        Rule.Apply(state, Rule.FindMatches(state).First(match => state.Diagram.Elements.First(e => e.Id == match.ElementIds[2]).Name == target));

    internal static void AssertSameTransfers(ReductionStep step)
    {
        foreach (InputElement input in step.Before.Diagram.Elements.OfType<InputElement>())
        {
            foreach (OutputElement output in step.Before.Diagram.Elements.OfType<OutputElement>())
            {
                Assert.Equal(step.Before.TransferFunction(input.Name, output.Name), step.After.TransferFunction(input.Name, output.Name));
            }
        }
    }

    private static RationalFunction Atom(string name) => RationalFunction.Of(new Symbol(name));

    private const string Plain = "wejścia: U\nwyjścia: Y1, Y2\nU -> G1 -> P1 -> Y1\nP1 -> H1 -> Y2\n";

    [Fact]
    public void TheBranchOfTheLoop_ComesFirst_SoTheCopyGoesIntoTheLoop()
    {
        ReductionState state = Start("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> S2 -> G2 -> P1 -> G3 -> P2 -> Y\nP1 -> H1 -> -S1\nP2 -> H2 -> -S2\n");

        string p2 = state.Diagram.Elements.Single(e => e.Name == "P2").Id;
        RuleMatch first = Rule.FindMatches(state).First(match => match.ElementIds[0] == p2);
        ReductionStep step = Rule.Apply(state, first);

        Assert.Equal("H2", state.Diagram.Elements.First(e => e.Id == first.ElementIds[2]).Name);
        BlockElement copy = step.After.Diagram.Elements.OfType<BlockElement>().Single(b => b.Name == "G_z1");
        string h2 = step.After.Diagram.Elements.Single(e => e.Name == "H2").Id;
        Assert.Contains(step.After.Diagram.Wires, w => w.From == PortRef.Out(copy.Id) && w.To == PortRef.In(h2));
        Assert.Contains(step.After.Diagram.Wires, w => w.To.ElementId == step.After.Diagram.Elements.Single(e => e.Name == "Y").Id && step.After.Diagram.Elements.First(e => e.Id == w.From.ElementId).Name == "G3");
        AssertSameTransfers(step);
    }

    [Fact]
    public void BranchAfterABlock_MovesBeforeIt_WithACompensatingBlock()
    {
        ReductionState state = Start(Plain);

        ReductionStep step = Apply(state, "H1");

        Assert.Equal("branch-before-block", step.RuleId);
        BlockElement comp = step.After.Diagram.Elements.OfType<BlockElement>().Single(b => b.Name == "G_z1");
        Assert.Equal(Atom("G1"), step.After.TransferOf(comp.Id));
        Assert.Equal(Atom("G1") * Atom("H1"), step.After.TransferFunction("U", "Y2"));
        Assert.Equal(Atom("G1"), step.After.TransferFunction("U", "Y1"));
        Assert.Single(step.After.Diagram.Elements.OfType<BranchElement>(), b => step.After.Diagram.Wires.Any(w => w.To == PortRef.In(comp.Id) && w.From.ElementId == b.Id));
        Assert.Contains(comp.Id, step.Highlights.Added);
        AssertSameTransfers(step);
    }

    [Fact]
    public void TheOldNodeWithOneExitLeft_IsTidiedAway()
    {
        ReductionStep step = Apply(Start(Plain), "H1");

        Assert.DoesNotContain(step.After.Diagram.Elements, e => e.Name == "P1");
        Assert.Equal(["w1"], step.After.Diagram.Elements.OfType<BranchElement>().Select(b => b.Name));
    }

    [Fact]
    public void ExistingNodeBeforeTheBlock_IsReused()
    {
        ReductionState state = Start("wejścia: U\nwyjścia: Y0, Y1, Y2\nU -> P0 -> G1 -> P1 -> Y1\nP0 -> Y0\nP1 -> H1 -> Y2\n");

        ReductionStep step = Apply(state, "H1");

        Assert.Equal(["P0"], step.After.Diagram.Elements.OfType<BranchElement>().Select(b => b.Name));
        Assert.DoesNotContain(step.Highlights.Added, id => step.After.Diagram.Elements.First(e => e.Id == id) is BranchElement);
        AssertSameTransfers(step);
    }

    [Fact]
    public void BranchInsideALoop_KeepsTheTransferFunctions()
    {
        ReductionState state = Start("wejścia: U\nwyjścia: Y, W\nU -> S1 -> G1 -> G2 -> P1 -> Y\nP1 -> H1 -> -S1\nP1 -> W\n");
        ReductionState merged = new SeriesRule().Apply(state, new SeriesRule().FindMatches(state).First()).After;

        ReductionStep step = Apply(merged, "W");

        AssertSameTransfers(step);
        Assert.Same(step.After.Diagram, Tidy.Resolve(step.After.Diagram));
    }

    [Fact]
    public void NoBlockBeforeTheNode_NoMatch()
    {
        Assert.Empty(Rule.FindMatches(Start("wejścia: U\nwyjścia: Y1, Y2\nU -> P1 -> Y1\nP1 -> H1 -> Y2\n")));
    }

    [Fact]
    public void NodeWithOneExit_NoMatch()
    {
        Assert.Empty(Rule.FindMatches(Start("wejścia: U\nwyjścia: Y\nU -> G1 -> P1 -> Y\n")));
    }
}
