using System.Collections.Immutable;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Mechanical;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Mechanical;

/// <summary>
/// The state equations and the output equation (MEC-007): x₁ = h, x₂ = ḣ for every mass, the position of a point with a damper,
/// the matrices of the notebook (task 18, task 15 continued, task 3 with two masses, task 3 TMS) and C(sI − A)⁻¹B + D = G(s).
/// </summary>
public sealed class MechanicalStateSpaceTests
{
    private static MechanicalSystem Parse(string text)
    {
        MechanicalTask? task = MechanicalScript.Parse(text, out ImmutableArray<MechanicalScriptError> errors);
        Assert.True(task is not null, string.Join("\n", errors.Select(error => $"{error.Line}: {error.Message}")));
        return task.System;
    }

    private static string[] Formulas(Solution solution, string rule) => [.. solution.Steps.Single(step => step.RuleId == rule).Formulas.Select(UnicodeFormatter.Format)];

    [Fact]
    public void Task18_FollowsTheNotebook()
    {
        Solution solution = MechanicalStateSpace.Explain(Parse(MechanicalScriptTests.Task18))!;

        Assert.Equal(["mech.state.variables", "mech.state.rates", "mech.state.state", "mech.state.output", "mech.state.check"], solution.Steps.Select(step => step.RuleId));
        Assert.Equal(["x₁ = h₂", "x₂ = ḣ₂"], Formulas(solution, "mech.state.variables"));
        Assert.Equal(["ẋ₁ = ḣ₂ = x₂", "ẋ₂ = ḧ₂ = −(2k/m)x₁ + (k/m)h₁"], Formulas(solution, "mech.state.rates"));
        Assert.Equal(["A = ⎡0      1⎤\n⎣−2k/m  0⎦", "B = ⎡0⎤\n⎣k/m⎦"], Formulas(solution, "mech.state.state")[1..]);
        Assert.Equal(["C = ⎡1  0⎤", "D = ⎡0⎤"], Formulas(solution, "mech.state.output")[1..]);
        Assert.Equal("Równanie stanu", solution.Steps[2].Title);
        Assert.Equal("Równanie wyjścia", solution.Steps[3].Title);
        Assert.Equal("Transmitancja z równań stanu jest równa transmitancji układu.", solution.Steps[^1].Verdict);
    }

    [Fact]
    public void Task15_AndTms()
    {
        Assert.Equal(["A = ⎡0      1⎤\n⎣−2k/m  −b/m⎦", "B = ⎡0⎤\n⎣1/m⎦"], Formulas(MechanicalStateSpace.Explain(Parse(MechanicalScriptTests.Task15))!, "mech.state.state")[1..]);
        Assert.Equal(["A = ⎡0     1⎤\n⎣−k/m  −3b/m⎦", "B = ⎡0⎤\n⎣1/m⎦"], Formulas(MechanicalStateSpace.Explain(Parse(MechanicalScriptTests.Tms))!, "mech.state.state")[1..]);
    }

    [Fact]
    public void Task3_TwoMasses_HaveFourStates_AndTwoOutputs()
    {
        Solution solution = MechanicalStateSpace.Explain(Parse(MechanicalScriptTests.Task3))!;

        Assert.Equal(["x₁ = h₁", "x₂ = ḣ₁", "x₃ = h₂", "x₄ = ḣ₂"], Formulas(solution, "mech.state.variables"));
        Assert.Equal("A = ⎡0      1      0      0⎤\n⎢−k/m₁  −b/m₁  k/m₁   0⎥\n⎢0      0      0      1⎥\n⎣k/m₂   0      −k/m₂  0⎦", Formulas(solution, "mech.state.state")[1]);
        Assert.Equal("B = ⎡0⎤\n⎢0⎥\n⎢0⎥\n⎣1/m₂⎦", Formulas(solution, "mech.state.state")[2]);
        Assert.Equal("C = ⎡1  0  0  0⎤\n⎣0  0  1  0⎦", Formulas(solution, "mech.state.output")[1]);
        Assert.Equal("Transmitancja z równań stanu jest równa transmitancji układu.", solution.Steps[^1].Verdict);
    }

    [Fact]
    public void APointWithADamper_HasOnlyItsPosition_AndTheInputIsCalledU()
    {
        Solution solution = MechanicalStateSpace.Explain(Parse(MechanicalScriptTests.Set1))!;

        Assert.Equal(["x₁ = y"], Formulas(solution, "mech.state.variables"));
        Assert.Equal(["ẋ₁ = ẏ = −(k/b)x₁ + (k/b)u"], Formulas(solution, "mech.state.rates"));
        Assert.Contains("u = x", solution.Steps[0].Body.ToPlainText(), StringComparison.Ordinal);
    }

    [Fact]
    public void ADamperToTheMovingInput_NeedsItsDerivative_SoThereIsNoModel()
    {
        Assert.Null(MechanicalStateSpace.Of(Parse(MechanicalExplainerTests.Test1)));
    }

    [Theory]
    [InlineData(MechanicalScriptTests.Task18)]
    [InlineData(MechanicalScriptTests.Set1)]
    [InlineData(MechanicalScriptTests.Set6)]
    [InlineData(MechanicalScriptTests.Task15)]
    [InlineData(MechanicalScriptTests.Task3)]
    [InlineData(MechanicalScriptTests.Test2)]
    [InlineData(MechanicalScriptTests.Tms)]
    [InlineData(MechanicalScriptTests.Vehicle)]
    [InlineData("k1 x h1\nk2 h1 h2\nk3 h2 0\nm1 h1\nm2 h2\nwejście: x\nwyjście: h2, F(k2)\n")]
    [InlineData("k x y\nk2 y z\nb z 0\nwejście: x\nwyjście: z, y\n")]
    public void TheModel_HasTheTransferOfTheSystem(string text)
    {
        MechanicalSystem system = Parse(text);

        MechanicalStateSpace space = MechanicalStateSpace.Of(system)!;

        Assert.Equal(MechanicalTransfer.Of(system)!.Outputs, Enumerable.Range(0, system.Outputs.Length).Select(row => space.Model.Transfer()[row, 0]));
    }
}
