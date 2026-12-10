using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

public class UnityFeedbackRuleTests
{
    private static readonly UnityFeedbackRule Rule = new();

    private const string Negative = "wejścia: U, Z\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nZ -> S1\nP1 -> H1 -> -S1\n";

    private static ReductionState Start(string script) => ReductionState.Start(BlokScriptParser.Parse(script));

    private static ReductionStep ApplyFirst(ReductionState state) => Rule.Apply(state, Rule.FindMatches(state).First());

    private static RationalFunction Atom(string name) => RationalFunction.Of(new Symbol(name));

    private static void AssertSameTransfers(ReductionStep step)
    {
        foreach (InputElement input in step.Before.Diagram.Elements.OfType<InputElement>())
        {
            foreach (OutputElement output in step.Before.Diagram.Elements.OfType<OutputElement>())
            {
                Assert.Equal(step.Before.TransferFunction(input.Name, output.Name), step.After.TransferFunction(input.Name, output.Name));
            }
        }
    }

    [Fact]
    public void NegativeLoop_MovesHIntoMainPathAndAddsOneOverH()
    {
        ReductionStep step = ApplyFirst(Start(Negative));

        Assert.Equal("unity-feedback", step.RuleId);
        Assert.DoesNotContain(step.After.Diagram.Elements.OfType<BlockElement>(), block => block.Name == "H1");
        BlockElement product = step.After.Diagram.Elements.OfType<BlockElement>().Single(block => step.After.TransferOf(block.Id) == Atom("G1") * Atom("H1"));
        Assert.NotNull(product);
        Assert.Contains(step.After.Diagram.Elements.OfType<BlockElement>(), block => step.After.TransferOf(block.Id) == RationalFunction.One / Atom("H1"));
        AssertSameTransfers(step);
    }

    [Fact]
    public void PositiveLoop_KeepsTransfers() =>
        AssertSameTransfers(ApplyFirst(Start(Negative.Replace("-S1", "S1", StringComparison.Ordinal))));

    [Fact]
    public void UnityFeedbackAlready_NoMatch() =>
        Assert.Empty(Rule.FindMatches(Start("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> -S1\n")));

    [Fact]
    public void Engine_WithOption_GivesSameResultAsWithout()
    {
        Diagram diagram = BlokScriptParser.Parse(Negative);
        ReductionResult off = ReductionEngine.Solve(diagram, "U", "Y", new ReductionOptions { ExactCheck = true });
        ReductionResult on = ReductionEngine.Solve(diagram, "U", "Y", new ReductionOptions { ExactCheck = true, UnityFeedback = true });

        Assert.Contains(on.Steps, step => step.RuleId == "unity-feedback");
        Assert.DoesNotContain(off.Steps, step => step.RuleId == "unity-feedback");
        Assert.Equal(off.Transfer, on.Transfer);
    }
}
