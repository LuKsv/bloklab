using System.Collections.Immutable;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Merging summing junctions (docs/MATH.md §3.6): a junction whose output goes only to an input of another junction
/// is merged into it; its inputs join the other junction with their signs multiplied by the sign of that input.
/// </summary>
public sealed class SumMergeRule : IReductionRule
{
    private static readonly Side[] SideOrder = [Side.Left, Side.Top, Side.Bottom];

    /// <inheritdoc />
    public string Id => "sum-merge";

    /// <inheritdoc />
    public string Title => "Połączenie sumatorów";

    /// <inheritdoc />
    public IEnumerable<RuleMatch> FindMatches(ReductionState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        Diagram diagram = state.Diagram;
        foreach (SumElement first in diagram.Elements.OfType<SumElement>())
        {
            Wire[] leaving = [.. diagram.Wires.Where(wire => wire.From == PortRef.Out(first.Id))];
            if (leaving.Length == 1 && diagram.Elements.First(element => element.Id == leaving[0].To.ElementId) is SumElement second && second.Id != first.Id)
            {
                yield return new RuleMatch(Id, [first.Id, second.Id]);
            }
        }
    }

    /// <inheritdoc />
    public ReductionStep Apply(ReductionState state, RuleMatch match)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(match);
        Diagram diagram = state.Diagram;
        SumElement first = (SumElement)diagram.Elements.First(element => element.Id == match.ElementIds[0]);
        SumElement second = (SumElement)diagram.Elements.First(element => element.Id == match.ElementIds[1]);
        Wire link = diagram.Wires.Single(wire => wire.From == PortRef.Out(first.Id));
        int at = link.To.Index;
        Sign linkSign = second.Inputs[at].Sign;

        // New input list of the second junction: its own inputs, the merged ones in place of the link.
        List<SumInput> inputs = [];
        List<(PortRef? From, int NewIndex)> sources = [];
        for (int index = 0; index < second.Inputs.Length; index++)
        {
            if (index != at)
            {
                sources.Add((diagram.Wires.FirstOrDefault(wire => wire.To == PortRef.In(second.Id, index))?.From, inputs.Count));
                inputs.Add(second.Inputs[index]);
                continue;
            }

            for (int merged = 0; merged < first.Inputs.Length; merged++)
            {
                Sign sign = linkSign == Sign.Plus ? first.Inputs[merged].Sign : Flip(first.Inputs[merged].Sign);
                sources.Add((diagram.Wires.FirstOrDefault(wire => wire.To == PortRef.In(first.Id, merged))?.From, inputs.Count));
                inputs.Add(new SumInput(sign, FreeSide(inputs, first.Inputs[merged].Side)));
            }
        }

        Diagram work = diagram.RemoveElement(first.Id);
        foreach (Wire wire in diagram.Wires.Where(wire => wire.To.ElementId == second.Id && work.Wires.Any(item => item.Id == wire.Id)))
        {
            work = work.Disconnect(wire.Id);
        }

        work = work.ReplaceElement(second with { Inputs = [.. inputs] });
        foreach ((PortRef? from, int newIndex) in sources)
        {
            if (from is PortRef source)
            {
                work = work.Connect(source, PortRef.In(second.Id, newIndex));
            }
        }

        RichTextBuilder description = new RichTextBuilder()
            .AddText("Wyjście sumatora ").AddReference(first.Id, first.Name).AddText(" idzie tylko do sumatora ")
            .AddReference(second.Id, second.Name).AddText(", więc łączymy je w jeden sumator ").AddReference(second.Id, second.Name)
            .AddText(". Znaki wejść zostają zachowane.");
        MathNode general = new MathNode.Text("(x ± a) ± b = x ± a ± b");
        ReductionState after = state.WithDiagram(work);
        return ReductionStepBuilder.Finish(this, state, match, after, description, [general], [], [first.Id], [second.Id]);
    }

    private static Sign Flip(Sign sign) => sign == Sign.Plus ? Sign.Minus : Sign.Plus;

    // The wanted side when it is free; otherwise the first free one (the junction has three input sides).
    internal static Side FreeSide(List<SumInput> used, Side wanted)
    {
        if (used.All(input => input.Side != wanted))
        {
            return wanted;
        }

        foreach (Side side in SideOrder)
        {
            if (used.All(input => input.Side != side))
            {
                return side;
            }
        }

        return wanted;
    }
}
