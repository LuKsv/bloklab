using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Mechanical;

namespace BlokLab.Engine.Tests.Mechanical;

/// <summary>
/// The text notation of a mechanical system (MEC-003): the tasks of the notebook, the round trip text → model → text and the Polish
/// messages with lines.
/// </summary>
public sealed class MechanicalScriptTests
{
    /// <summary>Task 18: h₁ — k — h₂ (mass m) — k — wall, h₁ = h₀·1(t).</summary>
    public const string Task18 = "k1 h1 h2 k\nk2 h2 0 k\nm h2\nwejście: h1\nh1(t) = h0\nwyjście: h2\n";

    /// <summary>Set, task 1: x — k — y — b — wall.</summary>
    public const string Set1 = "k x y\nb y 0\nwejście: x\nwyjście: y\n";

    /// <summary>Set, task 6: the rod, φ = y/l.</summary>
    public const string Set6 = "k x y\nb y 0\nwejście: x\nwyjście: φ(y, l)\n";

    /// <summary>Task 15 continued: a force on a mass with two springs and a damper.</summary>
    public const string Task15 = "k1 h 0 k\nk2 h 0 k\nb h 0\nm h\nwejście: F(h)\nwyjście: h\npolicz: transmitancja, stan\n";

    /// <summary>Task 3: two masses.</summary>
    public const string Task3 = "k h1 h2\nb h1 0\nm1 h1\nm2 h2\nwejście: F(h2)\nwyjście: h1, h2\npolicz: stan\n";

    /// <summary>The test, task 1: x — b — y — k — wall, the rod and the force of the spring.</summary>
    public const string Test1 = "b x y\nk y 0\nk = 3\nb = 12\nl = 2\nwejście: x\nx(t) = 2*t\nwyjście: φ(y, l), F(k)\n";

    /// <summary>The test, task 2: a velocity input.</summary>
    public const string Test2 = "b1 u h b\nb2 h 0 b\nm h\nwejście: v(u)\nv(t) = 2*e^(-t/2)\nwyjście: v(h)\n";

    /// <summary>The TMS task: G = 1/(ms² + 3bs + k).</summary>
    public const string Tms = "k h 0\nb1 h 0 b\nb2 h 0 2*b\nm h\nwejście: F(h)\nwyjście: h\n";

    /// <summary>Set, task 7: the vehicle.</summary>
    public const string Vehicle = "b h 0\nm h\nwejście: F(h)\nF(t) = F0\nwyjście: v(h)\n";

    public static TheoryData<string> Systems => new(
        Task18, Set1, Set6, Task15, Task3, Test1, Test2, Tms, Vehicle,
        "k 0 h\nm h\nwejście: F(h)\nwyjście: h\n",
        "b x h\nm h\nwejście: x\nwyjście: v(h)\n",
        "k1 x h1\nk2 h1 h2\nk3 h2 0\nm1 h1\nm2 h2\nwejście: x\nwyjście: h2\n",
        "k x y 1/2\nb y 0 3\nwejście: x\nx(t) = 1\nwyjście: y, F(b)\npolicz: odpowiedź\n",
        "k h 0\nb h 0\nm h 2\nwejście: F(h)\nwyjście: h, v(h)\npolicz: równanie, stan\n",
        "k x y\nk2 y z\nb z 0\nwejście: x\nwyjście: φ(z, 2*l)\n");

    private static MechanicalTask Parse(string text)
    {
        MechanicalTask? task = MechanicalScript.Parse(text, out ImmutableArray<MechanicalScriptError> errors);
        Assert.True(task is not null, string.Join("\n", errors.Select(error => $"{error.Line}: {error.Message}")));
        return task;
    }

    private static RationalFunction P(string name) => RationalFunction.Of(new Symbol(name));

    [Fact]
    public void Task18_ReadsTwoSpringsOfTheSameValue()
    {
        MechanicalTask task = Parse(Task18);

        Assert.Equal(["k1", "k2", "m"], task.System.Parts.Select(part => part.Name));
        Assert.All(task.System.Parts.OfType<SpringPart>(), spring => Assert.Equal(P("k"), spring.Value));
        Assert.Equal(new MechanicalInput(MechanicalInputKind.Displacement, "h1", "h1"), task.System.Input);
        Assert.Equal([MechanicalOutput.DisplacementOf("h2")], task.System.Outputs);
        Assert.NotNull(task.Forcing);
        Assert.Equal(MechanicalQuestion.Equation | MechanicalQuestion.Transfer | MechanicalQuestion.Response, task.Questions);
    }

