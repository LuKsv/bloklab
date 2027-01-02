using System.Collections.Immutable;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Mechanical;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Mechanical;

/// <summary>
/// The equation of motion and the transfer function in the way of the notebook (MEC-005): the forces of the parts, d’Alembert's
/// principle, the input-output equation divided by m, the transform and G(s); two masses by Cramer's rule; the check.
/// </summary>
public sealed class MechanicalExplainerTests
{
    /// <summary>The test, task 1 with the spring from the wall (F_k = k·y).</summary>
    public const string Test1 = "b x y\nk 0 y\nk = 3\nb = 12\nl = 2\nwejście: x\nx(t) = 2*t\nwyjście: φ(y, l), F(k)\n";

    private static Solution Explain(string text)
    {
        MechanicalTask? task = MechanicalScript.Parse(text, out ImmutableArray<MechanicalScriptError> errors);
        Assert.True(task is not null, string.Join("\n", errors.Select(error => $"{error.Line}: {error.Message}")));
        return MechanicalExplainer.Explain(task.System)!;
    }

    private static string[] Formulas(Solution solution, string rule) => [.. solution.Steps.Single(step => step.RuleId == rule).Formulas.Select(UnicodeFormatter.Format)];

    [Fact]
    public void Task18_FollowsTheNotebook()
    {
        Solution solution = Explain(MechanicalScriptTests.Task18);

        Assert.Equal(["mech.forces", "mech.motion", "mech.substitute", "mech.equation", "mech.transform", "mech.transfer", "mech.check"], solution.Steps.Select(step => step.RuleId));
        Assert.Equal(["Fₖ₁ = k(h₁ − h₂)", "Fₖ₂ = kh₂"], Formulas(solution, "mech.forces"));
        Assert.Equal(["mḧ₂ = Fₖ₁ − Fₖ₂"], Formulas(solution, "mech.motion"));
        Assert.Equal(["mḧ₂ = k(h₁ − h₂) − kh₂"], Formulas(solution, "mech.substitute"));
        Assert.Equal(["mḧ₂ + 2kh₂ = kh₁", "ḧ₂ + (2k/m)h₂ = (k/m)h₁"], Formulas(solution, "mech.equation"));
        Assert.Equal(["H_2(s)(s² + 2k/m) = (k/m)H_1(s)"], Formulas(solution, "mech.transform"));
        Assert.Equal("G(s) = H_2(s)/H_1(s) = k/(ms² + 2k)", UnicodeFormatter.Format(solution.Result));
        Assert.Equal("Wyniki obu metod są równe.", solution.Steps[^1].Verdict);
        Assert.Empty(solution.Warnings);
    }

    [Fact]
    public void Set1_HasTheCorrectSign()
    {
        Solution solution = Explain(MechanicalScriptTests.Set1);

        Assert.Equal(["Fₖ = F_b"], Formulas(solution, "mech.motion"));
        Assert.Equal(["k(x − y) = bẏ"], Formulas(solution, "mech.substitute"));
        Assert.Equal(["bẏ + ky = kx"], Formulas(solution, "mech.equation"));
        Assert.Equal("G(s) = Y(s)/X(s) = k/(bs + k)", UnicodeFormatter.Format(solution.Result));
    }

    [Fact]
    public void Set6_TheRod_UsesYEqualsPhiTimesL()
    {
        Solution solution = Explain(MechanicalScriptTests.Set6);

        Assert.Equal(["y = φl", "blφ̇ + klφ = kx"], Formulas(solution, "mech.equation"));
        Assert.Equal("G(s) = Φ(s)/X(s) = k/(bls + kl)", UnicodeFormatter.Format(solution.Result));
    }

    [Fact]
    public void Test1_TheRodWithNumbers_AndTheForceOfTheSpring()
    {
        Solution solution = Explain(Test1);

        Assert.Equal(["F_b = 12(ẋ − ẏ)", "Fₖ = 3y"], Formulas(solution, "mech.forces"));
        Assert.Equal(["y = 2φ", "24φ̇ + 6φ = 12ẋ"], Formulas(solution, "mech.equation"));
        Assert.Equal("G(s) = Φ(s)/X(s) = 2s/(4s + 1)", UnicodeFormatter.Format(solution.Result));
        Assert.Equal(["F_k(s)/X(s) = 12s/(4s + 1)"], Formulas(solution, "mech.outputs"));
    }

    [Fact]
    public void Test2_TheVelocities_AreDividedByM()
    {
        Solution solution = Explain(MechanicalScriptTests.Test2);

        Assert.Equal(["mḧ = F_b1 − F_b2"], Formulas(solution, "mech.motion"));
        Assert.Equal(["vₕ = ḣ", "vᵤ = u̇", "mv̇ₕ + 2bvₕ = bvᵤ", "v̇ₕ + (2b/m)vₕ = (b/m)vᵤ"], Formulas(solution, "mech.equation"));
        Assert.Equal("G(s) = V_h(s)/V_u(s) = b/(ms + 2b)", UnicodeFormatter.Format(solution.Result));
    }

    [Fact]
    public void AForce_IsAddedToTheEquationOfItsPoint()
    {
        Solution solution = Explain(MechanicalScriptTests.Task15);

        Assert.Equal(["mḧ = F − Fₖ₁ − Fₖ₂ − F_b"], Formulas(solution, "mech.motion"));
        Assert.Equal(["mḧ + bḣ + 2kh = F", "ḧ + (b/m)ḣ + (2k/m)h = (1/m)F"], Formulas(solution, "mech.equation"));
    }

    [Fact]
    public void Task3_TwoMasses_AreSolvedByCramersRule()
    {
        Solution solution = Explain(MechanicalScriptTests.Task3);

        Assert.Equal(["m₁ḧ₁ = −Fₖ − F_b", "m₂ḧ₂ = Fₖ + F"], Formulas(solution, "mech.motion"));
        Assert.Equal(["(m₁s² + bs + k)H_1(s) − kH_2(s) = 0", "−kH_1(s) + (m₂s² + k)H_2(s) = F(s)"], Formulas(solution, "mech.transform"));
        Assert.StartsWith("W = (m₁s² + bs + k)(m₂s² + k) − (−k)(−k) = ", Formulas(solution, "mech.transfer")[0], StringComparison.Ordinal);
        Assert.StartsWith("H_2(s)/F(s) = (m₁s² + bs + k)/", Formulas(solution, "mech.outputs")[0], StringComparison.Ordinal);
        Assert.Equal("Wyniki obu metod są równe.", solution.Steps[^1].Verdict);
    }

    [Theory]
    [MemberData(nameof(MechanicalScriptTests.Systems), MemberType = typeof(MechanicalScriptTests))]
    public void EverySystem_EndsWithTheCheck_AndTheTransferOfThePoints(string text)
    {
        MechanicalTask task = MechanicalScript.Parse(text, out _)!;

        Solution solution = MechanicalExplainer.Explain(task.System)!;

        Assert.Equal("mech.check", solution.Steps[^1].RuleId);
        Assert.Equal("Wyniki obu metod są równe.", solution.Steps[^1].Verdict);
        Assert.Equal(Enumerable.Range(1, solution.Steps.Count()), solution.Steps.Select(step => step.Number));
    }
}
