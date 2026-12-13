using System.Collections.Immutable;

namespace BlokLab.Engine.Circuits;

/// <summary>
/// A voltage divider as a list of branches between numbered nodes: node 0 is the ground, node 1 the input (the source voltage),
/// node 2 the output, and every junction inside a series connection gets the next number.
/// </summary>
public sealed class CircuitNetlist
{
    /// <summary>The ground.</summary>
    public const int Ground = 0;

    /// <summary>The node of the source.</summary>
    public const int Input = 1;

    /// <summary>The node where the output voltage is taken.</summary>
    public const int Output = 2;

    private CircuitNetlist(ImmutableArray<CircuitBranch> branches, int nodeCount)
    {
        Branches = branches;
        NodeCount = nodeCount;
    }

    /// <summary>The branches in the order of the circuit: the series arm first, then the shunt arm.</summary>
    public ImmutableArray<CircuitBranch> Branches { get; }

    /// <summary>The number of nodes, ground included.</summary>
    public int NodeCount { get; }

    /// <summary>The nodes whose voltage is unknown (not the ground and not the input), in increasing order.</summary>
    public ImmutableArray<int> Unknowns => [.. Enumerable.Range(Output, NodeCount - Output)];

    /// <summary>Expands the arms of a divider into branches: the series arm from the input to the output, the shunt arm from the output to the ground.</summary>
    public static CircuitNetlist From(DividerCircuit circuit)
    {
        ArgumentNullException.ThrowIfNull(circuit);
        List<CircuitBranch> branches = [];
        int next = Output + 1;
        Expand(circuit.Series, Input, Output);
        Expand(circuit.Shunt, Output, Ground);
        return new CircuitNetlist([.. branches], next);

        void Expand(CircuitElement element, int a, int b)
        {
            switch (element)
            {
                case SeriesConnection series:
                    int middle = next++;
                    Expand(series.Left, a, middle);
                    Expand(series.Right, middle, b);
                    break;
                case ParallelConnection parallel:
                    Expand(parallel.Left, a, b);
                    Expand(parallel.Right, a, b);
                    break;
                default:
                    branches.Add(new CircuitBranch(element.Describe(), a, b, element.Admittance));
                    break;
            }
        }
    }
}
