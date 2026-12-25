using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Electrical;

namespace BlokLab.Engine.Tests.Electrical;

/// <summary>The text of a circuit task (ELE-003): tasks 2–5 of the set, round trips, mistakes in Polish with the line.</summary>
public sealed class CircuitScriptTests
{
    private static CircuitTask Parse(string text)
    {
        CircuitTask? task = CircuitScript.Parse(text, out ImmutableArray<CircuitScriptError> errors);
        Assert.True(task is not null, string.Join("\n", errors.Select(error => $"{error.Line}: {error.Message}")));
        return task;
    }

    public const string Task2 = """
        # Zadanie 2: R szeregowo, wyjście na kondensatorze
        e 1 0
        R 1 2
        C 2 0
        e(t) = u0*(1 - e^(-t/(R*C)))
        wyjście: uC
        uC(0) = 0
        policz: równanie, odpowiedź
        """;

    public const string Task3 = """
        e 1 0
        C 1 2
        R 2 0
        e(t) = u0*e^(-t/(R*C))
        wyjście: u(R)
        """;

    public const string Task4 = """
        e 1 0
        L 1 2
        R 2 0
        e(t) = 5
        wyjście: u_R
        policz: równanie, transmitancja, odpowiedź
        """;

    public const string Task5 = """
        e 1 0
        C 1 2
        R 2 3
        L 3 0
        wyjście: uR
        policz: transmitancja, równania stanu
        """;

    [Fact]
    public void Task2_IsRead()
    {
        CircuitTask task = Parse(Task2);

        Assert.Equal(["e", "R", "C"], task.Circuit.Parts.Select(part => part.Name));
        Assert.IsType<CapacitorPart>(task.Circuit.Find("C"));
        Assert.Equal(CircuitOutput.VoltageOf("C"), task.Circuit.Output);
        Assert.Equal("e", task.Circuit.Input);
        Assert.Equal("u0 - u0*e^(-t/(C*R))", task.Forcing?.ToString());
        Assert.Equal(RationalFunction.Zero, task.InitialValue("C"));
        Assert.Equal(CircuitQuestion.Equation | CircuitQuestion.Response, task.Questions);
    }

    [Fact]
    public void Task3_HasTheDefaultQuestions_WithTheResponse()
    {
        CircuitTask task = Parse(Task3);

        Assert.Equal(CircuitQuestion.Equation | CircuitQuestion.Transfer | CircuitQuestion.Response, task.Questions);
        Assert.Equal(CircuitOutput.VoltageOf("R"), task.Circuit.Output);
    }

    [Fact]
    public void Task4And5_AreRead()
    {
        CircuitTask four = Parse(Task4);
        CircuitTask five = Parse(Task5);

        Assert.Equal("5", four.Forcing?.ToString());
        Assert.IsType<InductorPart>(four.Circuit.Find("L"));
        Assert.Null(five.Forcing);
        Assert.Equal(CircuitQuestion.Transfer | CircuitQuestion.StateSpace, five.Questions);
        Assert.Equal(4, five.Circuit.Parts.Length);
    }

    [Fact]
    public void ValuesAndInitialValues_AreRead()
    {
        CircuitTask task = Parse("""
            E1 1 0
            R1 1 2 10
            L1 2 3
            C1 3 0
            L1 = 1/2
            C1 = 0.25
            E1(t) = 1
            wyjście: i(L1)
            iL1(0+) = 2
            uC1(0⁻) = -1
            """);

        Assert.Equal(BlockValues.Parse("10"), Assert.IsType<ResistorPart>(task.Circuit.Find("R1")).Value);
        Assert.Equal(BlockValues.Parse("1/2"), Assert.IsType<InductorPart>(task.Circuit.Find("L1")).Value);
        Assert.Equal(BlockValues.Parse("1/4"), Assert.IsType<CapacitorPart>(task.Circuit.Find("C1")).Value);
        Assert.Equal(BlockValues.Parse("2"), task.InitialValue("L1"));
        Assert.Equal(BlockValues.Parse("-1"), task.InitialValue("C1"));
        Assert.Equal(CircuitOutput.CurrentOf("L1"), task.Circuit.Output);
    }

