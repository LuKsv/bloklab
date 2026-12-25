// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>Builds deterministic, structurally valid block diagrams from a seed.</summary>
// Generator losowych schematów (ze stałym ziarnem).
public sealed class RandomDiagramGenerator
{
    // Generator liczb losowych.
    private readonly Random _random;
    // Ustawienia.
    private readonly RandomDiagramOptions _options;

    /// <summary>Creates a generator with the given seed and structure options.</summary>
    /// <param name="seed">Seed used for all generated choices.</param>
    /// <param name="options">Diagram size and feedback options, or the defaults.</param>
    /// <exception cref="ArgumentOutOfRangeException">An option describes an impossible diagram.</exception>
    // Konstruktor: ziarno i ustawienia.
    public RandomDiagramGenerator(int seed, RandomDiagramOptions? options = null)
    {
        // Ustawienia (domyślne, gdy brak).
        _options = options ?? new RandomDiagramOptions();
        // Brak bloków…
        if (_options.BlockCount < 1)
        {
            // …błąd.
            throw new ArgumentOutOfRangeException(nameof(options), "Schemat musi zawierać co najmniej jeden blok toru głównego.");
        }

        // Zła liczba pętli…
        if (_options.LoopCount < 0 || _options.LoopCount > _options.BlockCount)
        {
            // …błąd.
            throw new ArgumentOutOfRangeException(nameof(options), "Liczba pętli musi mieścić się od zera do liczby bloków toru głównego.");
        }

        // Zła liczba pętli zazębionych…
        if (_options.InterlockingLoopCount < 0 || _options.InterlockingLoopCount > _options.LoopCount)
        {
            // …błąd.
            throw new ArgumentOutOfRangeException(nameof(options), "Liczba pętli zazębionych musi mieścić się od zera do liczby pętli.");
        }

        // Generator z ziarnem.
        _random = new Random(seed);
    }

    /// <summary>Generates a diagram with a disturbance input, a forward path, and the requested feedback loops.</summary>
    // Losuje schemat.
    public Diagram Generate()
    {
        // Sumatorów tyle, ile pętli (co najmniej jeden).
        int sumCount = Math.Max(1, _options.LoopCount);
        // Budowniczy schematu.
        DiagramBuilder builder = new();
        // Wejście U.
        builder.Add(new InputElement("", "U", default));
        // Zakłócenie Z.
        builder.Add(new InputElement("", "Z", default));
        // Sumatory…
        for (int index = 1; index <= sumCount; index++)
        {
            // …S1, S2…
            builder.Add(new SumElement("", $"S{index}", default, [new SumInput(Sign.Plus, Side.Left)], Orientation.Right));
        }

        // Bloki toru głównego…
        for (int index = 1; index <= _options.BlockCount; index++)
        {
            // …G1, G2…
            builder.Add(new BlockElement("", $"G{index}", default, null, Orientation.Right));
        }

        // Wyjście Y.
        builder.Add(new OutputElement("", "Y", default));
        // Bloki sprzężeń…
        for (int index = 1; index <= _options.LoopCount; index++)
        {
            // …H1, H2…
            builder.Add(new BlockElement("", $"H{index}", default, null, Orientation.Right));
        }

        // U do S1.
        builder.Connect("U", "S1");
        // Z do S1 z losowym znakiem.
        builder.Connect("Z", "S1", NextSign());
        // Dla każdego sumatora…
        for (int index = 1; index <= sumCount; index++)
        {
            // …do jego bloku…
            builder.Connect($"S{index}", $"G{index}");
            // …nie ostatni…
            if (index < sumCount)
            {
                // …blok do następnego sumatora.
                builder.Connect($"G{index}", $"S{index + 1}");
            }
        }

        // Dalsze bloki…
        for (int index = sumCount + 1; index <= _options.BlockCount; index++)
        {
            // …szeregowo.
            builder.Connect($"G{index - 1}", $"G{index}");
        }

        // Ostatni blok do wyjścia.
        builder.Connect($"G{_options.BlockCount}", "Y");
        // Dla każdej pętli…
        for (int index = 1; index <= _options.LoopCount; index++)
        {
            // …źródło: ostatni blok (zazębione) albo losowy…
            int sourceBlock = index <= _options.InterlockingLoopCount
                ? _options.BlockCount
                : _random.Next(index, _options.BlockCount + 1);
            // …blok do H…
            builder.Connect($"G{sourceBlock}", $"H{index}");
            // …H do sumatora z losowym znakiem.
            builder.Connect($"H{index}", $"S{index}", NextSign());
        }

        // Gotowy schemat.
        return builder.Build();
    }

    // Losowy znak.
    private Sign NextSign() => _random.Next(2) == 0 ? Sign.Plus : Sign.Minus;
}
