using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.StateSpace;

namespace BlokLab.Engine.Tests.StateSpace;

/// <summary>Eight worked state-space tasks: G(s) = C(sI - A)⁻¹B + D found by hand.</summary>
public class StateSpaceWorkedTasksTests
{
    private static RationalFunction R(string text) => ExprParser.Parse(text).Value!.ToRationalFunction();

    private static RationalMatrix M(params string[][] rows) => new(rows.Select(row => row.Select(R)));

    private static StateSpaceModel Model(RationalMatrix a, RationalMatrix b, RationalMatrix c, RationalMatrix d) => new(a, b, c, d);

    private static readonly RationalMatrix Zero11 = M(["0"]);

    public static TheoryData<string, StateSpaceModel, string> Siso => new()
    {
        // A = [[0, 1], [-2, -3]], B = [0; 1], C = [1 0]: 1/(s² + 3s + 2).
        { "second order", Model(M(["0", "1"], ["-2", "-3"]), M(["0"], ["1"]), M(["1", "0"]), Zero11), "1/(s^2+3*s+2)" },
        // The same with C = [1 1]: (s + 1)/((s + 1)(s + 2)) = 1/(s + 2): the mode of the pole -1 cancels.
        { "cancellation", Model(M(["0", "1"], ["-2", "-3"]), M(["0"], ["1"]), M(["1", "1"]), Zero11), "1/(s+2)" },
        // One state: 3·2/(s + 1) + 1 = (s + 7)/(s + 1).
        { "feedthrough", Model(M(["-1"]), M(["2"]), M(["3"]), M(["1"])), "(s+7)/(s+1)" },
        // Companion form of s³ + 6s² + 11s + 6.
        { "third order companion", Model(M(["0", "1", "0"], ["0", "0", "1"], ["-6", "-11", "-6"]), M(["0"], ["0"], ["1"]), M(["1", "0", "0"]), Zero11), "1/(s^3+6*s^2+11*s+6)" },
        // Diagonal: 1/(s + 1) + 1/(s + 2) = (2s + 3)/((s + 1)(s + 2)).
        { "parallel", Model(M(["-1", "0"], ["0", "-2"]), M(["1"], ["1"]), M(["1", "1"]), Zero11), "(2*s+3)/((s+1)*(s+2))" },
        // A = [[0, 1], [0, 0]]: the double integrator, 1/s².
        { "double integrator", Model(M(["0", "1"], ["0", "0"]), M(["0"], ["1"]), M(["1", "0"]), Zero11), "1/s^2" },
        // A = [[0, 1], [-4, 0]], C = [0 1]: det = s² + 4, (sI - A)⁻¹B = [1; s]/(s² + 4), so s/(s² + 4).
        { "oscillator", Model(M(["0", "1"], ["-4", "0"]), M(["0"], ["1"]), M(["0", "1"]), Zero11), "s/(s^2+4)" },
        // A parameter stays exact: A = [[0, 1], [-K, -2]], C = [1 0]: 1/(s² + 2s + K).
        { "parameter", Model(M(["0", "1"], ["-K", "-2"]), M(["0"], ["1"]), M(["1", "0"]), Zero11), "1/(s^2+2*s+K)" },
    };

    [Theory]
    [MemberData(nameof(Siso))]
    public void WorkedTask_GivesTheHandTransfer(string name, StateSpaceModel model, string expected)
    {
        Assert.NotNull(name);

        Assert.Equal(R(expected), model.Transfer()[0, 0]);
    }

    [Theory]
    [MemberData(nameof(Siso))]
    public void WorkedTask_IsExplainedAndVerifiedTwoWays(string name, StateSpaceModel model, string expected)
    {
        Assert.NotNull(expected);

        var solution = StateSpaceExplainer.Explain(model);

        Assert.True(solution.Warnings.IsEmpty, name);
        Assert.Contains("rozwinięcie wyznacznika po pierwszym wierszu", solution.VerifiedBy);
        Assert.Contains("sprawdzenie (sI − A)·X = B", solution.VerifiedBy);
        Assert.Equal(["Równania stanu", "Macierz (sI − A)", "Wielomian charakterystyczny", "Macierz dołączona i odwrotność", "Mnożenie przez B i C", "Dodanie D"], solution.Steps.Select(step => step.Title));
    }

    [Fact]
    public void TwoInputsTwoOutputs_GiveATransferMatrix()
    {
        // A = diag(-1, -2), B = C = I, D = 0: G = diag(1/(s + 1), 1/(s + 2)).
        var model = Model(M(["-1", "0"], ["0", "-2"]), RationalMatrix.Identity(2), RationalMatrix.Identity(2), RationalMatrix.Zero(2, 2));

        RationalMatrix transfer = model.Transfer();

        Assert.Equal(M(["1/(s+1)", "0"], ["0", "1/(s+2)"]), transfer);
        Assert.IsType<MathNode.Matrix>(StateSpaceExplainer.Explain(model).Result);
        Assert.Equal((2, 2), (model.Inputs, model.Outputs));
    }

    [Fact]
    public void ASisoResult_IsTheEquationOfG()
    {
        var solution = StateSpaceExplainer.Explain(Model(M(["-1"]), M(["2"]), M(["3"]), M(["1"])));

        Assert.Equal("G (s) = (s + 7)/(s + 1)", TextFormatter.Format(solution.Result));
    }

    [Fact]
    public void WrongSizes_AreRejectedWithAPolishMessage()
    {
        Assert.Contains("kwadratowa", Assert.Throws<ArgumentException>(() => Model(M(["1", "2"]), M(["1"]), M(["1"]), Zero11)).Message, StringComparison.Ordinal);
        Assert.Contains("wierszy co A", Assert.Throws<ArgumentException>(() => Model(M(["1"]), M(["1"], ["1"]), M(["1"]), Zero11)).Message, StringComparison.Ordinal);
        Assert.Contains("kolumn co A", Assert.Throws<ArgumentException>(() => Model(M(["1"]), M(["1"]), M(["1", "1"]), Zero11)).Message, StringComparison.Ordinal);
        Assert.Contains("rozmiar 1×1", Assert.Throws<ArgumentException>(() => Model(M(["1"]), M(["1"]), M(["1"]), M(["0", "0"]))).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ATooHighOrder_IsRejected()
    {
        RationalMatrix big = RationalMatrix.Identity(StateSpaceModel.MaxOrder + 1);

        Assert.Contains("za wysoki", Assert.Throws<ArgumentException>(() => Model(big, RationalMatrix.Zero(7, 1), RationalMatrix.Zero(1, 7), Zero11)).Message, StringComparison.Ordinal);
    }
}
