using System.Collections.Immutable;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Electrical;

public sealed class CircuitResponseTests
{
    private static CircuitTask Parse(string text)
    {
        CircuitTask? task = CircuitScript.Parse(text, out ImmutableArray<CircuitScriptError> errors);
        Assert.True(task is not null, string.Join("\n", errors.Select(error => $"{error.Line}: {error.Message}")));
        return task;
    }

    private static TimeExpr Time(string text)
    {
        Assert.True(TimeExprParser.TryParse(text, out TimeExpr? function, out var error), error?.Message);
        return function;
    }

    private static void AssertChecked(CircuitResponse response, bool simulated)
    {
        Assert.Contains(response.Solution.Steps, step => step.Kind == StepKind.Check && step.Verdict == "Wynik spełnia równanie i warunki początkowe.");
        Assert.Contains("podstawienie do równania", response.Solution.VerifiedBy);
        Assert.Equal(simulated, response.Solution.VerifiedBy.Contains("symulacja numeryczna"));
    }

    [Fact]
    public void Task2_TheForcingWithAMinus_IsShownWithTheMinus_InEveryStep()
    {
        CircuitResponse response = CircuitResponse.Solve(Parse(CircuitScriptTests.Task2));

        string text = SolutionTextWriter.Write(response.Solution);

        Assert.Contains("= u₀ − u₀e^(−t/(CR))", text, StringComparison.Ordinal);
        Assert.Contains("= u₀/s − RCu₀/(RCs + 1)", text, StringComparison.Ordinal);
        Assert.DoesNotContain("u₀ + u₀e^(", text, StringComparison.Ordinal);
        Assert.DoesNotContain("u₀/s + RCu₀/(RCs + 1)", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Task2_TheVoltageOfTheCapacitor()
    {
        CircuitResponse response = CircuitResponse.Solve(Parse(CircuitScriptTests.Task2));

        Assert.Equal(Time("u0*(1 - (1 + t/(R*C))*e^(-t/(R*C)))"), response.Output);
        Assert.Equal(Time("u0*(1 + t/(R*C))*e^(-t/(R*C)) - u0*e^(-t/(R*C))"), response.Voltages["R"]);
        AssertChecked(response, simulated: false);
        Assert.Empty(response.Solution.Warnings);
        Assert.Contains("a = ", Assert.Single(response.Solution.Steps, step => step.Kind == StepKind.Notes).Body.ToPlainText(), StringComparison.Ordinal);
    }

    [Fact]
    public void Task3_TheVoltageOfTheResistor_AndItsInitialValueCancels()
    {
        CircuitResponse response = CircuitResponse.Solve(Parse(CircuitScriptTests.Task3));

        Assert.Equal(Time("u0*(1 - t/(R*C))*e^(-t/(R*C))"), response.Output);
        SolutionStep initial = Assert.Single(response.Solution.Steps, step => step.RuleId == "circuit.response.loop.initial");
        Assert.Contains("e(0) = u_R(0)", initial.Formulas.Select(Algebra.Display.TextFormatter.Format), StringComparer.Ordinal);
        AssertChecked(response, simulated: false);
    }

    [Fact]
    public void Task4_TheVoltagesOfTheResistorAndOfTheInductor()
    {
        CircuitResponse response = CircuitResponse.Solve(Parse(CircuitScriptTests.Task4));

        Assert.Equal(Time("5*(1 - e^(-R*t/L))"), response.Output);
        Assert.Equal(Time("5*e^(-R*t/L)"), response.Voltages["L"]);
        SolutionStep others = Assert.Single(response.Solution.Steps, step => step.RuleId == "circuit.response.others");
        Assert.Equal("Sprawdzenie: to samo napięcie wychodzi z równania wejścia-wyjścia tego elementu.", others.Verdict);
    }

    [Theory]
    [InlineData("e 1 0\nR 1 2 2\nC 2 0 3/2\ne(t) = 4*(1 - e^(-t/3))\nwyjście: uC", "4 - 4*e^(-t/3) - 4/3*t*e^(-t/3)")]
    [InlineData("e 1 0\nC 1 2 3/2\nR 2 0 2\ne(t) = 4*e^(-t/3)\nwyjście: uR", "4*e^(-t/3) - 4/3*t*e^(-t/3)")]
    [InlineData("e 1 0\nL 1 2 5\nR 2 0 2\ne(t) = 5\nwyjście: uR", "5 - 5*e^(-2/5*t)")]
    public void TheNumericTasks_AreCheckedBySimulation(string script, string expected)
    {
        CircuitResponse response = CircuitResponse.Solve(Parse(script));

        Assert.Equal(Time(expected), response.Output);
        AssertChecked(response, simulated: true);
    }

    [Fact]
    public void ASeriesRLC_RespondsToAStep()
    {
        CircuitResponse response = CircuitResponse.Solve(Parse("e 1 0\nR 1 2 2\nL 2 3 1\nC 3 0 1/2\ne(t) = 1\nwyjście: uC"));

        Assert.Equal(Time("1 - e^(-t)*cos(t) - e^(-t)*sin(t)"), response.Output);
        AssertChecked(response, simulated: true);
    }

    [Fact]
    public void AGivenVoltageOfTheCapacitor_IsTheInitialValue()
    {
        CircuitResponse response = CircuitResponse.Solve(Parse("e 1 0\nR 1 2 1\nC 2 0 1\ne(t) = 0\nwyjście: uC\nuC(0) = 2"));

        Assert.Equal(Time("2*e^(-t)"), response.Output);
    }

    [Fact]
    public void WithoutTheInput_ThereIsAPolishMessage()
    {
        ArgumentException error = Assert.Throws<ArgumentException>(() => CircuitResponse.Solve(Parse(CircuitScriptTests.Task5)));

        Assert.Contains("wymuszenia", error.Message, StringComparison.Ordinal);
    }
}
