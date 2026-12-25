// Przestrzenie nazw algebry, układu i rozwiązań.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw przekształceń schematu.
namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>Series connection (docs/MATH.md §2.1): the output of a block goes only to another block, so they become one block <c>G = G1·G2</c>.</summary>
// Reguła: połączenie szeregowe G = G1·G2; realizuje IReductionRule.
public sealed class SeriesRule : IReductionRule
{
    /// <inheritdoc />
    // Id reguły.
    public string Id => "series";

    /// <inheritdoc />
    // Nazwa reguły.
    public string Title => "Połączenie szeregowe";

    /// <inheritdoc />
    // Szuka dwóch bloków jeden za drugim.
    public IEnumerable<RuleMatch> FindMatches(ReductionState state)
    {
        // Stan nie może być null.
        ArgumentNullException.ThrowIfNull(state);
        // Schemat.
        Diagram diagram = state.Diagram;
        // Dla każdego bloku…
        foreach (BlockElement first in diagram.Elements.OfType<BlockElement>())
        {
            // …przewody z wyjścia…
            Wire[] leaving = [.. diagram.Wires.Where(wire => wire.From == PortRef.Out(first.Id))];
            // …jeden, do bloku…
            if (leaving.Length == 1 && diagram.Elements.First(element => element.Id == leaving[0].To.ElementId) is BlockElement second && second.Id != first.Id)
            {
                // …dopasowanie.
                yield return new RuleMatch(Id, [first.Id, second.Id]);
            }
        }
    }

    /// <inheritdoc />
    // Zastępuje dwa bloki jednym.
    public ReductionStep Apply(ReductionState state, RuleMatch match)
    {
        // Stan nie może być null.
        ArgumentNullException.ThrowIfNull(state);
        // Dopasowanie nie może być null.
        ArgumentNullException.ThrowIfNull(match);
        // Schemat.
        Diagram diagram = state.Diagram;
        // Pierwszy blok.
        BlockElement first = (BlockElement)diagram.Elements.First(element => element.Id == match.ElementIds[0]);
        // Drugi blok.
        BlockElement second = (BlockElement)diagram.Elements.First(element => element.Id == match.ElementIds[1]);
        // Przewód do pierwszego.
        Wire? entering = diagram.Wires.FirstOrDefault(wire => wire.To == PortRef.In(first.Id));
        // Przewody z drugiego.
        Wire[] leaving = [.. diagram.Wires.Where(wire => wire.From == PortRef.Out(second.Id))];
        // Nazwa zastępcza.
        (string name, ReductionState named) = state.NextSubstituteName();
        // Iloczyn transmitancji.
        RationalFunction transfer = state.TransferOf(first.Id) * state.TransferOf(second.Id);

        // Bez obu bloków.
        Diagram without = diagram.RemoveElement(first.Id).RemoveElement(second.Id);
        // Nowy blok w miejscu pierwszego.
        BlockElement block = new(string.Empty, name, ResultPlacement.ReplacementPosition(diagram, [first.Id, second.Id]), null, first.Orientation);
        // Stawiamy.
        Diagram placed = ResultPlacement.Place(without, block, block.Position);
        // Postawiony.
        BlockElement created = placed.Elements.OfType<BlockElement>().Single(item => item.Name == name);
        // Łączymy…
        Diagram wired = placed;
        // …wejście…
        if (entering is not null)
        {
            // …do nowego.
            wired = wired.Connect(entering.From, PortRef.In(created.Id));
        }

        // Dla każdego wyjścia…
        foreach (Wire wire in leaving)
        {
            // …z nowego.
            wired = wired.Connect(PortRef.Out(created.Id), wire.To);
        }

        // Stan z transmitancją.
        ReductionState after = named.WithDiagram(wired).WithTransfer(created.Id, transfer, $"({state.TextOf(first.Id)})*({state.TextOf(second.Id)})");
        // Opis.
        RichTextBuilder description = new RichTextBuilder()
            .AddText("Bloki ").AddReference(first.Id, first.Name).AddText(" i ").AddReference(second.Id, second.Name)
            .AddText(" są połączone szeregowo: zastępujemy je blokiem ").AddReference(created.Id, name).AddText(".");
        // Wzór ogólny.
        MathNode general = MathNode.EquationOf(new MathNode.Text("G"), Product("G1", "G2"));
        // Podstawienie.
        MathNode substitution = MathNode.EquationOf(Name(name), Product(first.Name, second.Name));
        // Wynik.
        MathNode result = MathNode.EquationOf(Name(name), DisplayBuilder.FromRational(transfer));
        // Wzory.
        List<MathNode> formulas = [general, substitution];
        // Wynik inny niż podstawienie…
        if (TextFormatter.Format(result) != TextFormatter.Format(substitution))
        {
            // …dopisujemy.
            formulas.Add(result);
        }

        // Krok.
        return ReductionStepBuilder.Finish(this, state, match, after, description, formulas, [created.Id], [first.Id, second.Id], []);
    }

    // Symbol z nazwy.
    private static MathNode Name(string name) => MathNode.FromSymbol(new Symbol(name));

    // Iloczyn nazw.
    private static MathNode Product(string left, string right) => DisplayBuilder.FromExpr(ExprParser.Parse($"{left}*{right}").Value!);
}
