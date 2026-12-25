// Kolekcje niezmienne; potem przestrzenie nazw wzorów i rozwiązań.
using System.Collections.Immutable;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// Merging summing junctions (docs/MATH.md §3.6): a junction whose output goes only to an input of another junction
/// is merged into it; its inputs join the other junction with their signs multiplied by the sign of that input.
/// </summary>
// Reguła: połączenie dwóch sumatorów w jeden; realizuje IReductionRule.
public sealed class SumMergeRule : IReductionRule
{
    // Kolejność wolnych stron wejść.
    private static readonly Side[] SideOrder = [Side.Left, Side.Top, Side.Bottom];

    /// <inheritdoc />
    // Id reguły.
    public string Id => "sum-merge";

    /// <inheritdoc />
    // Nazwa reguły.
    public string Title => "Połączenie sumatorów";

    /// <inheritdoc />
    // Szuka sumatora, którego wyjście idzie tylko do drugiego sumatora.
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
            // …jeden, do sumatora…
            if (leaving.Length == 1 && diagram.Elements.First(element => element.Id == leaving[0].To.ElementId) is SumElement second && second.Id != first.Id)
            {
                // …dopasowanie.
                yield return new RuleMatch(Id, [first.Id, second.Id]);
            }
        }
    }

    /// <inheritdoc />
    // Łączy dwa sumatory.
    public ReductionStep Apply(ReductionState state, RuleMatch match)
    {
        // Stan nie może być null.
        ArgumentNullException.ThrowIfNull(state);
        // Dopasowanie nie może być null.
        ArgumentNullException.ThrowIfNull(match);
        // Schemat.
        Diagram diagram = state.Diagram;
        // Pierwszy sumator.
        SumElement first = (SumElement)diagram.Elements.First(element => element.Id == match.ElementIds[0]);
        // Drugi.
        SumElement second = (SumElement)diagram.Elements.First(element => element.Id == match.ElementIds[1]);
        // Przewód między nimi.
        Wire link = diagram.Wires.Single(wire => wire.From == PortRef.Out(first.Id));
        // Numer wejścia drugiego.
        int at = link.To.Index;
        // Znak tego wejścia.
        Sign linkSign = second.Inputs[at].Sign;

        // New input list of the second junction: its own inputs, the merged ones in place of the link.
        List<SumInput> inputs = [];
        // Źródła wejść z nowymi numerami.
        List<(PortRef? From, int NewIndex)> sources = [];
        // Dla każdego wejścia drugiego…
        for (int index = 0; index < second.Inputs.Length; index++)
        {
            // …inne niż przewód łączący…
            if (index != at)
            {
                // …źródło…
                sources.Add((diagram.Wires.FirstOrDefault(wire => wire.To == PortRef.In(second.Id, index))?.From, inputs.Count));
                // …wejście zostaje…
                inputs.Add(second.Inputs[index]);
                // …dalej.
                continue;
            }

            // Na miejscu przewodu łączącego: wejścia pierwszego…
            for (int merged = 0; merged < first.Inputs.Length; merged++)
            {
                // …znak (odwrócony, gdy przewód z minusem)…
                Sign sign = linkSign == Sign.Plus ? first.Inputs[merged].Sign : Flip(first.Inputs[merged].Sign);
                // …źródło…
                sources.Add((diagram.Wires.FirstOrDefault(wire => wire.To == PortRef.In(first.Id, merged))?.From, inputs.Count));
                // …wejście na wolnej stronie.
                inputs.Add(new SumInput(sign, FreeSide(inputs, first.Inputs[merged].Side)));
            }
        }

        // Bez pierwszego sumatora.
        Diagram work = diagram.RemoveElement(first.Id);
        // Dla każdego starego przewodu do drugiego…
        foreach (Wire wire in diagram.Wires.Where(wire => wire.To.ElementId == second.Id && work.Wires.Any(item => item.Id == wire.Id)))
        {
            // …odłączamy.
            work = work.Disconnect(wire.Id);
        }

        // Drugi z nowymi wejściami.
        work = work.ReplaceElement(second with { Inputs = [.. inputs] });
        // Dla każdego źródła…
        foreach ((PortRef? from, int newIndex) in sources)
        {
            // …jest…
            if (from is PortRef source)
            {
                // …łączymy.
                work = work.Connect(source, PortRef.In(second.Id, newIndex));
            }
        }

        // Opis.
        RichTextBuilder description = new RichTextBuilder()
            .AddText("Łączymy węzły ").AddReference(first.Id, NodeLabel.Number(first)).AddText(" i ")
            .AddReference(second.Id, NodeLabel.Number(second)).AddText(" w jeden węzeł ").AddReference(second.Id, NodeLabel.Number(second))
            .AddText(" (znaki wejść zostają).");
        // Wzór ogólny.
        MathNode general = new MathNode.Text("(x ± a) ± b = x ± a ± b");
        // Nowy stan.
        ReductionState after = state.WithDiagram(work);
        // Krok.
        return ReductionStepBuilder.Finish(this, state, match, after, description, [general], [], [first.Id], [second.Id]);
    }

    // Znak przeciwny.
    private static Sign Flip(Sign sign) => sign == Sign.Plus ? Sign.Minus : Sign.Plus;

    // The wanted side when it is free; otherwise the first free one (the junction has three input sides).
    internal static Side FreeSide(List<SumInput> used, Side wanted)
    {
        // Chciana wolna…
        if (used.All(input => input.Side != wanted))
        {
            // …ona.
            return wanted;
        }

        // Inaczej pierwsza wolna…
        foreach (Side side in SideOrder)
        {
            // …wolna…
            if (used.All(input => input.Side != side))
            {
                // …ona.
                return side;
            }
        }

        // Wszystkie zajęte: chciana.
        return wanted;
    }
}