    [Fact]
    public void Test1_SubstitutesTheParameters_IntoTheArm()
    {
        MechanicalTask task = Parse(Test1);

        Assert.Equal([(RationalFunction)12, 3], task.System.Parts.Select(part => part.Value));
        Assert.Equal([MechanicalOutput.AngleAt("y", 2), MechanicalOutput.ForceIn("k")], task.System.Outputs);
    }

    [Fact]
    public void TheVelocityAndTheForceInputs_HaveTheirNames()
    {
        Assert.Equal(new MechanicalInput(MechanicalInputKind.Velocity, "u", "v"), Parse(Test2).System.Input);
        Assert.Equal(new MechanicalInput(MechanicalInputKind.Force, "h", "F"), Parse(Vehicle).System.Input);
        Assert.Equal(P("b") * 2, Parse(Tms).System.Find("b2")!.Value);
    }

    [Fact]
    public void AForcingWithoutAnInput_SetsTheMotionOfItsPoint()
    {
        MechanicalTask task = Parse("k x y\nb y 0\nx(t) = 1\nwyjście: y\n");

        Assert.Equal(new MechanicalInput(MechanicalInputKind.Displacement, "x", "x"), task.System.Input);
    }

    [Fact]
    public void ZeroInitialValuesAndComments_AreAccepted()
    {
        MechanicalTask task = Parse("# zadanie\nk x y // sprężyna\nb y 0\nwejście: x\nwyjście: y\ny(0) = 0\n");

        Assert.Equal(2, task.System.Parts.Length);
    }

    [Theory]
    [MemberData(nameof(Systems))]
    public void TheRoundTrip_KeepsTheTask(string text)
    {
        MechanicalTask task = Parse(text);
        string printed = MechanicalScript.Print(task);
        MechanicalTask again = Parse(printed);

        Assert.Equal(task.System.Parts, again.System.Parts);
        Assert.Equal(task.System.Input, again.System.Input);
        Assert.Equal(task.System.Outputs, again.System.Outputs);
        Assert.Equal(task.Forcing, again.Forcing);
        Assert.Equal(task.Questions, again.Questions);
        Assert.Equal(printed, MechanicalScript.Print(again));
    }

    [Theory]
    [InlineData("k x y\nb y 0\nr y 0\nwejście: x\nwyjście: y", 3, "nazwa zaczyna się od k, b albo m")]
    [InlineData("k x\nwejście: x\nwyjście: y", 1, "potrzebuje dwóch punktów")]
    [InlineData("m\nwejście: x\nwyjście: y", 1, "Masa „m” potrzebuje punktu")]
    [InlineData("k x y 3+\nwejście: x\nwyjście: y", 1, "Nie rozumiem wartości „3+”")]
    [InlineData("k x y\nb y 0\nwejście: x\nwejście: y\nwyjście: y", 4, "Wejście jest wpisane drugi raz")]
    [InlineData("k x y\nb y 0\nwejście: 2+x\nwyjście: y", 3, "Nie rozumiem wejścia")]
    [InlineData("k x y\nb y 0\nwejście: x\nwyjście: a+b", 4, "Nie rozumiem wyjścia „a+b”")]
    [InlineData("k x y\nb y 0\nwejście: x\nwyjście: y\npolicz: całkę", 5, "Nie wiem, co policzyć: „całkę”")]
    [InlineData("k x y\nb y 0\nwejście: x\nwyjście: y\ny(0) = 1", 5, "zerowych warunkach początkowych")]
    [InlineData("k x y\nb y 0\nwejście: x\nz(t) = 1\nwyjście: y", 4, "nie pasuje do wejścia „x”")]
    [InlineData("k x y\nb y 0\nq = 3\nwejście: x\nwyjście: y", 3, "nie ma takiego elementu ani parametru")]
    [InlineData("k x y\nb y 0\nk = 0\nwejście: x\nwyjście: y", 3, "nie może być równa zero")]
    [InlineData("k x y\nb y 0\nwejście: x\nx(t) = 1\nx(t) = 2\nwyjście: y", 5, "Wymuszenie jest wpisane drugi raz")]
    [InlineData("k x y\nb y 0\nwyjście: y", 0, "Brak wejścia.")]
    [InlineData("pole: 3\nk x y", 1, "Nie znam słowa „pole:”")]
    public void AWrongNotation_HasAPolishMessageAtItsLine(string text, int line, string expected)
    {
        MechanicalTask? task = MechanicalScript.Parse(text, out ImmutableArray<MechanicalScriptError> errors);

        Assert.Null(task);
        Assert.Contains(errors, error => error.Line == line && error.Message.Contains(expected, StringComparison.Ordinal));
    }
}
