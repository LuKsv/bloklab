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
    private ReductionState(Diagram diagram, ImmutableDictionary<string, RationalFunction> transfers, int substituteCount)
    {
        Diagram = diagram;
        Transfers = transfers;
        SubstituteCount = substituteCount;
    }

    /// <summary>The diagram at this point of the reduction.</summary>
    public Diagram Diagram { get; }

    /// <summary>Transfer function of each block, by block id, in atoms of the original blocks.</summary>
    public ImmutableDictionary<string, RationalFunction> Transfers { get; }

    /// <summary>How many replacement names <c>G_z…</c> have been given so far; names are never reused.</summary>
    public int SubstituteCount { get; }

    /// <summary>Starts a reduction of a diagram: every block is its own atom, named like the block.</summary>
    public static ReductionState Start(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ImmutableDictionary<string, RationalFunction> transfers = diagram.Elements.OfType<BlockElement>()
            .ToImmutableDictionary(block => block.Id, block => RationalFunction.Of(new Symbol(block.Name)), StringComparer.Ordinal);
        return new ReductionState(diagram, transfers, 0);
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
        RationalFunction? result = MasonSolver.Solve(Diagram, input, output).Result;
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

    /// <summary>The same reduction with another diagram; transfers of blocks that are gone are dropped.</summary>
    public ReductionState WithDiagram(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        HashSet<string> ids = [.. diagram.Elements.OfType<BlockElement>().Select(block => block.Id)];
        ImmutableDictionary<string, RationalFunction> kept = Transfers.Where(pair => ids.Contains(pair.Key)).ToImmutableDictionary(StringComparer.Ordinal);
        return new ReductionState(diagram, kept, SubstituteCount);
    }

    /// <summary>The same reduction with the transfer function of a block set (a new or a replaced block).</summary>
    public ReductionState WithTransfer(string blockId, RationalFunction transfer)
    {
        ArgumentNullException.ThrowIfNull(blockId);
        ArgumentNullException.ThrowIfNull(transfer);
        return new ReductionState(Diagram, Transfers.SetItem(blockId, transfer), SubstituteCount);
    }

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

        return (name, new ReductionState(Diagram, Transfers, number));
    }
}
