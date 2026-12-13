using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Circuits;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Tests.Circuits;

/// <summary>Voltage dividers of RC, RL and RLC circuits, each transfer computed by hand on paper.</summary>
public class VoltageDividerTests
{
    private static RationalFunction R(string text) => BlockValues.Parse(text);

    private static Resistor Res(string name, string? value = null) => new(name, value is null ? null : R(value));

    private static Inductor Ind(string name, string? value = null) => new(name, value is null ? null : R(value));

    private static Capacitor Cap(string name, string? value = null) => new(name, value is null ? null : R(value));

    public static TheoryData<string, CircuitElement, CircuitElement, string> Worked => new()
    {
        // RC low-pass, R = 2, C = 1/2: 1/(RCs + 1) = 1/(s + 1).
        { "RC low-pass", Res("R1", "2"), Cap("C1", "1/2"), "1/(s+1)" },
        // RL: sL/(R + sL) with R = 2, L = 1.
        { "RL", Res("R1", "2"), Ind("L1", "1"), "s/(s+2)" },
        // CR high-pass, R = C = 1: R/(R + 1/(sC)) = s/(s + 1).
        { "CR high-pass", Cap("C1", "1"), Res("R1", "1"), "s/(s+1)" },
        // Series RLC across C: 1/(LCs² + RCs + 1), R = 2, L = C = 1.
        { "series RLC across C", CircuitElement.SeriesOf(Res("R1", "2"), Ind("L1", "1")), Cap("C1", "1"), "1/(s^2+2*s+1)" },
        // Across R: sRC/(LCs² + RCs + 1), R = L = C = 1.
        { "series RLC across R", CircuitElement.SeriesOf(Ind("L1", "1"), Cap("C1", "1")), Res("R1", "1"), "s/(s^2+s+1)" },
        // Z2 = R2 ∥ C = 1/(1 + s), Z1 = 1: Z2/(1 + Z2) = 1/(s + 2).
        { "parallel arm", Res("R1", "1"), CircuitElement.ParallelOf(Res("R2", "1"), Cap("C1", "1")), "1/(s+2)" },
        // Resistive divider 3/(1 + 3).
        { "resistive", Res("R1", "1"), Res("R2", "3"), "3/4" },
        // Symbols stay: 1/(R1·C1·s + 1).
        { "symbolic RC", Res("R1"), Cap("C1"), "1/(R1*C1*s+1)" },
    };

    [Theory]
    [MemberData(nameof(Worked))]
    public void WorkedCircuit_GivesTheHandTransfer(string name, CircuitElement series, CircuitElement shunt, string expected)
    {
        var solution = VoltageDividerExplainer.Explain(series, shunt);

        Assert.True(solution.Warnings.IsEmpty, name);
        Assert.Contains("metoda admitancji: Y₁/(Y₁ + Y₂), gdzie Y = 1/Z", solution.VerifiedBy);
        Assert.Equal(R(expected), shunt.Impedance / (series.Impedance + shunt.Impedance));
        Assert.Equal(TextFormatter.Format(MathNode.EquationOf(new MathNode.Fraction(new MathNode.Symbol("U", "wy"), new MathNode.Symbol("U", "we")), DisplayBuilder.FromRational(R(expected)))), TextFormatter.Format(solution.Result));
        Assert.Equal(["Impedancje elementów", "Impedancja ramienia szeregowego Z₁", "Impedancja ramienia poprzecznego Z₂", "Dzielnik napięcia"], solution.Steps.Select(step => step.Title));
    }

    [Fact]
    public void ElementImpedances_AreRsLAndOneOverSC()
    {
        Assert.Equal(R("5"), Res("R1", "5").Impedance);
        Assert.Equal(R("3*s"), Ind("L1", "3").Impedance);
        Assert.Equal(R("1/(4*s)"), Cap("C1", "4").Impedance);
    }

    [Fact]
    public void Connections_AddOrCombineImpedances()
    {
        CircuitElement series = CircuitElement.SeriesOf(Res("R1", "1"), Ind("L1", "1"), Res("R2", "2"));
        CircuitElement parallel = CircuitElement.ParallelOf(Res("R1", "2"), Res("R2", "2"));

        Assert.Equal(R("s+3"), series.Impedance);
        Assert.Equal(R("1"), parallel.Impedance);
        Assert.Equal("R1 + L1 + R2", series.Describe());
        Assert.Equal("R1 + (L1 ‖ C1)", CircuitElement.SeriesOf(Res("R1"), CircuitElement.ParallelOf(Ind("L1"), Cap("C1"))).Describe());
    }

    [Fact]
    public void BadCircuits_AreRejectedInPolish()
    {
        Assert.Contains("niepoprawna", Assert.Throws<ArgumentException>(() => new Resistor("1x")).Message, StringComparison.Ordinal);
        Assert.Contains("wartość zero", Assert.Throws<ArgumentException>(() => new Resistor("R1", R("0"))).Message, StringComparison.Ordinal);
        Assert.Contains("mają nazwę „R1”", Assert.Throws<ArgumentException>(() => VoltageDividerExplainer.Explain(Res("R1"), Res("R1"))).Message, StringComparison.Ordinal);
        Assert.Contains("co najmniej jednego", Assert.Throws<ArgumentException>(() => CircuitElement.SeriesOf()).Message, StringComparison.Ordinal);
    }
}
