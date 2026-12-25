// Przestrzenie nazw wzorów i rozwiązań.
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Rule 3.5 (docs/MATH.md §3): two neighbouring junctions (the output of the first goes only to the second) swap one
/// input each: <c>(x + a) + b = (x + b) + a</c>. No compensation is needed; when the link into the second junction has a
/// <c>−</c> sign, the swapped signs are flipped so that every signal is unchanged.
/// </summary>
// Reguła: zamiana kolejności dwóch sumatorów; realizuje IReductionRule.
public sealed class SumSwapRule : IReductionRule
{
    /// <inheritdoc />
    // Id reguły.
    public string Id => "sum-swap";

    /// <inheritdoc />
    // Nazwa reguły.
    public string Title => "Zamiana kolejności sumatorów";

    /// <inheritdoc />
    // Szuka par sumatorów połączonych bezpośrednio.
    public IEnumerable<RuleMatch> FindMatches(ReductionState state)
    {
        // Stan nie może być null.
        ArgumentNullException.ThrowIfNull(state);
        // Schemat.
        Diagram diagram = state.Diagram;
        // Dla każdego sumatora…
        foreach (SumElement first in diagram.Elements.OfType<SumElement>())
        {
            // …przewody z wyjścia…
            Wire[] leaving = [.. diagram.Wires.Where(wire => wire.From == PortRef.Out(first.Id))];
            // …nie jeden albo nie do sumatora…
            if (leaving.Length != 1 || diagram.Elements.First(element => element.Id == leaving[0].To.ElementId) is not SumElement second || second.Id == first.Id)
            {
                // …dalej.
                continue;
            }

            // …dla każdego wejścia pierwszego…
            foreach (Wire a in diagram.Wires.Where(wire => wire.To.ElementId == first.Id))
            {
                // …i każdego innego wejścia drugiego…
                foreach (Wire b in diagram.Wires.Where(wire => wire.To.ElementId == second.Id && wire != leaving[0]))
                {
                    // …dopasowanie.
                    yield return new RuleMatch(Id, [first.Id, second.Id, a.From.ElementId, b.From.ElementId]);
                }
            }
        }
    }

    /// <inheritdoc />
    // Zamienia dwa wejścia między sumatorami.
    public ReductionStep Apply(ReductionState state, RuleMatch match)
    {
        // Stan nie może być null.
        ArgumentNullException.ThrowIfNull(state);
        // Dopasowanie nie może być null.
        ArgumentNullException.ThrowIfNull(match);
        // Schemat.
        Diagram diagram = state.Diagram;
        // Pierwszy sumator.
        SumElement first = (SumElement)Find(diagram, match.ElementIds[0]);
        // Drugi.
        SumElement second = (SumElement)Find(diagram, match.ElementIds[1]);
        // Przewód między nimi.
        Wire link = diagram.Wires.Single(wire => wire.From == PortRef.Out(first.Id));
        // Wejście a pierwszego.
        Wire a = diagram.Wires.First(wire => wire.To.ElementId == first.Id && wire.From.ElementId == match.ElementIds[2]);
        // Wejście b drugiego.
        Wire b = diagram.Wires.First(wire => wire.To.ElementId == second.Id && wire != link && wire.From.ElementId == match.ElementIds[3]);
        // Czy przewód wchodzi z minusem (znaki się odwracają).
        bool flip = second.Inputs[link.To.Index].Sign == Sign.Minus;
        // Wejście a.
        SumInput inputA = first.Inputs[a.To.Index];
        // Wejście b.
        SumInput inputB = second.Inputs[b.To.Index];

        // Odłączamy oba.
        Diagram work = diagram.Disconnect(a.Id).Disconnect(b.Id);
        // Znak a w pierwszym.
        work = work.ReplaceElement(first with { Inputs = first.Inputs.SetItem(a.To.Index, inputA with { Sign = Combine(inputB.Sign, flip) }) });
        // Znak b w drugim.
        work = work.ReplaceElement(second with { Inputs = second.Inputs.SetItem(b.To.Index, inputB with { Sign = Combine(inputA.Sign, flip) }) });
        // Łączymy na krzyż.
        work = work.Connect(b.From, a.To).Connect(a.From, b.To);

        // Źródło a.
        Element sourceA = Find(diagram, a.From.ElementId);
        // Źródło b.
        Element sourceB = Find(diagram, b.From.ElementId);
        // Opis.
        RichTextBuilder description = new RichTextBuilder()
            .AddText("Zamieniamy wejścia ").AddReference(sourceA.Id, NodeLabel.Of(sourceA)).AddText(" i ").AddReference(sourceB.Id, NodeLabel.Of(sourceB))
            .AddText(" między węzłami ").AddReference(first.Id, NodeLabel.Number(first)).AddText(" i ").AddReference(second.Id, NodeLabel.Number(second)).AddText(".");
        // Wzór ogólny.
        MathNode general = new MathNode.Text("(x + a) + b = (x + b) + a");
        // Krok.
        return ReductionStepBuilder.Finish(this, state, match, state.WithDiagram(work), description, [general], [], [], [first.Id, second.Id]);
    }

    // Znak po ewentualnym odwróceniu.
    private static Sign Combine(Sign sign, bool flip) => flip ? (sign == Sign.Plus ? Sign.Minus : Sign.Plus) : sign;

    // Element o id.
    private static Element Find(Diagram diagram, string id) => diagram.Elements.First(element => element.Id == id);
}
