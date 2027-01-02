using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Mechanical;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Mechanical;

/// <summary>
/// The response to the forcing (MEC-006): X(s) from the table, Y(s) = G(s)·X(s), the partial fractions, the result; the force of
/// the spring in the test, task 1; every result transforms back to G(s)·X(s) and satisfies the input-output equation.
/// </summary>
public sealed class MechanicalResponseTests
{
    /// <summary>Task 18 with k/m = 2.</summary>
    public const string Task18 = "k1 h1 h2 k\nk2 h2 0 k\nm h2\nk = 2\nm = 1\nwejście: h1\nh1(t) = h0\nwyjście: h2\n";

    /// <summary>Set, task 1 with x = x₀e^(−kt/b).</summary>
    public const string Set1 = "k x y\nb y 0\nwejście: x\nx(t) = x0*e^(-k*t/b)\nwyjście: y\n";

    /// <summary>The test, task 2 with u = 2e^(−t/2).</summary>
    public const string Test2 = "b1 u h b\nb2 h 0 b\nm h\nwejście: v(u)\nv(t) = 2*e^(-t/2)\nwyjście: v(h)\n";

    /// <summary>Set, task 7: the vehicle with F = F₀(1 − e^(−bt/m)).</summary>
    public const string Vehicle = "b h 0\nm h\nwejście: F(h)\nF(t) = F0*(1 - e^(-b*t/m))\nwyjście: v(h)\n";

    public static TheoryData<string> Tasks => new(Task18, Set1, MechanicalExplainerTests.Test1, Test2, Vehicle,
        "k h 0\nb h 0\nm h\nk = 2\nb = 3\nm = 1\nwejście: F(h)\nF(t) = 1\nwyjście: h, v(h), F(b)\n",
        "k1 x h1 1\nk2 h1 h2 1\nk3 h2 0 1\nm1 h1 1\nm2 h2 1\nwejście: x\nx(t) = 1\nwyjście: h2\n");

    private static MechanicalTask Parse(string text)
    {
        MechanicalTask? task = MechanicalScript.Parse(text, out ImmutableArray<MechanicalScriptError> errors);
        Assert.True(task is not null, string.Join("\n", errors.Select(error => $"{error.Line}: {error.Message}")));
        return task;
    }

    private static string[] Formulas(Solution solution, string rule) => [.. solution.Steps.Where(step => step.RuleId == rule).SelectMany(step => step.Formulas).Select(UnicodeFormatter.Format)];

    private static RationalFunction Transform(TimeExpr function) => function.ToTerms()!.Value.Aggregate(RationalFunction.Zero, (sum, term) => sum + term.ToLaplace());

    [Fact]
    public void Task18_IsACosine()
    {
        Solution solution = MechanicalResponse.Solve(Parse(Task18)).Solution;

        Assert.Equal(["mech.response.input", "mech.response.output", "ulamki", "tablica", "wynik", "mech.response.check"], solution.Steps.Select(step => step.RuleId));
        Assert.Equal("H_1(s) = ℒ{h1(t)} = h₀/s", Formulas(solution, "mech.response.input")[1]);
        Assert.Equal(["H_2(s) = G(s)H_1(s) = (2/(s² + 4))(h₀/s)"], Formulas(solution, "mech.response.output"));
        Assert.Equal(["h₂(t) = ⟦h₀/2 − (h₀/2)cos(2t)⟧"], Formulas(solution, "wynik"));
        Assert.Equal("Wynik spełnia równanie i warunki początkowe.", solution.Steps[^1].Verdict);
    }

    [Fact]
    public void Set1_HasTheDoublePole()
    {
        Assert.Equal(["y(t) = ⟦(kx₀/b)te^(−kt/b)⟧"], Formulas(MechanicalResponse.Solve(Parse(Set1)).Solution, "wynik"));
    }

    [Fact]
    public void Test1_TheAngleAndTheForceOfTheSpring()
    {
        MechanicalResponse response = MechanicalResponse.Solve(Parse(MechanicalExplainerTests.Test1));

        Assert.Equal(["φ(t) = ⟦4 − 4e^(−t/4)⟧", "Fₖ(t) = ⟦24 − 24e^(−t/4)⟧"], Formulas(response.Solution, "wynik"));
        Assert.Equal("Fₖ = 3y", Formulas(response.Solution, "mech.response.force")[0]);
        Assert.Equal(2, response.Outputs.Length);
    }

    [Fact]
    public void TheVehicle_AsInTheNotebook()
    {
        TimeExpr velocity = MechanicalResponse.Solve(Parse(Vehicle)).Output;
        RationalFunction s = RationalFunction.Of(Symbol.S);
        RationalFunction f0 = RationalFunction.Of(new Symbol("F0"));
        RationalFunction b = RationalFunction.Of(new Symbol("b"));
        RationalFunction m = RationalFunction.Of(new Symbol("m"));
        RationalFunction expected = ((f0 / b) * ((1 / s) - (1 / (s + (b / m))))) - ((f0 / m) / ((s + (b / m)) * (s + (b / m))));

        Assert.Equal(expected, Transform(velocity));
    }

    [Theory]
    [MemberData(nameof(Tasks))]
    public void EveryResult_IsTheInverseOfGTimesX(string text)
    {
        MechanicalTask task = Parse(text);
        MechanicalTransfer transfer = MechanicalTransfer.Of(task.System)!;
        RationalFunction image = Transform(task.Forcing!);

        MechanicalResponse response = MechanicalResponse.Solve(task);

        Assert.Equal(transfer.Outputs.Select(g => g * image), response.Outputs.Select(Transform));
        Assert.Equal("Wynik spełnia równanie i warunki początkowe.", response.Solution.Steps[^1].Verdict);
    }

    [Fact]
    public void ATaskWithoutForcing_HasAPolishMessage()
    {
        ArgumentException error = Assert.Throws<ArgumentException>(() => MechanicalResponse.Solve(Parse(MechanicalScriptTests.Set1)));

        Assert.StartsWith("Zadanie nie ma wymuszenia.", error.Message, StringComparison.Ordinal);
    }
}
