// Biblioteki: kolekcje niezmienne, algebra i schemat.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;

// Przestrzeń nazw równań stanu.
namespace BlokLab.Engine.StateSpace;

/// <summary>
/// The state-space model of a block diagram for one input and one output. Every block gets its own controllable canonical realization
/// (so its state variables are the "integrators" of that block), and the sums and branches become exact algebraic relations between the block signals.
/// </summary>
// Równania stanu całego schematu.
public sealed class DiagramStateSpace
{
    // Konstruktor prywatny (obiekt z metody Of).
    private DiagramStateSpace(StateSpaceModel model, ImmutableArray<StateBlock> blocks, string inputName, string outputName, ImmutableArray<string> connections)
    {
        // Zapamiętujemy model.
        Model = model;
        // Bloki.
        Blocks = blocks;
        // Wejście.
        InputName = inputName;
        // Wyjście.
        OutputName = outputName;
        // Połączenia.
        Connections = connections;
    }

    /// <summary>The model; its single input is <see cref="InputName"/> and its single output is <see cref="OutputName"/>.</summary>
    // Model A, B, C, D.
    public StateSpaceModel Model { get; }

    /// <summary>The blocks in diagram order, with the position of their states.</summary>
    // Bloki ze stanami.
    public ImmutableArray<StateBlock> Blocks { get; }

    /// <summary>Name of the diagram input kept (other inputs are zero).</summary>
    // Nazwa wejścia.
    public string InputName { get; }

    /// <summary>Name of the diagram output.</summary>
    // Nazwa wyjścia.
    public string OutputName { get; }

    /// <summary>The wiring as text: what enters each block and the output, for example <c>u(G1) = R − y(G2)</c>.</summary>
    // Opisy połączeń.
    public ImmutableArray<string> Connections { get; }

