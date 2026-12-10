using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Diagrams.Reduction;

/// <summary>
/// The state of a step-by-step reduction: the current diagram, the transfer function of every block written in the
/// atoms of the original blocks (the original block <c>G1</c> is the atom <c>G1</c>; <c>G_z1</c> made of <c>G1</c> and
/// <c>G2</c> is <c>G1·G2</c>), and the counter of replacement-block names. Values are substituted only at the end.
/// </summary>
public sealed record ReductionState
{
    private ReductionState(Diagram diagram, ImmutableDictionary<string, RationalFunction> transfers, int substituteCount, ImmutableDictionary<string, string> definitions)
    {
        Definitions = definitions;
        Diagram = diagram;
        Transfers = transfers;
        SubstituteCount = substituteCount;
    }

    /// <summary>The diagram at this point of the reduction.</summary>
    public Diagram Diagram { get; }

    /// <summary>Transfer function of each block, by block id, in atoms of the original blocks.</summary>
    public ImmutableDictionary<string, RationalFunction> Transfers { get; }

    /// <summary>
    /// How each replacement block was built from its operands, each written as its simplified transfer function, for example
    /// <c>(G1)/(1 + (G1)*(H1))</c>; used to show the last step. Original blocks are not listed.
    /// </summary>
    public ImmutableDictionary<string, string> Definitions { get; }

    /// <summary>How many replacement names <c>G_z…</c> have been given so far; names are never reused.</summary>
    public int SubstituteCount { get; }

    /// <summary>Starts a reduction of a diagram: every block is its own atom, named like the block.</summary>
    public static ReductionState Start(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ImmutableDictionary<string, RationalFunction> transfers = diagram.Elements.OfType<BlockElement>()
            .ToImmutableDictionary(block => block.Id, block => RationalFunction.Of(new Symbol(block.Name)), StringComparer.Ordinal);
        return new ReductionState(diagram, transfers, 0, ImmutableDictionary<string, string>.Empty);
    }

    /// <summary>
    /// Gives every summing junction and pickoff that has no number yet the next one (1, 2, 3, … from the left to the right,
    /// then from the top), so steps and drawings can speak of "węzeł 3"; numbers already given are kept.
    /// </summary>
    internal static Diagram NumberNodes(Diagram diagram)
    {
        Element[] unnumbered =
        [
            .. diagram.Elements
                .Where(element => element is SumElement or BranchElement && Naming.NodeNumber(element.Name) is null)
                .OrderBy(element => element.Position.X).ThenBy(element => element.Position.Y).ThenBy(element => element.Id, StringComparer.Ordinal),
        ];
        foreach (Element element in unnumbered)
        {
            string name = Naming.NextNodeName(diagram);
            diagram = diagram.ReplaceElement(element switch
            {
                SumElement sum => sum with { Name = name },
                BranchElement branch => branch with { Name = name },
                _ => element,
            });
        }

        return diagram;
    }

    /// <summary>The transfer function of a block in atoms of the original blocks.</summary>
    /// <exception cref="ArgumentException">There is no such block.</exception>
    public RationalFunction TransferOf(string blockId) =>
        Transfers.TryGetValue(blockId, out RationalFunction? transfer)
            ? transfer
            : throw new ArgumentException($"No block {blockId}.", nameof(blockId));

    /// <summary>
    /// The transfer function from an input to an output of the current diagram in atoms of the original blocks: Mason's
    /// result with every block replaced by its transfer function. Null when the system is singular. Equal before and
    /// after every step of a correct reduction.
    /// </summary>
    public RationalFunction? TransferFunction(string input, string output)
    {
        RationalFunction? result = SolveMason(input, output).Result;
        if (result is null)
        {
            return null;
        }

        Dictionary<Symbol, RationalFunction> blocks = [];
        foreach (BlockElement block in Diagram.Elements.OfType<BlockElement>())
        {
            blocks[new Symbol(block.Name)] = TransferOf(block.Id);
        }

        return result.SubstituteAll(blocks);
    }

    // Other outputs do not influence the transfer; a state right after the superposition may leave one of them unconnected,
    // which makes the whole diagram invalid, so then the transfer is taken from the diagram with only the chosen output.
    private MasonResult SolveMason(string input, string output)
    {
        try
        {
            return MasonSolver.Solve(Diagram, input, output);
        }
        catch (DiagramException) when (Diagram.Elements.OfType<OutputElement>().Count() > 1)
        {
            return MasonSolver.Solve(Diagram.WithOnlyOutput(output).Diagram, input, output);
        }
    }

    /// <summary>The same reduction with another diagram; transfers of blocks that are gone are dropped.</summary>
    public ReductionState WithDiagram(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        HashSet<string> ids = [.. diagram.Elements.OfType<BlockElement>().Select(block => block.Id)];
        ImmutableDictionary<string, RationalFunction> kept = Transfers.Where(pair => ids.Contains(pair.Key)).ToImmutableDictionary(StringComparer.Ordinal);
        return new ReductionState(diagram, kept, SubstituteCount, Definitions.Where(pair => kept.ContainsKey(pair.Key)).ToImmutableDictionary(StringComparer.Ordinal));
    }

    /// <summary>The same reduction with the transfer function of a block set (a new or a replaced block).</summary>
    /// <param name="blockId">Block id.</param>
    /// <param name="transfer">Its transfer function in atoms.</param>
    /// <param name="definition">How it was built, unsimplified (see <see cref="Definitions"/>); none when null.</param>
    public ReductionState WithTransfer(string blockId, RationalFunction transfer, string? definition = null)
    {
        ArgumentNullException.ThrowIfNull(blockId);
        ArgumentNullException.ThrowIfNull(transfer);
        return new ReductionState(Diagram, Transfers.SetItem(blockId, transfer), SubstituteCount, definition is null ? Definitions.Remove(blockId) : Definitions.SetItem(blockId, definition));
    }

    /// <summary>The transfer function of a block, simplified, as text such as <c>G1*G2/(1 + G1*G2)</c> (the name for an original block).</summary>
    public string TextOf(string blockId) =>
        BlokLab.Algebra.Display.TextFormatter.Format(BlokLab.Algebra.Display.DisplayBuilder.FromRational(TransferOf(blockId)));

    /// <summary>
    /// The next replacement name <c>G_z1</c>, <c>G_z2</c>, … in order of creation, skipping names that elements already
    /// have, and the state that has counted it.
    /// </summary>
    public (string Name, ReductionState State) NextSubstituteName()
    {
        HashSet<string> used = [.. Diagram.Elements.Select(element => element.Name)];
        int number = SubstituteCount;
        string name;
        do
        {
            number++;
            name = $"G_z{number}";
        }
        while (used.Contains(name));

        return (name, new ReductionState(Diagram, Transfers, number, Definitions));
    }
}
