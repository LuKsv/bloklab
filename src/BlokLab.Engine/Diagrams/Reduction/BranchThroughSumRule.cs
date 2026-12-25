// Przestrzenie nazw wzorów, układu i rozwiązań.
using BlokLab.Algebra.Display;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw przekształceń schematu.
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
// Reguła: przeniesienie odgałęzienia przez sumator (z nowym sumatorem); realizuje IReductionRule.
public sealed class BranchThroughSumRule : IReductionRule
{
    /// <inheritdoc />
    // Id reguły.
    public string Id => "branch-through-sum";

    /// <inheritdoc />
    // Nazwa reguły.
    public string Title => "Przeniesienie odgałęzienia przez sumator";

    /// <inheritdoc />
    // Szuka rozgałęzień tuż przed albo tuż za sumatorem.
    public IEnumerable<RuleMatch> FindMatches(ReductionState state)
    {
        // Stan nie może być null.
        ArgumentNullException.ThrowIfNull(state);
        // Schemat.
        Diagram diagram = state.Diagram;
        // Dla każdego sumatora z co najmniej dwoma wejściami…
        foreach (SumElement sum in diagram.Elements.OfType<SumElement>().Where(sum => sum.Inputs.Length >= 2))
        {
            // …nie wszystkie wejścia podłączone…
            if (!Enumerable.Range(0, sum.Inputs.Length).All(index => diagram.IncomingWire(PortRef.In(sum.Id, index)) is not null))
            {
                // …dalej.
                continue;
            }

            // Before → behind: a node feeding an input of the junction.
            foreach (Wire input in diagram.Wires.Where(wire => wire.To.ElementId == sum.Id))
            {
                // …źródło nie rozgałęzienie…
                if (diagram.Elements.First(element => element.Id == input.From.ElementId) is not BranchElement node)
                {
                    // …dalej.
                    continue;
                }

                // …dla każdego innego celu…
                foreach (string target in Exits(diagram, node).Where(wire => wire != input).Select(wire => wire.To.ElementId).Where(id => id != sum.Id).Distinct(StringComparer.Ordinal))
                {
                    // …dopasowanie.
                    yield return new RuleMatch(Id, [node.Id, sum.Id, target]);
                }
            }

            // Behind → before: a node right behind the junction.
            Wire? leaving = diagram.Wires.FirstOrDefault(wire => wire.From == PortRef.Out(sum.Id));
            // …za sumatorem jest rozgałęzienie…
            if (leaving is not null && diagram.Elements.First(element => element.Id == leaving.To.ElementId) is BranchElement behind)
            {
                // …dla każdego celu…
                foreach (string target in Exits(diagram, behind).Select(wire => wire.To.ElementId).Distinct(StringComparer.Ordinal))
                {
                    // …dopasowanie.
                    yield return new RuleMatch(Id, [sum.Id, behind.Id, target]);
                }
            }
        }
    }

