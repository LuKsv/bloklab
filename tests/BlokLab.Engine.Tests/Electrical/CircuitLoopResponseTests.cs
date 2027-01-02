using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Electrical;

/// <summary>
/// The response of a single loop as in the classes (ELE-023): E(s) from the table, U(s) = G(s)·E(s), and for a law with de/dt the
/// transform with e(0) and u(0) that cancel because e(0) = u_R(0) + u_C(0); the result agrees with G(s)·E(s) and the old method.
/// </summary>
public sealed class CircuitLoopResponseTests
{
    private static string Directory => RepositoryFiles.PathOf("examples/obwody");

    public static TheoryData<string> Files => new(System.IO.Directory.EnumerateFiles(Directory, "*.obw").Select(Path.GetFileName).Order(StringComparer.Ordinal)!);

    private static CircuitTask Load(string file) => Parse(File.ReadAllText(Path.Combine(Directory, file)));

    private static CircuitTask Parse(string text)
    {
        CircuitTask? task = CircuitScript.Parse(text, out ImmutableArray<CircuitScriptError> errors);
        Assert.True(task is not null, string.Join("\n", errors.Select(error => $"{error.Line}: {error.Message}")));
        return task;
    }

    private static string[] Rules(Solution solution) => [.. solution.Steps.Select(step => step.RuleId)];

    private static string[] Formulas(Solution solution, string rule) => [.. solution.Steps.Single(step => step.RuleId == rule).Formulas.Select(UnicodeFormatter.Format)];

    [Fact]
    public void Task2_GoesFromTheTransformOfTheInput_ToTheResult()
    {
        Solution solution = CircuitResponse.Solve(Load("01-zadanie-2-rc.obw")).Solution;

        Assert.Equal(["circuit.response.loop.equation", "circuit.response.loop.input", "circuit.response.loop.output", "ulamki", "tablica", "wynik", "circuit.response.others", "circuit.response.check"], Rules(solution).Take(8));
        Assert.Equal(["e(t) = RC(du_C/dt) + u_C", "e(t) = u₀ − u₀e^(−t/(CR))"], Formulas(solution, "circuit.response.loop.equation"));
        Assert.Equal(["E(s) = ℒ{e(t)} = u₀/s − RCu₀/(RCs + 1)"], Formulas(solution, "circuit.response.loop.input"));
        Assert.Equal(["U_C(s) = G(s)E(s) = (1/(RCs + 1))(u₀/s − RCu₀/(RCs + 1))"], Formulas(solution, "circuit.response.loop.output"));
    }

    [Fact]
    public void Task3_CancelsTheInitialValues_WithKirchhoffsLawAtZero()
    {
        Solution solution = CircuitResponse.Solve(Load("02-zadanie-3-cr.obw")).Solution;

        Assert.Equal(["circuit.response.loop.equation", "circuit.response.loop.input", "circuit.response.loop.transform", "circuit.response.loop.initial", "ulamki", "tablica", "wynik"], Rules(solution).Take(7));
        Assert.Equal("de(t)/dt = u_R/(RC) + du_R/dt", Formulas(solution, "circuit.response.loop.equation")[0]);
        Assert.Equal(["E(s) = ℒ{e(t)} = RCu₀/(RCs + 1)"], Formulas(solution, "circuit.response.loop.input"));
        Assert.Equal(["ℒ{de(t)/dt} = sE(s) − e(0)", "ℒ{du_R/dt} = sU_R(s) − u_R(0)", "sE(s) − e(0) = U_R(s)/(RC) + (sU_R(s) − u_R(0))"], Formulas(solution, "circuit.response.loop.transform"));
        Assert.Equal(["e(0) = u_C(0) + u_R(0)", "u_C(0) = 0", "e(0) = u_R(0)", "sE(s) = U_R(s)(s + 1/(RC))", "U_R(s) = G(s)E(s) = (RCs/(RCs + 1))(RCu₀/(RCs + 1))"], Formulas(solution, "circuit.response.loop.initial"));
        Assert.DoesNotContain("circuit.response.initial", Rules(solution));
    }