    public static TheoryData<string> Circuits() => new()
    {
        Task2, Task3, Task4, Task5,
        "e 1 0\nR 1 2\nL 2 0\nwyjście: uL",
        "e 1 0\nR1 1 2\nR2 2 0\nR1 = 2\nR2 = 3\nwyjście: u(R2)\ne(t) = 10",
        "e 1 0\nR 1 2\nC 2 0\nL 2 0\nwyjście: uC\npolicz: stan",
        "e 1 0\nR1 1 2\nC1 2 0\nR2 2 3\nC2 3 0\nwyjście: u(C2)",
        "j 1 0\nR 1 0\nC 1 0\nwyjście: uC\nj(t) = 2",
        "e 1 0\nL 1 2\nC 2 0\nwyjście: i(L)\niL(0) = 1\nuC(0) = 2\ne(t) = 0",
        "e 1 0\nR1 1 2\nR2 2 3\nC 3 0\nwyjście: u(2,0)",
        "e 1 0\nR 1 2\nL 2 3\nC 3 0\nwyjście: uC\nR = 1\nL = 1/2\nC = 1/4\ne(t) = sin(2t)",
        "E 1 0\nR 1 2\nC 2 0\nwejście: E\nwyjście: uC",
        "e 1 0\nC 1 2\nR 2 0\nwyjście: uR\ne(t) = t",
        "e 1 0\nR1 1 2\nR2 1 2\nC 2 0\nwyjście: uC\npolicz: transmitancja",
        "e 1 0\nR1 1 2\nL1 2 0\nR2 1 3\nC1 3 0\nwyjście: u(2,3)",
        "e1 1 0\ne2 3 0\nR1 1 2\nR2 2 3\nC 2 0\nwejście: e1\nwyjście: uC",
        "e 1 0\nR 1 2\nC 2 0\nwyjście: uC\ne(t) = 3*e^(-2t)\nuC(0) = 1",
        "e 1 0\nL1 1 2\nL2 2 0\nR 2 0\nwyjście: i(L2)",
        "e 1 0\nR 1 2\nC 2 0\nwyjście: i(R)\ne(t) = 1 - e^(-t)\npolicz: równanie, transmitancja, odpowiedź, stan",
    };

    [Theory]
    [MemberData(nameof(Circuits))]
    public void TheText_GoesThereAndBack(string text)
    {
        CircuitTask task = Parse(text);
        string printed = CircuitScript.Print(task);
        CircuitTask again = Parse(printed);

        Assert.Equal(printed, CircuitScript.Print(again));
        Assert.Equal(task.Circuit.Parts, again.Circuit.Parts);
        Assert.Equal(task.Circuit.Output, again.Circuit.Output);
        Assert.Equal(task.Circuit.InputSource?.Name, again.Circuit.InputSource?.Name);
        Assert.Equal(task.Forcing, again.Forcing);
        Assert.Equal(task.InitialValues, again.InitialValues);
        Assert.Equal(task.Questions, again.Questions);
    }

    public static TheoryData<string, int, string> Mistakes() => new()
    {
        { "e 1 0\nX1 1 0\nwyjście: uX1", 2, "Nie wiem, jaki to element „X1”" },
        { "e 1 0\nR 1 0\nR = abc+", 3, "Nie rozumiem wartości „abc+”" },
        { "e 1 0\nR 1 0\nC = 2\nwyjście: uR", 3, "Wartość dla „C”, ale takiego elementu nie ma" },
        { "e 1 0\nR 1 0\ne = 5\nwyjście: uR", 3, "„e” to źródło" },
        { "e 1 0\nR 1 0\nR = 0\nwyjście: uR", 3, "nie może być równa zero" },
        { "e 1 0\nR 1 0\ne(t) = 1 +\nwyjście: uR", 3, "Nie rozumiem wymuszenia" },
        { "e 1 0\nR 1 0\nf(t) = 1\nwyjście: uR", 3, "nie należy do żadnego źródła" },
        { "e 1 0\nR 1 0\ne(t) = 1\ne(t) = 2\nwyjście: uR", 4, "Wymuszenie jest wpisane drugi raz" },
        { "e 1 0\nR 1 0\nwyjście: napięcie", 3, "Nie rozumiem wyjścia „napięcie”" },
        { "e 1 0\nR 1 0\nwyjście: uR\npolicz: całkę", 4, "Nie wiem, co policzyć: „całkę”" },
        { "e 1 0\nR 1 0\nwyjście: uR\nwynik: 2", 4, "Nie znam słowa „wynik:”" },
        { "e 1 0\nR 1 0\nwyjście: uR\nuR(0) = 1", 4, "Warunek „uR(0)” nie pasuje" },
        { "e 1 0\nC 1 0\nwyjście: uC\nuC(0) = 1\nuC(0) = 2", 5, "jest wpisany dwa razy" },
        { "e 1 0\nR 1 0\nto nie jest obwód\nwyjście: uR", 3, "Nie rozumiem linii „to nie jest obwód”" },
        { "e 1 0\nR 1 2\nwyjście: uR", 0, "Węzeł 2 ma tylko jeden przewód" },
        { "e 5 0 2\nR 5 0\nwyjście: uR", 1, "Źródło „e” nie ma wartości" },
    };

    [Theory]
    [MemberData(nameof(Mistakes))]
    public void EveryMistake_HasItsLineAndAPolishMessage(string text, int line, string expected)
    {
        Assert.Null(CircuitScript.Parse(text, out ImmutableArray<CircuitScriptError> errors));
        Assert.Contains(errors, error => error.Line == line && error.Message.Contains(expected, StringComparison.Ordinal));
    }
}