    /// <summary>Builds the model for <paramref name="inputName"/> → <paramref name="outputName"/>.</summary>
    /// <exception cref="ArgumentException">A name is wrong, a block has no value or is improper, an input is unconnected, there is an algebraic loop, there is no dynamic block, or the order is too high. The message is in Polish.</exception>
    // Buduje równania stanu schematu.
    public static DiagramStateSpace Of(Diagram diagram, string inputName, string outputName)
    {
        // Schemat musi być podany.
        ArgumentNullException.ThrowIfNull(diagram);
        // Wejście musi być podane.
        ArgumentNullException.ThrowIfNull(inputName);
        // Wyjście musi być podane.
        ArgumentNullException.ThrowIfNull(outputName);
        // Wejście schematu.
        InputElement input = diagram.Elements.OfType<InputElement>().FirstOrDefault(e => e.Name == inputName)
            ?? throw new ArgumentException($"Schemat nie ma wejścia „{inputName}”.", nameof(inputName));
        // Wyjście schematu.
        OutputElement output = diagram.Elements.OfType<OutputElement>().FirstOrDefault(e => e.Name == outputName)
            ?? throw new ArgumentException($"Schemat nie ma wyjścia „{outputName}”.", nameof(outputName));
        // Bloki.
        BlockElement[] blocks = [.. diagram.Elements.OfType<BlockElement>()];
        // Brak bloków.
        if (blocks.Length == 0)
        {
            // Błąd.
            throw new ArgumentException("Schemat nie ma żadnego bloku, więc nie ma stanów do opisania.");
        }

        // Realization of every block; a pure gain has no states.
        List<StateBlock> described = [];
        // Części modelu dla bloków.
        List<(RationalFunction[,] A, RationalFunction[] B, RationalFunction[] C, RationalFunction D)> parts = [];
        // Liczba stanów.
        int states = 0;
        // Każdy blok.
        foreach (BlockElement block in blocks)
        {
            // Transmitancja bloku.
            RationalFunction transfer = BlockValues.Resolve(block, diagram);
            // Blok dynamiczny.
            if (transfer.Variables.Contains(Symbol.S) && !transfer.IsZero)
            {
                // Realizacja.
                StateSpaceModel realization;
                // Realizacja może się nie udać.
                try
                {
                    // Postać sterowalna.
                    realization = CanonicalRealization.Of(transfer, CanonicalForm.Controllable);
                }
                // Błąd realizacji.
                catch (ArgumentException exception)
                {
                    // Błąd z nazwą bloku.
                    throw new ArgumentException($"Blok „{block.Name}”: {exception.Message}", exception);
                }

                // Rząd.
                int n = realization.Order;
                // Macierz A bloku.
                RationalFunction[,] a = new RationalFunction[n, n];
                // Każdy wiersz.
                for (int r = 0; r < n; r++)
                {
                    // Każda kolumna.
                    for (int c = 0; c < n; c++)
                    {
                        // Element.
                        a[r, c] = realization.A[r, c];
                    }
                }

                // Części A, B, C, D bloku.
                parts.Add((a, [.. Enumerable.Range(0, n).Select(r => realization.B[r, 0])], [.. Enumerable.Range(0, n).Select(c => realization.C[0, c])], realization.D[0, 0]));
                // Opis bloku.
                described.Add(new StateBlock(block.Name, transfer, states, n));
                // Następne stany.
                states += n;
            }
            // Samo wzmocnienie.
            else
            {
                // Bez stanów, tylko D.
                parts.Add((new RationalFunction[0, 0], [], [], transfer));
                // Opis bez stanów.
                described.Add(new StateBlock(block.Name, transfer, -1, 0));
            }
        }

        // Brak stanów.
        if (states == 0)
        {
            // Błąd.
            throw new ArgumentException("Żaden blok nie jest dynamiczny (wszystkie są samymi wzmocnieniami), więc układ nie ma zmiennych stanu.");
        }

        // Za dużo stanów.
        if (states > StateSpaceModel.MaxOrder)
        {
            // Błąd.
            throw new ArgumentException($"Układ ma {states} zmiennych stanu, a rozwiązanie krok po kroku obsługuje najwyżej {StateSpaceModel.MaxOrder}.");
        }

        // Liczba bloków.
        int m = blocks.Length;
        // Numer każdego bloku.
        Dictionary<string, int> blockIndex = blocks.Select((block, index) => (block.Id, index)).ToDictionary(pair => pair.Id, pair => pair.index);
        // Zapamiętane sygnały.
        Dictionary<string, int[]> memo = [];
        // Sumatory w trakcie liczenia (wykrycie pętli).
        HashSet<string> visiting = [];

        // The signal leaving an element as a combination of the block outputs y_0..y_{m-1} and the input r (last place).
        int[] Signal(Element element)
        {
            // Już policzony.
            if (memo.TryGetValue(element.Id, out int[]? known))
            {
                // Wynik.
                return known;
            }

            // Współczynniki sygnału.
            int[] vector = new int[m + 1];
            // Rodzaj elementu.
            switch (element)
            {
                // Wejście.
                case InputElement selected:
                    // Jedynka dla wybranego wejścia.
                    vector[m] = selected.Id == input.Id ? 1 : 0;
                    // Koniec przypadku.
                    break;
                // Blok.
                case BlockElement:
                    // Wyjście bloku.
                    vector[blockIndex[element.Id]] = 1;
                    // Koniec przypadku.
                    break;
                // Sumator.
                case SumElement sum:
                    // Pętla bez bloku.
                    if (!visiting.Add(sum.Id))
                    {
                        // Błąd.
                        throw new ArgumentException($"Sumator „{sum.Name}” jest w pętli bez żadnego bloku, więc sygnał zależy sam od siebie. Wstaw blok w pętli.");
                    }

                    // Każde wejście sumatora.
                    for (int index = 0; index < sum.Inputs.Length; index++)
                    {
                        // Sygnał źródła.
                        int[] source = Signal(Source(sum.Id, index, $"sumatora „{sum.Name}”"));
                        // Każdy współczynnik.
                        for (int k = 0; k <= m; k++)
                        {
                            // Dodajemy ze znakiem.
                            vector[k] += sum.Inputs[index].Sign == Sign.Plus ? source[k] : -source[k];
                        }
                    }

                    // Koniec liczenia sumatora.
                    visiting.Remove(sum.Id);
                    // Koniec przypadku.
                    break;
                // Inny element.
                default:
                    // Błąd.
                    throw new ArgumentException($"Element „{element.Name}” nie może być źródłem sygnału.");
            }

            // Zapamiętujemy.
            memo[element.Id] = vector;
            // Wynik.
            return vector;
        }

        // Źródło wejścia elementu.
        Element Source(string elementId, int inputIndex, string what) =>
            diagram.SignalSource(elementId, inputIndex)
            ?? throw new ArgumentException($"Wejście {what} nie jest połączone. Połącz je ze źródłem sygnału.");

        // u = Sy·y + Sr·r for the blocks, and the output o = Oy·y + Or·r.
        RationalMatrix sy = Build(m, m, (r, c) => Signal(Source(blocks[r].Id, 0, $"bloku „{blocks[r].Name}”"))[c]);
        // Wejście bloków od wejścia zewnętrznego.
        RationalMatrix sr = Build(m, 1, (r, _) => Signal(Source(blocks[r].Id, 0, $"bloku „{blocks[r].Name}”"))[m]);
        // Sygnał wyjścia.
        int[] outputSignal = Signal(Source(output.Id, 0, $"wyjścia „{output.Name}”"));
        // Wyjście od bloków.
        RationalMatrix outY = Build(1, m, (_, c) => outputSignal[c]);
        // Wyjście od wejścia.
        RationalMatrix outR = Build(1, 1, (_, _) => outputSignal[m]);

        // Block-diagonal A, B, C, D.
        RationalMatrix bigA = BuildFunctions(states, states, (r, c) => Cell(parts, described, r, c, (part, i, j) => part.A[i, j]));
        // Macierz B blokowo-przekątna.
        RationalMatrix bigB = BuildFunctions(states, m, (r, c) => described[c].FirstState >= 0 && r >= described[c].FirstState && r < described[c].FirstState + described[c].Order ? parts[c].B[r - described[c].FirstState] : RationalFunction.Zero);
        // Macierz C blokowo-przekątna.
        RationalMatrix bigC = BuildFunctions(m, states, (r, c) => described[r].FirstState >= 0 && c >= described[r].FirstState && c < described[r].FirstState + described[r].Order ? parts[r].C[c - described[r].FirstState] : RationalFunction.Zero);
        // Macierz D przekątna.
        RationalMatrix bigD = BuildFunctions(m, m, (r, c) => r == c ? parts[r].D : RationalFunction.Zero);

        // Pętla przez wyrazy bezpośrednie: I − D·Sy.
        RationalMatrix loop = RationalMatrix.Identity(m) - (bigD * sy);
        // Pętla algebraiczna.
        if (loop.Determinant().IsZero)
        {
            // Błąd.
            throw new ArgumentException("W schemacie jest pętla algebraiczna: sygnał w pętli zależy od siebie natychmiast, bez żadnego członu dynamicznego. Wstaw w pętlę blok z opóźnieniem (na przykład 1/(s+1)).");
        }

        // Odwrotność.
        RationalMatrix inverse = loop.Inverse();
        // A całości.
        RationalMatrix a2 = bigA + (bigB * sy * inverse * bigC);
        // B całości.
        RationalMatrix b2 = (bigB * sy * inverse * bigD * sr) + (bigB * sr);
        // C całości.
        RationalMatrix c2 = outY * inverse * bigC;
        // D całości.
        RationalMatrix d2 = (outY * inverse * bigD * sr) + outR;

        // Opisy połączeń.
        ImmutableArray<string>.Builder lines = ImmutableArray.CreateBuilder<string>();
        // Nazwy sygnałów.
        string[] names = [.. blocks.Select(block => $"y({block.Name})"), inputName];
        // Każdy blok.
        for (int index = 0; index < m; index++)
        {
            // Wejście bloku.
            int[] row = Signal(Source(blocks[index].Id, 0, $"bloku „{blocks[index].Name}”"));
            // Opis.
            lines.Add($"u({blocks[index].Name}) = {Combination(row, names)}");
        }

        // Opis wyjścia.
        lines.Add($"{outputName} = {Combination(outputSignal, names)}");
        // Wynik.
        return new DiagramStateSpace(new StateSpaceModel(a2, b2, c2, d2), [.. described], inputName, outputName, lines.ToImmutable());
    }

