using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.StateSpace;

/// <summary>
/// The state-space model of a block diagram for one input and one output. Every block gets its own controllable canonical realization
/// (so its state variables are the "integrators" of that block), and the sums and branches become exact algebraic relations between the block signals.
/// </summary>
public sealed class DiagramStateSpace
{
    private DiagramStateSpace(StateSpaceModel model, ImmutableArray<StateBlock> blocks, string inputName, string outputName, ImmutableArray<string> connections)
    {
        Model = model;
        Blocks = blocks;
        InputName = inputName;
        OutputName = outputName;
        Connections = connections;
    }

    /// <summary>The model; its single input is <see cref="InputName"/> and its single output is <see cref="OutputName"/>.</summary>
    public StateSpaceModel Model { get; }

    /// <summary>The blocks in diagram order, with the position of their states.</summary>
    public ImmutableArray<StateBlock> Blocks { get; }

    /// <summary>Name of the diagram input kept (other inputs are zero).</summary>
    public string InputName { get; }

    /// <summary>Name of the diagram output.</summary>
    public string OutputName { get; }

    /// <summary>The wiring as text: what enters each block and the output, for example <c>u(G1) = R − y(G2)</c>.</summary>
    public ImmutableArray<string> Connections { get; }

    /// <summary>Builds the model for <paramref name="inputName"/> → <paramref name="outputName"/>.</summary>
    /// <exception cref="ArgumentException">A name is wrong, a block has no value or is improper, an input is unconnected, there is an algebraic loop, there is no dynamic block, or the order is too high. The message is in Polish.</exception>
    public static DiagramStateSpace Of(Diagram diagram, string inputName, string outputName)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        ArgumentNullException.ThrowIfNull(inputName);
        ArgumentNullException.ThrowIfNull(outputName);
        InputElement input = diagram.Elements.OfType<InputElement>().FirstOrDefault(e => e.Name == inputName)
            ?? throw new ArgumentException($"Schemat nie ma wejścia „{inputName}”.", nameof(inputName));
        OutputElement output = diagram.Elements.OfType<OutputElement>().FirstOrDefault(e => e.Name == outputName)
            ?? throw new ArgumentException($"Schemat nie ma wyjścia „{outputName}”.", nameof(outputName));
        BlockElement[] blocks = [.. diagram.Elements.OfType<BlockElement>()];
        if (blocks.Length == 0)
        {
            throw new ArgumentException("Schemat nie ma żadnego bloku, więc nie ma stanów do opisania.");
        }

        // Realization of every block; a pure gain has no states.
        List<StateBlock> described = [];
        List<(RationalFunction[,] A, RationalFunction[] B, RationalFunction[] C, RationalFunction D)> parts = [];
        int states = 0;
        foreach (BlockElement block in blocks)
        {
            RationalFunction transfer = BlockValues.Resolve(block, diagram);
            if (transfer.Variables.Contains(Symbol.S) && !transfer.IsZero)
            {
                StateSpaceModel realization;
                try
                {
                    realization = CanonicalRealization.Of(transfer, CanonicalForm.Controllable);
                }
                catch (ArgumentException exception)
                {
                    throw new ArgumentException($"Blok „{block.Name}”: {exception.Message}", exception);
                }

                int n = realization.Order;
                RationalFunction[,] a = new RationalFunction[n, n];
                for (int r = 0; r < n; r++)
                {
                    for (int c = 0; c < n; c++)
                    {
                        a[r, c] = realization.A[r, c];
                    }
                }

                parts.Add((a, [.. Enumerable.Range(0, n).Select(r => realization.B[r, 0])], [.. Enumerable.Range(0, n).Select(c => realization.C[0, c])], realization.D[0, 0]));
                described.Add(new StateBlock(block.Name, transfer, states, n));
                states += n;
            }
            else
            {
                parts.Add((new RationalFunction[0, 0], [], [], transfer));
                described.Add(new StateBlock(block.Name, transfer, -1, 0));
            }
        }

        if (states == 0)
        {
            throw new ArgumentException("Żaden blok nie jest dynamiczny (wszystkie są samymi wzmocnieniami), więc układ nie ma zmiennych stanu.");
        }

        if (states > StateSpaceModel.MaxOrder)
        {
            throw new ArgumentException($"Układ ma {states} zmiennych stanu, a rozwiązanie krok po kroku obsługuje najwyżej {StateSpaceModel.MaxOrder}.");
        }

        int m = blocks.Length;
        Dictionary<string, int> blockIndex = blocks.Select((block, index) => (block.Id, index)).ToDictionary(pair => pair.Id, pair => pair.index);
        Dictionary<string, int[]> memo = [];
        HashSet<string> visiting = [];

        // The signal leaving an element as a combination of the block outputs y_0..y_{m-1} and the input r (last place).
        int[] Signal(Element element)
        {
            if (memo.TryGetValue(element.Id, out int[]? known))
            {
                return known;
            }

            int[] vector = new int[m + 1];
            switch (element)
            {
                case InputElement selected:
                    vector[m] = selected.Id == input.Id ? 1 : 0;
                    break;
                case BlockElement:
                    vector[blockIndex[element.Id]] = 1;
                    break;
                case SumElement sum:
                    if (!visiting.Add(sum.Id))
                    {
                        throw new ArgumentException($"Sumator „{sum.Name}” jest w pętli bez żadnego bloku, więc sygnał zależy sam od siebie. Wstaw blok w pętli.");
                    }

                    for (int index = 0; index < sum.Inputs.Length; index++)
                    {
                        int[] source = Signal(Source(sum.Id, index, $"sumatora „{sum.Name}”"));
                        for (int k = 0; k <= m; k++)
                        {
                            vector[k] += sum.Inputs[index].Sign == Sign.Plus ? source[k] : -source[k];
                        }
                    }

                    visiting.Remove(sum.Id);
                    break;
                default:
                    throw new ArgumentException($"Element „{element.Name}” nie może być źródłem sygnału.");
            }

            memo[element.Id] = vector;
            return vector;
        }