    [Fact]
    public void Task4_HasTheStepInput_AndTheVoltageOfTheInductorFromKirchhoffsLaw()
    {
        CircuitResponse response = CircuitResponse.Solve(Load("03-zadanie-4-lr.obw"));
        Solution solution = response.Solution;

        Assert.Equal(["e(t) = (L/R)(du_R/dt) + u_R", "e(t) = 5"], Formulas(solution, "circuit.response.loop.equation"));
        Assert.Equal(["E(s) = ℒ{e(t)} = 5/s"], Formulas(solution, "circuit.response.loop.input"));
        Assert.Equal(["U_R(s) = G(s)E(s) = (R/(Ls + R))(5/s)"], Formulas(solution, "circuit.response.loop.output"));
        Assert.Equal("u_R(t) = ⟦5 − 5e^(−Rt/L)⟧", Formulas(solution, "wynik")[0]);
        Assert.Equal(["u_L = e − u_R", "u_L(t) = 5e^(−Rt/L)"], Formulas(solution, "circuit.response.others"));
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void TheResult_IsTheInverseOfGTimesE(string file)
    {
        CircuitTask task = Load(file);
        if (!task.Questions.HasFlag(CircuitQuestion.Response) || task.InitialValues.Values.Any(value => !value.IsZero))
        {
            return;
        }

        CircuitResponse response = CircuitResponse.Solve(task);
        RationalFunction input = task.Forcing!.ToTerms()!.Value.Aggregate(RationalFunction.Zero, (sum, term) => sum + term.ToLaplace());
        RationalFunction output = response.Output.ToTerms()!.Value.Aggregate(RationalFunction.Zero, (sum, term) => sum + term.ToLaplace());

        Assert.Equal(CircuitTransfer.Compute(task.Circuit) * input, output);
    }

    [Theory]
    [InlineData("01-zadanie-2-rc.obw")]
    [InlineData("02-zadanie-3-cr.obw")]
    [InlineData("03-zadanie-4-lr.obw")]
    public void TheResult_SatisfiesTheInputOutputEquationOfTheGeneralWay(string file)
    {
        CircuitTask task = Load(file);
        CircuitResponse loop = CircuitResponse.Solve(task);
        LinearOde ode = CircuitEquation.Of(task.Circuit).ToOde(task.Forcing!)!;

        TimeExpr left = ode.Coefficients.Select((value, order) => loop.Output.Derivative(order).Times(value)).Aggregate(TimeExpr.Zero, (sum, term) => sum + term);

        Assert.Contains(loop.Solution.Steps, step => step.RuleId == "circuit.response.loop.input");
        Assert.Equal(TimeExpr.From(ode.Forcing), left);
        Assert.Equal("Wynik spełnia równanie i warunki początkowe.", loop.Solution.Steps.Single(step => step.RuleId == "circuit.response.check").Verdict);
    }

    [Fact]
    public void ANonZeroInitialValue_KeepsTheGeneralWay()
    {
        CircuitTask task = Parse("e 1 0\nR 1 2\nC 2 0\ne(t) = 5\nwyjście: uC\nuC(0) = 1\npolicz: odpowiedź\n");

        string[] rules = Rules(CircuitResponse.Solve(task).Solution);

        Assert.Contains("circuit.response.equation", rules);
        Assert.DoesNotContain("circuit.response.loop.input", rules);
    }

    [Fact]
    public void ACircuitWithTwoLoops_KeepsTheGeneralWay()
    {
        CircuitTask task = Parse(string.Join('\n', "e 1 0", "R1 1 2", "C1 2 0", "R2 2 3", "C2 3 0", "e(t) = 5", "wyjście: uC2", "policz: odpowiedź"));

        string[] rules = Rules(CircuitResponse.Solve(task).Solution);

        Assert.Contains("circuit.response.equation", rules);
    }
}