    // Element macierzy blokowo-przekątnej.
    private static RationalFunction Cell(
        List<(RationalFunction[,] A, RationalFunction[] B, RationalFunction[] C, RationalFunction D)> parts,
        List<StateBlock> described,
        int row,
        int column,
        Func<(RationalFunction[,] A, RationalFunction[] B, RationalFunction[] C, RationalFunction D), int, int, RationalFunction> pick)
    {
        // Każdy blok.
        for (int index = 0; index < described.Count; index++)
        {
            // Blok.
            StateBlock block = described[index];
            // Komórka w bloku tego bloku.
            if (block.FirstState >= 0 && row >= block.FirstState && row < block.FirstState + block.Order && column >= block.FirstState && column < block.FirstState + block.Order)
            {
                // Element z części bloku.
                return pick(parts[index], row - block.FirstState, column - block.FirstState);
            }
        }

        // Poza blokami zero.
        return RationalFunction.Zero;
    }

    // Macierz z liczb całkowitych.
    private static RationalMatrix Build(int rows, int columns, Func<int, int, int> value) =>
        BuildFunctions(rows, columns, (r, c) => RationalFunction.Constant(value(r, c)));

    // Macierz z funkcji.
    private static RationalMatrix BuildFunctions(int rows, int columns, Func<int, int, RationalFunction> value) =>
        new(Enumerable.Range(0, rows).Select(r => Enumerable.Range(0, columns).Select(c => value(r, c))));

    // Kombinacja liniowa sygnałów jako tekst.
    private static string Combination(int[] coefficients, string[] names)
    {
        // Składniki.
        List<string> terms = [];
        // The external input first (U − y(G1) reads better than −y(G1) + U).
        foreach (int k in Enumerable.Range(0, coefficients.Length).OrderBy(index => index == coefficients.Length - 1 ? 0 : 1).ThenBy(index => index))
        {
            // Zero pomijamy.
            if (coefficients[k] == 0)
            {
                // Dalej.
                continue;
            }

            // Wartość bezwzględna z nazwą.
            string magnitude = Math.Abs(coefficients[k]) == 1 ? names[k] : $"{Math.Abs(coefficients[k])}·{names[k]}";
            // Znak.
            terms.Add(terms.Count == 0 ? (coefficients[k] < 0 ? "−" + magnitude : magnitude) : (coefficients[k] < 0 ? "− " : "+ ") + magnitude);
        }

        // Tekst albo 0.
        return terms.Count == 0 ? "0" : string.Join(" ", terms);
    }
}