        Element Source(string elementId, int inputIndex, string what) =>
            diagram.SignalSource(elementId, inputIndex)
            ?? throw new ArgumentException($"Wejście {what} nie jest połączone. Połącz je ze źródłem sygnału.");

        // u = Sy·y + Sr·r for the blocks, and the output o = Oy·y + Or·r.
        RationalMatrix sy = Build(m, m, (r, c) => Signal(Source(blocks[r].Id, 0, $"bloku „{blocks[r].Name}”"))[c]);
        RationalMatrix sr = Build(m, 1, (r, _) => Signal(Source(blocks[r].Id, 0, $"bloku „{blocks[r].Name}”"))[m]);
        int[] outputSignal = Signal(Source(output.Id, 0, $"wyjścia „{output.Name}”"));
        RationalMatrix outY = Build(1, m, (_, c) => outputSignal[c]);
        RationalMatrix outR = Build(1, 1, (_, _) => outputSignal[m]);

        // Block-diagonal A, B, C, D.
        RationalMatrix bigA = BuildFunctions(states, states, (r, c) => Cell(parts, described, r, c, (part, i, j) => part.A[i, j]));
        RationalMatrix bigB = BuildFunctions(states, m, (r, c) => described[c].FirstState >= 0 && r >= described[c].FirstState && r < described[c].FirstState + described[c].Order ? parts[c].B[r - described[c].FirstState] : RationalFunction.Zero);
        RationalMatrix bigC = BuildFunctions(m, states, (r, c) => described[r].FirstState >= 0 && c >= described[r].FirstState && c < described[r].FirstState + described[r].Order ? parts[r].C[c - described[r].FirstState] : RationalFunction.Zero);
        RationalMatrix bigD = BuildFunctions(m, m, (r, c) => r == c ? parts[r].D : RationalFunction.Zero);

        RationalMatrix loop = RationalMatrix.Identity(m) - (bigD * sy);
        if (loop.Determinant().IsZero)
        {
            throw new ArgumentException("W schemacie jest pętla algebraiczna: sygnał w pętli zależy od siebie natychmiast, bez żadnego członu dynamicznego. Wstaw w pętlę blok z opóźnieniem (na przykład 1/(s+1)).");
        }

        RationalMatrix inverse = loop.Inverse();
        RationalMatrix a2 = bigA + (bigB * sy * inverse * bigC);
        RationalMatrix b2 = (bigB * sy * inverse * bigD * sr) + (bigB * sr);
        RationalMatrix c2 = outY * inverse * bigC;
        RationalMatrix d2 = (outY * inverse * bigD * sr) + outR;

        ImmutableArray<string>.Builder lines = ImmutableArray.CreateBuilder<string>();
        string[] names = [.. blocks.Select(block => $"y({block.Name})"), inputName];
        for (int index = 0; index < m; index++)
        {
            int[] row = Signal(Source(blocks[index].Id, 0, $"bloku „{blocks[index].Name}”"));
            lines.Add($"u({blocks[index].Name}) = {Combination(row, names)}");
        }

        lines.Add($"{outputName} = {Combination(outputSignal, names)}");
        return new DiagramStateSpace(new StateSpaceModel(a2, b2, c2, d2), [.. described], inputName, outputName, lines.ToImmutable());
    }

    private static RationalFunction Cell(
        List<(RationalFunction[,] A, RationalFunction[] B, RationalFunction[] C, RationalFunction D)> parts,
        List<StateBlock> described,
        int row,
        int column,
        Func<(RationalFunction[,] A, RationalFunction[] B, RationalFunction[] C, RationalFunction D), int, int, RationalFunction> pick)
    {
        for (int index = 0; index < described.Count; index++)
        {
            StateBlock block = described[index];
            if (block.FirstState >= 0 && row >= block.FirstState && row < block.FirstState + block.Order && column >= block.FirstState && column < block.FirstState + block.Order)
            {
                return pick(parts[index], row - block.FirstState, column - block.FirstState);
            }
        }

        return RationalFunction.Zero;
    }

    private static RationalMatrix Build(int rows, int columns, Func<int, int, int> value) =>
        BuildFunctions(rows, columns, (r, c) => RationalFunction.Constant(value(r, c)));

    private static RationalMatrix BuildFunctions(int rows, int columns, Func<int, int, RationalFunction> value) =>
        new(Enumerable.Range(0, rows).Select(r => Enumerable.Range(0, columns).Select(c => value(r, c))));

    private static string Combination(int[] coefficients, string[] names)
    {
        List<string> terms = [];
        // The external input first (U − y(G1) reads better than −y(G1) + U).
        foreach (int k in Enumerable.Range(0, coefficients.Length).OrderBy(index => index == coefficients.Length - 1 ? 0 : 1).ThenBy(index => index))
        {
            if (coefficients[k] == 0)
            {
                continue;
            }

            string magnitude = Math.Abs(coefficients[k]) == 1 ? names[k] : $"{Math.Abs(coefficients[k])}·{names[k]}";
            terms.Add(terms.Count == 0 ? (coefficients[k] < 0 ? "−" + magnitude : magnitude) : (coefficients[k] < 0 ? "− " : "+ ") + magnitude);
        }

        return terms.Count == 0 ? "0" : string.Join(" ", terms);
    }
}
