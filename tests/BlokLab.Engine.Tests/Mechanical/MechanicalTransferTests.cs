using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Engine.Mechanical;

namespace BlokLab.Engine.Tests.Mechanical;

/// <summary>
/// The transfer functions of the notebook tasks (MEC-004, docs/STYL.md §6) from the point equations solved by Cramer's rule, and
/// the agreement with the second method (eliminating the points one after another).
/// </summary>
public sealed class MechanicalTransferTests
{
    private static readonly RationalFunction S = RationalFunction.Of(Symbol.S);

    private static RationalFunction P(string name) => RationalFunction.Of(new Symbol(name));

    private static MechanicalTransfer Transfer(string text)
    {
        MechanicalTask? task = MechanicalScript.Parse(text, out ImmutableArray<MechanicalScriptError> errors);
        Assert.True(task is not null, string.Join("\n", errors.Select(error => $"{error.Line}: {error.Message}")));
        return MechanicalTransfer.Of(task.System)!;
    }

    [Fact]
    public void Task18_HasTwoSprings_AtTheMass()
    {
        Assert.Equal(P("k") / ((P("m") * S * S) + (2 * P("k"))), Transfer(MechanicalScriptTests.Task18).Transfer);
    }

    [Fact]
    public void Set1_HasThePlusSign()
    {
        Assert.Equal(P("k") / ((P("b") * S) + P("k")), Transfer(MechanicalScriptTests.Set1).Transfer);
    }

    [Fact]
    public void Set6_TheAngle_IsDividedByTheArm()
    {
        Assert.Equal(P("k") / ((P("b") * P("l") * S) + (P("k") * P("l"))), Transfer(MechanicalScriptTests.Set6).Transfer);
    }

    [Fact]
    public void Task15_IsOneOverTheDenominator()
    {
        Assert.Equal(1 / ((P("m") * S * S) + (P("b") * S) + (2 * P("k"))), Transfer(MechanicalScriptTests.Task15).Transfer);
    }

    [Fact]
    public void Task3_TwoMasses_HaveTheCommonDeterminant()
    {
        RationalFunction delta = (((P("m1") * S * S) + (P("b") * S) + P("k")) * ((P("m2") * S * S) + P("k"))) - (P("k") * P("k"));

        MechanicalTransfer transfer = Transfer(MechanicalScriptTests.Task3);

        Assert.Equal([P("k") / delta, ((P("m1") * S * S) + (P("b") * S) + P("k")) / delta], transfer.Outputs);
    }

    [Fact]
    public void Test1_TheAngleAndTheForceOfTheSpring()
    {
        MechanicalTransfer transfer = Transfer("b x y\nk 0 y\nk = 3\nb = 12\nl = 2\nwejście: x\nwyjście: φ(y, l), F(k)\n");

        Assert.Equal([2 * S / ((4 * S) + 1), 12 * S / ((4 * S) + 1)], transfer.Outputs);
    }

    [Fact]
    public void Test2_TheVelocities()
    {
        Assert.Equal(P("b") / ((P("m") * S) + (2 * P("b"))), Transfer(MechanicalScriptTests.Test2).Transfer);
    }

    [Fact]
    public void Tms_AndTheVehicle()
    {
        Assert.Equal(1 / ((P("m") * S * S) + (3 * P("b") * S) + P("k")), Transfer(MechanicalScriptTests.Tms).Transfer);
        Assert.Equal(1 / ((P("m") * S) + P("b")), Transfer(MechanicalScriptTests.Vehicle).Transfer);
    }

    [Fact]
    public void TheWallAndTheKnownPoint_HaveTheirDisplacements()
    {
        MechanicalTransfer transfer = Transfer(MechanicalScriptTests.Test2);

        Assert.Equal(RationalFunction.Zero, transfer.DisplacementOf("0"));
        Assert.Equal(1 / S, transfer.DisplacementOf("u"));
    }

    [Fact]
    public void AFreePointWithoutAMass_HasNoSingleSolution()
    {
        MechanicalSystem system = MechanicalSystem.Of(
            [new SpringPart("k", "y", "z", P("k"))],
            new MechanicalInput(MechanicalInputKind.Force, "y", "F"),
            [MechanicalOutput.DisplacementOf("z")]);

        Assert.Null(MechanicalTransfer.Of(system));
    }

    [Theory]
    [MemberData(nameof(MechanicalScriptTests.Systems), MemberType = typeof(MechanicalScriptTests))]
    public void CramersRule_AgreesWithTheElimination(string text)
    {
        MechanicalTransfer transfer = Transfer(text);

        Assert.Equal(transfer.Displacements, transfer.ByElimination());
    }
}
