using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Rule 3.8 (docs/MATH.md §3, advanced), a pickoff node moved through a summing junction in both directions. The branch
/// gets an extra junction that rebuilds its signal from the other signals, so the number of elements grows; the rule is
/// used only when the search without it finds nothing.
/// <list type="bullet">
/// <item><description>Before → behind: a node on the input <c>x_k</c> of a junction <c>S</c> gives a branch that takes <c>x_k</c>; it now takes the output of <c>S</c> and a junction subtracts the other inputs (their signs changed): <c>x_k = σ_k·S − Σ σ_k·σ_i·x_i</c>.</description></item>
/// <item><description>Behind → before: a node behind <c>S</c> gives a branch that takes <c>S</c>; it now takes a junction that adds all the inputs of <c>S</c> with their signs.</description></item>
/// </list>
/// </summary>
public sealed class BranchThroughSumRule : IReductionRule
{
    /// <inheritdoc />
    public string Id => "branch-through-sum";

    /// <inheritdoc />
    public string Title => "Przeniesienie odgałęzienia przez sumator";

    /// <inheritdoc />
    public IEnumerable<RuleMatch> FindMatches(ReductionState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        Diagram diagram = state.Diagram;
        foreach (SumElement sum in diagram.Elements.OfType<SumElement>().Where(sum => sum.Inputs.Length >= 2))
        {
            if (!Enumerable.Range(0, sum.Inputs.Length).All(index => diagram.IncomingWire(PortRef.In(sum.Id, index)) is not null))
            {
                continue;
            }

            // Before → behind: a node feeding an input of the junction.
            foreach (Wire input in diagram.Wires.Where(wire => wire.To.ElementId == sum.Id))
            {
                if (diagram.Elements.First(element => element.Id == input.From.ElementId) is not BranchElement node)
                {
                    continue;
                }

                foreach (string target in Exits(diagram, node).Where(wire => wire != input).Select(wire => wire.To.ElementId).Where(id => id != sum.Id).Distinct(StringComparer.Ordinal))
                {
                    yield return new RuleMatch(Id, [node.Id, sum.Id, target]);
                }
            }

            // Behind → before: a node right behind the junction.
            Wire? leaving = diagram.Wires.FirstOrDefault(wire => wire.From == PortRef.Out(sum.Id));
            if (leaving is not null && diagram.Elements.First(element => element.Id == leaving.To.ElementId) is BranchElement behind)
            {
                foreach (string target in Exits(diagram, behind).Select(wire => wire.To.ElementId).Distinct(StringComparer.Ordinal))
                {
                    yield return new RuleMatch(Id, [sum.Id, behind.Id, target]);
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
        Element first = Find(diagram, match.ElementIds[0]);
        Element second = Find(diagram, match.ElementIds[1]);
        Element target = Find(diagram, match.ElementIds[2]);
        bool toBehind = first is BranchElement;
        SumElement sum = (SumElement)(toBehind ? second : first);
        BranchElement node = (BranchElement)(toBehind ? first : second);

        Wire exit = toBehind
            ? Exits(diagram, node).First(wire => wire.To.ElementId == target.Id && wire.To.ElementId != sum.Id)
            : Exits(diagram, node).First(wire => wire.To.ElementId == target.Id);
        int movedInput = toBehind ? diagram.Wires.First(wire => wire.To.ElementId == sum.Id && wire.From.ElementId == node.Id && wire != exit).To.Index : -1;
        int k = movedInput;
        List<string> added = [];

        Diagram work = diagram.Disconnect(exit.Id);
        List<SumInput> extra = [];
        List<PortRef> sources = [];
        if (toBehind)
        {
            (work, BranchElement behind, bool isNew) = BranchPoints.EnsureOn(work, sum);
            if (isNew)
            {
                added.Add(behind.Id);
            }

            Sign sigmaK = sum.Inputs[k].Sign;
            extra.Add(new SumInput(sigmaK, Side.Left));
            sources.Add(PortRef.Out(behind.Id));
            for (int index = 0; index < sum.Inputs.Length; index++)
            {
                if (index == k)
                {
                    continue;
                }

                (work, PortRef tap) = Tap(work, diagram, sum, index, added);
                Sign sign = sigmaK == sum.Inputs[index].Sign ? Sign.Minus : Sign.Plus;
                extra.Add(new SumInput(sign, SumMergeRule.FreeSide(extra, Side.Top)));
                sources.Add(tap);
            }
        }
        else
        {
            for (int index = 0; index < sum.Inputs.Length; index++)
            {
                (work, PortRef tap) = Tap(work, diagram, sum, index, added);
                extra.Add(new SumInput(sum.Inputs[index].Sign, SumMergeRule.FreeSide(extra, index == 0 ? Side.Left : Side.Top)));
                sources.Add(tap);
            }
        }

        GridPoint at = ResultPlacement.CompensatorPosition(work, node.Id, target.Id);
        string name = Naming.NextSumName(work);
        work = ResultPlacement.Place(work, new SumElement(string.Empty, name, at, [.. extra], Orientation.Right), at);
        string extraId = work.Elements.OfType<SumElement>().Single(item => item.Name == name).Id;
        added.Add(extraId);
        for (int index = 0; index < sources.Count; index++)
        {
            work = work.Connect(sources[index], PortRef.In(extraId, index));
        }

        work = work.Connect(PortRef.Out(extraId), exit.To);

        RichTextBuilder description = toBehind
            ? new RichTextBuilder()
                .AddText("Odgałęzienie do ").AddReference(target.Id, target.Name).AddText(" bierze sygnał sprzed sumatora ").AddReference(sum.Id, sum.Name)
                .AddText(". Przenosimy je za sumator i odtwarzamy ten sygnał w nowym sumatorze ").AddReference(extraId, name).AddText(", który odejmuje pozostałe wejścia.")
            : new RichTextBuilder()
                .AddText("Odgałęzienie do ").AddReference(target.Id, target.Name).AddText(" bierze sygnał zza sumatora ").AddReference(sum.Id, sum.Name)
                .AddText(". Przenosimy je przed sumator i odtwarzamy ten sygnał w nowym sumatorze ").AddReference(extraId, name).AddText(", który dodaje wszystkie wejścia.");
        MathNode general = toBehind
            ? new MathNode.Text("x_k = σ_k·y − Σ σ_k·σ_i·x_i")
            : new MathNode.Text("y = Σ σ_i·x_i");
        return ReductionStepBuilder.Finish(this, state, match, state.WithDiagram(work), description, [general], added, [], [node.Id, sum.Id]);
    }

    private static IEnumerable<Wire> Exits(Diagram diagram, BranchElement node) => diagram.Wires.Where(wire => wire.From == PortRef.Out(node.Id));

    // A tap on the signal that enters input `index` of the junction (the node there, or a new one inserted on the wire).
    private static (Diagram Diagram, PortRef Tap) Tap(Diagram work, Diagram original, SumElement sum, int index, List<string> added)
    {
        Wire wire = original.Wires.First(item => item.To == PortRef.In(sum.Id, index));
        Element source = original.Elements.First(element => element.Id == wire.From.ElementId);
        if (source is BranchElement existing)
        {
            return (work, PortRef.Out(existing.Id));
        }

        (Diagram result, BranchElement branch, bool isNew) = BranchPoints.EnsureOn(work, source);
        if (isNew)
        {
            added.Add(branch.Id);
        }

        return (result, PortRef.Out(branch.Id));
    }

    private static Element Find(Diagram diagram, string id) => diagram.Elements.First(element => element.Id == id);
}
