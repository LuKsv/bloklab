using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>Series connection (docs/MATH.md §2.1): the output of a block goes only to another block, so they become one block <c>G = G1·G2</c>.</summary>
public sealed class SeriesRule : IReductionRule
{
    /// <inheritdoc />
    public string Id => "series";

    /// <inheritdoc />
    public string Title => "Połączenie szeregowe";

    /// <inheritdoc />
    public IEnumerable<RuleMatch> FindMatches(ReductionState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        Diagram diagram = state.Diagram;
        foreach (BlockElement first in diagram.Elements.OfType<BlockElement>())
        {
            Wire[] leaving = [.. diagram.Wires.Where(wire => wire.From == PortRef.Out(first.Id))];
            if (leaving.Length == 1 && diagram.Elements.First(element => element.Id == leaving[0].To.ElementId) is BlockElement second && second.Id != first.Id)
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
        BlockElement first = (BlockElement)diagram.Elements.First(element => element.Id == match.ElementIds[0]);
        BlockElement second = (BlockElement)diagram.Elements.First(element => element.Id == match.ElementIds[1]);
        Wire? entering = diagram.Wires.FirstOrDefault(wire => wire.To == PortRef.In(first.Id));
        Wire[] leaving = [.. diagram.Wires.Where(wire => wire.From == PortRef.Out(second.Id))];
        (string name, ReductionState named) = state.NextSubstituteName();
        RationalFunction transfer = state.TransferOf(first.Id) * state.TransferOf(second.Id);

        Diagram without = diagram.RemoveElement(first.Id).RemoveElement(second.Id);
        BlockElement block = new(string.Empty, name, ResultPlacement.ReplacementPosition(diagram, [first.Id, second.Id]), null, first.Orientation);
        Diagram placed = ResultPlacement.Place(without, block, block.Position);
        BlockElement created = placed.Elements.OfType<BlockElement>().Single(item => item.Name == name);
        Diagram wired = placed;
        if (entering is not null)
        {
            wired = wired.Connect(entering.From, PortRef.In(created.Id));
        }

        foreach (Wire wire in leaving)
        {
            wired = wired.Connect(PortRef.Out(created.Id), wire.To);
        }

        ReductionState after = named.WithDiagram(wired).WithTransfer(created.Id, transfer, $"({state.TextOf(first.Id)})*({state.TextOf(second.Id)})");
        RichTextBuilder description = new RichTextBuilder()
            .AddText("Wyjście bloku ").AddReference(first.Id, first.Name)
            .AddText(" idzie tylko do bloku ").AddReference(second.Id, second.Name)
            .AddText(", więc łączymy je szeregowo w jeden blok ").AddReference(created.Id, name).AddText(".");
        MathNode general = MathNode.EquationOf(new MathNode.Text("G"), Product("G1", "G2"));
        MathNode substitution = MathNode.EquationOf(Name(name), Product(first.Name, second.Name));
        MathNode result = MathNode.EquationOf(Name(name), DisplayBuilder.FromRational(transfer));
        List<MathNode> formulas = [general, substitution];
        if (TextFormatter.Format(result) != TextFormatter.Format(substitution))
        {
            formulas.Add(result);
        }

        return ReductionStepBuilder.Finish(this, state, match, after, description, formulas, [created.Id], [first.Id, second.Id], []);
    }

    private static MathNode Name(string name) => MathNode.FromSymbol(new Symbol(name));

    private static MathNode Product(string left, string right) => DisplayBuilder.FromExpr(ExprParser.Parse($"{left}*{right}").Value!);
}