    /// <inheritdoc />
    // Przenosi odgałęzienie przez sumator.
    public ReductionStep Apply(ReductionState state, RuleMatch match)
    {
        // Stan nie może być null.
        ArgumentNullException.ThrowIfNull(state);
        // Dopasowanie nie może być null.
        ArgumentNullException.ThrowIfNull(match);
        // Schemat.
        Diagram diagram = state.Diagram;
        // Pierwszy element.
        Element first = Find(diagram, match.ElementIds[0]);
        // Drugi.
        Element second = Find(diagram, match.ElementIds[1]);
        // Cel.
        Element target = Find(diagram, match.ElementIds[2]);
        // Kierunek: z przodu za sumator.
        bool toBehind = first is BranchElement;
        // Sumator.
        SumElement sum = (SumElement)(toBehind ? second : first);
        // Rozgałęzienie.
        BranchElement node = (BranchElement)(toBehind ? first : second);

        // Przewód do celu.
        Wire exit = toBehind
            ? Exits(diagram, node).First(wire => wire.To.ElementId == target.Id && wire.To.ElementId != sum.Id)
            : Exits(diagram, node).First(wire => wire.To.ElementId == target.Id);
        // Numer wejścia z rozgałęzienia.
        int movedInput = toBehind ? diagram.Wires.First(wire => wire.To.ElementId == sum.Id && wire.From.ElementId == node.Id && wire != exit).To.Index : -1;
        // k.
        int k = movedInput;
        // Dodane.
        List<string> added = [];

        // Odłączamy gałąź.
        Diagram work = diagram.Disconnect(exit.Id);
        // Wejścia nowego sumatora.
        List<SumInput> extra = [];
        // Ich źródła.
        List<PortRef> sources = [];
        // Za sumator…
        if (toBehind)
        {
            // …rozgałęzienie za sumatorem…
            (work, BranchElement behind, bool isNew) = BranchPoints.EnsureOn(work, sum);
            // …nowe…
            if (isNew)
            {
                // …dodane.
                added.Add(behind.Id);
            }

            // …znak wejścia k…
            Sign sigmaK = sum.Inputs[k].Sign;
            // …wejście z wyjścia sumatora…
            extra.Add(new SumInput(sigmaK, Side.Left));
            // …źródło…
            sources.Add(PortRef.Out(behind.Id));
            // …dla każdego innego wejścia…
            for (int index = 0; index < sum.Inputs.Length; index++)
            {
                // …k…
                if (index == k)
                {
                    // …pomijamy.
                    continue;
                }

                // …odczep sygnału…
                (work, PortRef tap) = Tap(work, diagram, sum, index, added);
                // …znak (odejmujemy pozostałe)…
                Sign sign = sigmaK == sum.Inputs[index].Sign ? Sign.Minus : Sign.Plus;
                // …wejście…
                extra.Add(new SumInput(sign, SumMergeRule.FreeSide(extra, Side.Top)));
                // …źródło.
                sources.Add(tap);
            }
        }
        // Przed sumator…
        else
        {
            // …dla każdego wejścia…
            for (int index = 0; index < sum.Inputs.Length; index++)
            {
                // …odczep…
                (work, PortRef tap) = Tap(work, diagram, sum, index, added);
                // …wejście z tym samym znakiem…
                extra.Add(new SumInput(sum.Inputs[index].Sign, SumMergeRule.FreeSide(extra, index == 0 ? Side.Left : Side.Top)));
                // …źródło.
                sources.Add(tap);
            }
        }

        // Miejsce nowego sumatora.
        GridPoint at = ResultPlacement.CompensatorPosition(work, node.Id, target.Id);
        // Nazwa.
        string name = Naming.NextNodeName(work);
        // Stawiamy.
        work = ResultPlacement.Place(work, new SumElement(string.Empty, name, at, [.. extra], Orientation.Right), at);
        // Jego id.
        string extraId = work.Elements.OfType<SumElement>().Single(item => item.Name == name).Id;
        // Dodany.
        added.Add(extraId);
        // Dla każdego źródła…
        for (int index = 0; index < sources.Count; index++)
        {
            // …podłączamy.
            work = work.Connect(sources[index], PortRef.In(extraId, index));
        }

        // Wyjście do celu.
        work = work.Connect(PortRef.Out(extraId), exit.To);

        // Opis zależny od kierunku.
        RichTextBuilder description = toBehind
            ? new RichTextBuilder()
                .AddText("Odgałęzienie do ").AddReference(target.Id, NodeLabel.Genitive(target)).AddText(" przenosimy za ").AddReference(sum.Id, NodeLabel.Instrumental(sum))
                .AddText("; sygnał odtwarza nowy ").AddReference(extraId, $"węzeł {name}").AddText(", który odejmuje pozostałe wejścia.")
            : new RichTextBuilder()
                .AddText("Odgałęzienie do ").AddReference(target.Id, NodeLabel.Genitive(target)).AddText(" przenosimy przed ").AddReference(sum.Id, NodeLabel.Instrumental(sum))
                .AddText("; sygnał odtwarza nowy ").AddReference(extraId, $"węzeł {name}").AddText(", który dodaje wszystkie wejścia.");
        // Wzór ogólny.
        MathNode general = toBehind
            ? new MathNode.Text("x_k = σ_k·y − Σ σ_k·σ_i·x_i")
            : new MathNode.Text("y = Σ σ_i·x_i");
        // Krok.
        return ReductionStepBuilder.Finish(this, state, match, state.WithDiagram(work), description, [general], added, [], [node.Id, sum.Id]);
    }

    // Przewody z rozgałęzienia.
    private static IEnumerable<Wire> Exits(Diagram diagram, BranchElement node) => diagram.Wires.Where(wire => wire.From == PortRef.Out(node.Id));

    // A tap on the signal that enters input `index` of the junction (the node there, or a new one inserted on the wire).
    private static (Diagram Diagram, PortRef Tap) Tap(Diagram work, Diagram original, SumElement sum, int index, List<string> added)
    {
        // Przewód do wejścia.
        Wire wire = original.Wires.First(item => item.To == PortRef.In(sum.Id, index));
        // Źródło.
        Element source = original.Elements.First(element => element.Id == wire.From.ElementId);
        // Rozgałęzienie…
        if (source is BranchElement existing)
        {
            // …jego wyjście.
            return (work, PortRef.Out(existing.Id));
        }

        // Rozgałęzienie za źródłem.
        (Diagram result, BranchElement branch, bool isNew) = BranchPoints.EnsureOn(work, source);
        // Nowe…
        if (isNew)
        {
            // …dodane.
            added.Add(branch.Id);
        }

        // Wyjście rozgałęzienia.
        return (result, PortRef.Out(branch.Id));
    }

    // Element o id.
    private static Element Find(Diagram diagram, string id) => diagram.Elements.First(element => element.Id == id);
}
