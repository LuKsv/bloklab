using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Rule 3.5 (docs/MATH.md §3): two neighbouring junctions (the output of the first goes only to the second) swap one
/// input each: <c>(x + a) + b = (x + b) + a</c>. No compensation is needed; when the link into the second junction has a
/// <c>−</c> sign, the swapped signs are flipped so that every signal is unchanged.
/// </summary>
public sealed class SumSwapRule : IReductionRule
{
    /// <inheritdoc />
    public string Id => "sum-swap";

    /// <inheritdoc />
    public string Title => "Zamiana kolejności sumatorów";

    /// <inheritdoc />
    public IEnumerable<RuleMatch> FindMatches(ReductionState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        Diagram diagram = state.Diagram;
        foreach (SumElement first in diagram.Elements.OfType<SumElement>())
        {
            Wire[] leaving = [.. diagram.Wires.Where(wire => wire.From == PortRef.Out(first.Id))];
            if (leaving.Length != 1 || diagram.Elements.First(element => element.Id == leaving[0].To.ElementId) is not SumElement second || second.Id == first.Id)
            {
                continue;
            }

            foreach (Wire a in diagram.Wires.Where(wire => wire.To.ElementId == first.Id))
            {
                foreach (Wire b in diagram.Wires.Where(wire => wire.To.ElementId == second.Id && wire != leaving[0]))
                {
                    yield return new RuleMatch(Id, [first.Id, second.Id, a.From.ElementId, b.From.ElementId]);
                }
            }
        }
    }

    /// <inheritdoc />
    public ReductionStep Apply(ReductionState state, RuleMatch match)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(match);
        Diagram diagram = state.Diagram;
        SumElement first = (SumElement)Find(diagram, match.ElementIds[0]);
        SumElement second = (SumElement)Find(diagram, match.ElementIds[1]);
        Wire link = diagram.Wires.Single(wire => wire.From == PortRef.Out(first.Id));
        Wire a = diagram.Wires.First(wire => wire.To.ElementId == first.Id && wire.From.ElementId == match.ElementIds[2]);
        Wire b = diagram.Wires.First(wire => wire.To.ElementId == second.Id && wire != link && wire.From.ElementId == match.ElementIds[3]);
        bool flip = second.Inputs[link.To.Index].Sign == Sign.Minus;
        SumInput inputA = first.Inputs[a.To.Index];
        SumInput inputB = second.Inputs[b.To.Index];

        Diagram work = diagram.Disconnect(a.Id).Disconnect(b.Id);
        work = work.ReplaceElement(first with { Inputs = first.Inputs.SetItem(a.To.Index, inputA with { Sign = Combine(inputB.Sign, flip) }) });
        work = work.ReplaceElement(second with { Inputs = second.Inputs.SetItem(b.To.Index, inputB with { Sign = Combine(inputA.Sign, flip) }) });
        work = work.Connect(b.From, a.To).Connect(a.From, b.To);

        Element sourceA = Find(diagram, a.From.ElementId);
        Element sourceB = Find(diagram, b.From.ElementId);
        RichTextBuilder description = new RichTextBuilder()
            .AddText("Sumatory ").AddReference(first.Id, first.Name).AddText(" i ").AddReference(second.Id, second.Name)
            .AddText(" stoją jeden za drugim, więc zamieniamy wejścia ").AddReference(sourceA.Id, sourceA.Name).AddText(" i ")
            .AddReference(sourceB.Id, sourceB.Name).AddText(". Wynik się nie zmienia, nic nie trzeba kompensować.");
        MathNode general = new MathNode.Text("(x + a) + b = (x + b) + a");
        return ReductionStepBuilder.Finish(this, state, match, state.WithDiagram(work), description, [general], [], [], [first.Id, second.Id]);
    }

    private static Sign Combine(Sign sign, bool flip) => flip ? (sign == Sign.Plus ? Sign.Minus : Sign.Plus) : sign;

    private static Element Find(Diagram diagram, string id) => diagram.Elements.First(element => element.Id == id);
}
