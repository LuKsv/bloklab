using BlokLab.Algebra;
using BlokLab.Engine.Mechanical;

namespace BlokLab.Engine.Tests.Mechanical;

/// <summary>
/// The model of a mechanical system (MEC-002): parts between points, the polymorphic force factor, the immutable operations and
/// the Polish messages of <see cref="MechanicalSystem.Validate"/>.
/// </summary>
public sealed class MechanicalSystemTests
{
    private static RationalFunction P(string name) => RationalFunction.Of(new Symbol(name));

    private static SpringPart Spring(string name, string left, string right) => new(name, left, right, P(name));

    private static DamperPart Damper(string name, string left, string right) => new(name, left, right, P(name));

    private static MassPart Mass(string name, string at) => new(name, at, P(name));

    /// <summary>Task 18 of the classes: h₁ — k — h₂ (mass m) — k — wall.</summary>
    internal static MechanicalSystem Task18 => MechanicalSystem.Of(
        [new SpringPart("k1", "h1", "h2", P("k")), new SpringPart("k2", "h2", MechanicalSystem.Wall, P("k")), Mass("m", "h2")],
        new MechanicalInput(MechanicalInputKind.Displacement, "h1", "h1"),
        [MechanicalOutput.DisplacementOf("h2")]);

    [Fact]
    public void TheForceFactor_IsPolymorphic()
    {
        TwoPointPart[] parts = [Spring("k", "x", "y"), Damper("b", "y", "0")];

        Assert.Equal([P("k"), P("b") * RationalFunction.Of(Symbol.S)], parts.Select(part => part.Coefficient));
        Assert.Equal([0, 1], parts.Select(part => part.Order));
        Assert.Equal(["sprężyna", "tłumik"], parts.Select(part => part.KindName));
        Assert.Equal("x", parts[0].Other("y"));
    }

    [Fact]
    public void Task18_IsCorrect_AndHasOneMovingPoint()
    {
        MechanicalSystem system = Task18;

        Assert.Empty(system.Validate());
        Assert.Equal(["h1", "h2"], system.Points);
        Assert.Equal(["h2"], system.MovingPoints);
        Assert.Equal("m", system.MassAt("h2")!.Name);
        Assert.Equal(["k1", "k2"], system.LinksOf("h2").Select(part => part.Name));
    }

    [Fact]
    public void AForceInput_LeavesItsPointMoving()
    {
        MechanicalSystem system = Task18.WithInput(new MechanicalInput(MechanicalInputKind.Force, "h2", "F"));

        Assert.Equal(["h1", "h2"], system.MovingPoints);
    }

    [Fact]
    public void TheOperations_ReturnNewSystems()
    {
        MechanicalSystem system = Task18;

        MechanicalSystem added = system.Add(Damper("b", "h2", "0"));
        MechanicalSystem removed = added.Remove("k1");
        MechanicalSystem replaced = removed.Replace("b", Damper("b", "h1", "h2"));

        Assert.Equal(3, system.Parts.Length);
        Assert.Equal(4, added.Parts.Length);
        Assert.Null(removed.Find("k1"));
        Assert.Equal("h1", ((TwoPointPart)replaced.Find("b")!).Left);
        Assert.Equal([MechanicalOutput.VelocityOf("h2")], system.WithOutputs(MechanicalOutput.VelocityOf("h2")).Outputs);
        Assert.Equal([MechanicalOutput.DisplacementOf("h2")], system.Outputs);
    }

    [Fact]
    public void TheOutputs_HaveLabelsAndNotation()
    {
        Assert.Equal(["y", "v_h", "φ", "F_k"], new[] { MechanicalOutput.DisplacementOf("y"), MechanicalOutput.VelocityOf("h"), MechanicalOutput.AngleAt("y", P("l")), MechanicalOutput.ForceIn("k") }.Select(output => output.Label));
        Assert.Equal("v(h)", MechanicalOutput.VelocityOf("h").Notation);
        Assert.Equal("F(k)", MechanicalOutput.ForceIn("k").Notation);
    }

    [Fact]
    public void AnEmptySystem_HasOneMessage()
    {
        string message = Assert.Single(MechanicalSystem.Empty.Validate());

        Assert.StartsWith("Układ jest pusty.", message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("duplicate", "Dwa elementy nazywają się „k1”.")]
    [InlineData("loop", "ma oba końce w punkcie „h2”")]
    [InlineData("wall mass", "stoi w punkcie „0”")]
    [InlineData("two masses", "W punkcie „h2” są dwie masy.")]
    [InlineData("no input", "Brak wejścia.")]
    [InlineData("input at wall", "Wejście nie może być na ścianie")]
    [InlineData("input alone", "Punkt wejścia „z” nie jest połączony")]
    [InlineData("motion into mass", "Punkt „h2” ma zadany ruch")]
    [InlineData("no output", "Brak wyjścia.")]
    [InlineData("unknown point", "Wyjście „q”: punkt „q” nie jest połączony")]
    [InlineData("unknown force", "nie ma sprężyny ani tłumika o nazwie „m”")]
    [InlineData("zero arm", "ramię l nie może być zerem")]
    public void EveryMistake_HasAPolishMessage(string mistake, string expected)
    {
        MechanicalSystem system = mistake switch
        {
            "duplicate" => Task18.Add(Spring("k1", "h2", "0")),
            "loop" => Task18.Add(Spring("k3", "h2", "h2")),
            "wall mass" => Task18.Add(Mass("m0", "0")),
            "two masses" => Task18.Add(Mass("m2", "h2")),
            "no input" => Task18.WithInput(null),
            "input at wall" => Task18.WithInput(new MechanicalInput(MechanicalInputKind.Force, "0", "F")),
            "input alone" => Task18.WithInput(new MechanicalInput(MechanicalInputKind.Force, "z", "F")),
            "motion into mass" => Task18.WithInput(new MechanicalInput(MechanicalInputKind.Displacement, "h2", "x")),
            "no output" => Task18.WithOutputs(),
            "unknown point" => Task18.WithOutputs(MechanicalOutput.DisplacementOf("q")),
            "unknown force" => Task18.WithOutputs(MechanicalOutput.ForceIn("m")),
            _ => Task18.WithOutputs(MechanicalOutput.AngleAt("h2", RationalFunction.Zero)),
        };

        Assert.Contains(system.Validate(), message => message.Contains(expected, StringComparison.Ordinal));
    }
}
