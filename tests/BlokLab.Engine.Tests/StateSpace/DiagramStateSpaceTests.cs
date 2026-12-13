using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;
using BlokLab.Engine.StateSpace;

namespace BlokLab.Engine.Tests.StateSpace;

/// <summary>State equations of block diagrams: the transfer function of the matrices must equal Mason's result, and the hand values below are computed on paper.</summary>
public class DiagramStateSpaceTests
{
    private static Diagram Parse(string script) => BlokScriptParser.Parse(script);

    private static RationalFunction R(string text) => BlockValues.Parse(text);

    private const string Loop = "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> -S1\n";

    // Script, expected closed-loop transfer by hand, expected order.
    public static TheoryData<string, string, string, int> Worked => new()
    {
        // y = 1/(s+1)·(u − y): 1/(s+2).
        { "unity feedback of a lag", Loop + "G1 = 1/(s+1)\n", "1/(s+2)", 1 },
        // 4/(s(s+2) + 4) = 4/(s² + 2s + 4).
        { "P controller on an integrator-lag", "wejścia: U\nwyjścia: Y\nU -> S1 -> K_p -> G1 -> P1 -> Y\nP1 -> -S1\nG1 = 1/(s*(s+2))\nK_p = 4\n", "4/(s^2+2*s+4)", 2 },
        // Series, no feedback: 2/((s+1)(s+3)).
        { "series", "wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> Y\nG1 = 1/(s+1)\nG2 = 2/(s+3)\n", "2/((s+1)*(s+3))", 2 },
        // Feedthrough: (s+1)/(s+2) closed with unity feedback: (s+1)/(2s+3).
        { "feedthrough in the loop", Loop + "G1 = (s+1)/(s+2)\n", "(s+1)/(2*s+3)", 1 },
        // Gain 3 and 1/(s(s+1)): 3/(s² + s + 3).
        { "gain in the loop", "wejścia: U\nwyjścia: Y\nU -> S1 -> K1 -> G1 -> P1 -> Y\nP1 -> -S1\nK1 = 3\nG1 = 1/(s*(s+1))\n", "3/(s^2+s+3)", 2 },
        // Positive feedback: 1/(s+1) / (1 − 1/(s+1)) = 1/s.
        { "positive feedback", "wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> S1\nG1 = 1/(s+1)\n", "1/s", 1 },
        // Parameter stays exact: 1/(s+T) closed: 1/(s+T+1).
        { "parameter", Loop + "G1 = 1/(s+T)\n", "1/(s+T+1)", 1 },
        // Third order lag in a loop: 1/((s+1)^3 + 1).
        { "third order", Loop + "G1 = 1/(s+1)^3\n", "1/((s+1)^3+1)", 3 },
    };

    [Theory]
    [MemberData(nameof(Worked))]
    public void WorkedDiagram_GivesTheHandTransfer_AndAgreesWithMason(string name, string script, string expected, int order)
    {
        Diagram diagram = Parse(script);

        DiagramStateSpace built = DiagramStateSpace.Of(diagram, "U", "Y");

        Assert.Equal(order, built.Model.Order);
        Assert.Equal(R(expected), built.Model.Transfer()[0, 0]);
        RationalFunction? mason = MasonValueSubstitutor.Substitute(MasonSolver.Solve(diagram, "U", "Y").Result, diagram);
        Assert.True(mason is null || mason.Equals(built.Model.Transfer()[0, 0]), name);
    }

    [Theory]
    [MemberData(nameof(Worked))]
    public void Explainer_ChecksAgainstMason_WithoutWarnings(string name, string script, string expected, int order)
    {
        Assert.NotNull(expected);
        Assert.True(order > 0);

        var solution = DiagramStateSpaceExplainer.Explain(Parse(script), "U", "Y");

        Assert.True(solution.Warnings.IsEmpty, name);
        Assert.Contains("zgodność z wzorem Masona dla schematu", solution.VerifiedBy);
        Assert.Equal(["Zmienne stanu bloków", "Połączenia", "Macierze A, B, C, D", "Transmitancja z równań stanu"], solution.Steps.Select(step => step.Title).Where(title => !title.StartsWith("Równania", StringComparison.Ordinal) && title != "Macierz (sI − A)" && title != "Wielomian charakterystyczny").ToArray()[..4]);
    }

    [Fact]
    public void LagInLoop_HasTheStateEquationsByHand()
    {
        // x' = -x + (u - y), y = x ⇒ x' = -2x + u, y = x.
        StateSpaceModel model = DiagramStateSpace.Of(Parse(Loop + "G1 = 1/(s+1)\n"), "U", "Y").Model;

        Assert.Equal(R("-2"), model.A[0, 0]);
        Assert.Equal(R("1"), model.B[0, 0]);
        Assert.Equal(R("1"), model.C[0, 0]);
        Assert.Equal(R("0"), model.D[0, 0]);
    }

    [Fact]
    public void TwoInputs_KeepTheChosenOneAndZeroTheOther()
    {
        Diagram diagram = Parse("wejścia: R, Z\nwyjścia: Y\nR -> G1 -> S2 -> G2 -> Y\nZ -> S2\nG1 = 1/(s+1)\nG2 = 1/(s+2)\n");

        Assert.Equal(R("1/((s+1)*(s+2))"), DiagramStateSpace.Of(diagram, "R", "Y").Model.Transfer()[0, 0]);
        Assert.Equal(R("1/(s+2)"), DiagramStateSpace.Of(diagram, "Z", "Y").Model.Transfer()[0, 0]);
    }

    [Fact]
    public void AlgebraicLoop_IsRejectedInPolish()
    {
        // y = -1·(u - y) = y - u: the loop equation is singular.
        Diagram diagram = Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> K1 -> P1 -> G1 -> Y\nP1 -> -S1\nK1 = -1\nG1 = 1/(s+1)\n");

        Assert.Contains("pętla algebraiczna", Assert.Throws<ArgumentException>(() => DiagramStateSpace.Of(diagram, "U", "Y")).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void OnlyGains_HaveNoStates()
    {
        Diagram diagram = Parse("wejścia: U\nwyjścia: Y\nU -> K1 -> Y\nK1 = 2\n");

        Assert.Contains("nie jest dynamiczny", Assert.Throws<ArgumentException>(() => DiagramStateSpace.Of(diagram, "U", "Y")).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void WrongNames_AndImproperBlocks_AreRejected()
    {
        Diagram diagram = Parse(Loop + "G1 = s+1\n");

        Assert.Contains("nie ma wejścia", Assert.Throws<ArgumentException>(() => DiagramStateSpace.Of(diagram, "X", "Y")).Message, StringComparison.Ordinal);
        Assert.Contains("nie ma wyjścia", Assert.Throws<ArgumentException>(() => DiagramStateSpace.Of(diagram, "U", "X")).Message, StringComparison.Ordinal);
        Assert.Contains("Blok „G1”", Assert.Throws<ArgumentException>(() => DiagramStateSpace.Of(diagram, "U", "Y")).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ConnectionsAreListedWithNames()
    {
        DiagramStateSpace built = DiagramStateSpace.Of(Parse(Loop + "G1 = 1/(s+1)\n"), "U", "Y");

        Assert.Equal(["u(G1) = U − y(G1)", "Y = y(G1)"], built.Connections);
    }
}
