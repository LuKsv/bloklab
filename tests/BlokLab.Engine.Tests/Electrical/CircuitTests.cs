using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Electrical;

namespace BlokLab.Engine.Tests.Electrical;

/// <summary>The model of a circuit (ELE-002): parts, operations returning new circuits, validation in Polish.</summary>
public sealed class CircuitTests
{
    private static RationalFunction V(string text) => BlockValues.Parse(text);

    // Task 2: e between 1 and 0, R between 1 and 2, C between 2 and 0, the output u_C.
    private static Circuit Task2() => Circuit.Of(
        [new VoltageSourcePart("e", 1, 0), new ResistorPart("R", 1, 2), new CapacitorPart("C", 2, 0)],
        CircuitOutput.VoltageOf("C"));

    [Fact]
    public void Task2_IsCorrect()
    {
        Circuit circuit = Task2();

        Assert.Empty(circuit.Validate());
        Assert.Equal([0, 1, 2], circuit.Nodes);
        Assert.Equal("e", circuit.InputSource?.Name);
        Assert.Equal("u_C", circuit.Output?.Label);
    }

    [Fact]
    public void TheImpedances_AreRsLAndOneOverSC()
    {
        Assert.Equal(V("R"), new ResistorPart("R", 1, 0).Impedance);
        Assert.Equal(V("s*L1"), new InductorPart("L1", 1, 0).Impedance);
        Assert.Equal(V("1/(s*C)"), new CapacitorPart("C", 1, 0).Impedance);
        Assert.Equal(V("2"), new ResistorPart("R1", 1, 0, V("2")).Impedance);
        Assert.Equal(V("2/s"), new CapacitorPart("C1", 1, 0, V("1/2")).Impedance);
    }

    [Fact]
    public void ThePartsKnowTheirKind()
    {
        CircuitPart[] parts = [new ResistorPart("R", 1, 0), new InductorPart("L", 1, 0), new CapacitorPart("C", 1, 0), new VoltageSourcePart("e", 1, 0), new CurrentSourcePart("j", 1, 0)];

        Assert.Equal(["rezystor", "cewka", "kondensator", "źródło napięcia", "źródło prądu"], parts.Select(part => part.KindName));
    }

    [Fact]
    public void AWrongPart_IsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ResistorPart("R", -1, 0));
        Assert.Throws<ArgumentException>(() => new ResistorPart(" ", 1, 0));
        ArgumentException zero = Assert.Throws<ArgumentException>(() => new CapacitorPart("C", 1, 0, RationalFunction.Zero));
        Assert.Contains("nie może być równa zero", zero.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheOperations_ReturnNewCircuits()
    {
        Circuit circuit = Task2();

        Circuit added = circuit.Add(new InductorPart("L", 2, 0));
        Circuit removed = added.Remove("L");
        Circuit replaced = circuit.Replace("R", new ResistorPart("R", 1, 2, V("2")));
        Circuit renamed = circuit.Replace("C", new CapacitorPart("C1", 2, 0));

        Assert.Equal(3, circuit.Parts.Length);
        Assert.Equal(4, added.Parts.Length);
        Assert.Equal(circuit.Parts, removed.Parts);
        Assert.Equal(V("2"), Assert.IsType<ResistorPart>(replaced.Find("R")).Value);
        Assert.Equal(V("R"), Assert.IsType<ResistorPart>(circuit.Find("R")).Value);
        Assert.Equal("C1", renamed.Output?.Part);
        Assert.Null(circuit.Remove("C").Output);
        Assert.Throws<ArgumentException>(() => circuit.Replace("X", new ResistorPart("X", 1, 2)));
        Assert.Equal(CircuitOutput.CurrentOf("R"), circuit.WithOutput(CircuitOutput.CurrentOf("R")).Output);
    }

    public static TheoryData<string, string> Mistakes() => new()
    {
        { "pusty", "Obwód jest pusty" },
        { "dwie nazwy", "Dwa elementy nazywają się „R”" },
        { "zwarty", "ma oba końce w tym samym węźle" },
        { "wisi", "Węzeł 3 ma tylko jeden przewód" },
        { "bez masy", "Obwód nie ma masy" },
        { "odcięty", "Element „R2” nie jest połączony z resztą obwodu" },
        { "pętla źródeł", "zamyka pętlę złożoną z samych źródeł napięcia" },
        { "bez źródła", "Obwód nie ma źródła" },
        { "dwa źródła", "Obwód ma kilka źródeł (e1, e2)" },
        { "złe wejście", "Wejście „R” nie jest źródłem" },
        { "bez wyjścia", "Nie wybrano wyjścia" },
        { "złe wyjście", "Wyjście wskazuje element „X”" },
        { "złe węzły wyjścia", "Wyjście u_15 wskazuje węzły" },
    };

    [Theory]
    [MemberData(nameof(Mistakes))]
    public void EveryMistake_HasAPolishMessage(string mistake, string expected)
    {
        Circuit good = Task2();
        Circuit circuit = mistake switch
        {
            "pusty" => Circuit.Empty,
            "dwie nazwy" => good.Add(new ResistorPart("R", 2, 0)),
            "zwarty" => good.Add(new ResistorPart("R2", 2, 2)),
            "wisi" => good.Add(new ResistorPart("R2", 2, 3)),
            "bez masy" => Circuit.Of([new VoltageSourcePart("e", 1, 2), new ResistorPart("R", 1, 2)], CircuitOutput.VoltageOf("R")),
            "odcięty" => good.Add(new ResistorPart("R2", 5, 6)).Add(new ResistorPart("R3", 5, 6)),
            "pętla źródeł" => good.Add(new VoltageSourcePart("e2", 1, 0)).WithInput("e"),
            "bez źródła" => Circuit.Of([new ResistorPart("R", 1, 0), new CapacitorPart("C", 1, 0)], CircuitOutput.VoltageOf("C")),
            "dwa źródła" => Circuit.Of([new VoltageSourcePart("e1", 1, 0), new ResistorPart("R", 1, 2), new VoltageSourcePart("e2", 2, 0)], CircuitOutput.VoltageOf("R")),
            "złe wejście" => good.WithInput("R"),
            "bez wyjścia" => good.WithOutput(null),
            "złe wyjście" => good.WithOutput(CircuitOutput.VoltageOf("X")),
            _ => good.WithOutput(CircuitOutput.Between(1, 5)),
        };

        Assert.Contains(circuit.Validate(), message => message.Contains(expected, StringComparison.Ordinal));
    }

    [Fact]
    public void Task5_SeriesRlc_IsCorrect_WithTheCurrentAsAnotherOutput()
    {
        Circuit circuit = Circuit.Of(
            [new VoltageSourcePart("e", 1, 0), new CapacitorPart("C", 1, 2), new ResistorPart("R", 2, 3), new InductorPart("L", 3, 0)],
            CircuitOutput.VoltageOf("R"));

        Assert.Empty(circuit.Validate());
        Assert.Empty(circuit.WithOutput(CircuitOutput.CurrentOf("L")).Validate());
        Assert.Empty(circuit.WithOutput(CircuitOutput.Between(2, 0)).Validate());
    }
}
