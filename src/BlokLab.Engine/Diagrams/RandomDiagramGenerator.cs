namespace BlokLab.Engine.Diagrams;

/// <summary>Builds deterministic, structurally valid block diagrams from a seed.</summary>
public sealed class RandomDiagramGenerator
{
    private readonly Random _random;
    private readonly RandomDiagramOptions _options;

    /// <summary>Creates a generator with the given seed and structure options.</summary>
    /// <param name="seed">Seed used for all generated choices.</param>
    /// <param name="options">Diagram size and feedback options, or the defaults.</param>
    /// <exception cref="ArgumentOutOfRangeException">An option describes an impossible diagram.</exception>
    public RandomDiagramGenerator(int seed, RandomDiagramOptions? options = null)
    {
        _options = options ?? new RandomDiagramOptions();
        if (_options.BlockCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Schemat musi zawierać co najmniej jeden blok toru głównego.");
        }

        if (_options.LoopCount < 0 || _options.LoopCount > _options.BlockCount)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Liczba pętli musi mieścić się od zera do liczby bloków toru głównego.");
        }

        if (_options.InterlockingLoopCount < 0 || _options.InterlockingLoopCount > _options.LoopCount)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Liczba pętli zazębionych musi mieścić się od zera do liczby pętli.");
        }

        _random = new Random(seed);
    }

    /// <summary>Generates a diagram with a disturbance input, a forward path, and the requested feedback loops.</summary>
    public Diagram Generate()
    {
        int sumCount = Math.Max(1, _options.LoopCount);
        DiagramBuilder builder = new();
        builder.Add(new InputElement("", "U", default));
        builder.Add(new InputElement("", "Z", default));
        for (int index = 1; index <= sumCount; index++)
        {
            builder.Add(new SumElement("", $"S{index}", default, [new SumInput(Sign.Plus, Side.Left)], Orientation.Right));
        }

        for (int index = 1; index <= _options.BlockCount; index++)
        {
            builder.Add(new BlockElement("", $"G{index}", default, null, Orientation.Right));
        }

        builder.Add(new OutputElement("", "Y", default));
        for (int index = 1; index <= _options.LoopCount; index++)
        {
            builder.Add(new BlockElement("", $"H{index}", default, null, Orientation.Right));
        }

        builder.Connect("U", "S1");
        builder.Connect("Z", "S1", NextSign());
        for (int index = 1; index <= sumCount; index++)
        {
            builder.Connect($"S{index}", $"G{index}");
            if (index < sumCount)
            {
                builder.Connect($"G{index}", $"S{index + 1}");
            }
        }

        for (int index = sumCount + 1; index <= _options.BlockCount; index++)
        {
            builder.Connect($"G{index - 1}", $"G{index}");
        }

        builder.Connect($"G{_options.BlockCount}", "Y");
        for (int index = 1; index <= _options.LoopCount; index++)
        {
            int sourceBlock = index <= _options.InterlockingLoopCount
                ? _options.BlockCount
                : _random.Next(index, _options.BlockCount + 1);
            builder.Connect($"G{sourceBlock}", $"H{index}");
            builder.Connect($"H{index}", $"S{index}", NextSign());
        }

        return builder.Build();
    }

    private Sign NextSign() => _random.Next(2) == 0 ? Sign.Plus : Sign.Minus;
}
